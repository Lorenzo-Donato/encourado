using System.Numerics;

namespace Encourado.Core;

public sealed class Player : Actor
{
    private readonly PlayerDef _def;
    private readonly InputBuffer _buffer;
    private AttackDef? _comboSource;
    private int _comboGrace;

    public int DodgeCooldown { get; private set; }
    public int DashCooldown { get; private set; }
    public ActionKind Buffered => _buffer.Pending;

    public Player(PlayerDef def)
    {
        _def = def;
        _buffer = new InputBuffer(def.BufferWindow);
    }

    public void Update(CombatWorld world, in InputFrame input)
    {
        _buffer.Push(input.Pressed);
        // Durante o hitstop o botão é guardado, mas não envelhece.
        if (Hitstop > 0) { Hitstop--; return; }

        if (Invulnerable > 0) Invulnerable--;
        if (DodgeCooldown > 0) DodgeCooldown--;
        if (DashCooldown > 0) DashCooldown--;
        if (_comboGrace > 0 && --_comboGrace == 0) _comboSource = null;

        StateFrame++;
        switch (State)
        {
            case ActorState.Free:
                Locomotion(input, 1);
                break;
            case ActorState.Attacking:
                UpdateAttack(world);
                break;
            case ActorState.Dodging:
                Velocity = Facing * _def.DodgeSpeed * (1 - 0.65f * StateFrame / _def.DodgeFrames);
                if (StateFrame >= _def.DodgeFrames) { DodgeCooldown = _def.DodgeCooldown; Enter(ActorState.Free); }
                break;
            case ActorState.Dashing:
                Velocity = Facing * _def.DashSpeed;
                world.ShoveWithDash(this, _def);
                if (StateFrame >= _def.DashFrames) Enter(ActorState.Free);
                break;
            case ActorState.Staggered:
                Velocity = Vector2.Zero;
                if (StateFrame >= StaggerFrames) Enter(ActorState.Free);
                break;
            case ActorState.Dead:
                Velocity = Vector2.Zero;
                return;
        }

        TryConsumeBuffer(world, input);
        _buffer.Tick();
    }

    private void Locomotion(in InputFrame input, float scale)
    {
        Vector2 move = input.Move.Length() > 1 ? Vector2.Normalize(input.Move) : input.Move;
        Velocity = Geometry.MoveToward(Velocity, move * _def.Speed * scale, _def.Acceleration * CombatWorld.Dt);
        if (move.LengthSquared() > 0.01f) Facing = Vector2.Normalize(move);
    }

    private void UpdateAttack(CombatWorld world)
    {
        AttackDef attack = Attack!;
        if (StateFrame == attack.Startup) world.Emit(new(SimEventKind.Swing, Position, Facing, Id, 0, attack));
        Velocity = Phase == AttackPhase.Recovery
            ? Geometry.MoveToward(Velocity, Vector2.Zero, 1600 * CombatWorld.Dt)
            : Facing * attack.Lunge;
        if (Phase == AttackPhase.Active) world.ResolvePlayerAttack(attack);
        if (StateFrame >= attack.Total)
        {
            RememberCombo(attack);
            Enter(ActorState.Free);
        }
    }

    private void RememberCombo(AttackDef attack)
    {
        _comboSource = attack;
        _comboGrace = _def.ComboGrace;
    }

    private void TryConsumeBuffer(CombatWorld world, in InputFrame input)
    {
        ActionKind action = _buffer.Pending;
        bool done = action switch
        {
            ActionKind.Dodge => CanEvade() && DodgeCooldown == 0 && StartDodge(world, input),
            ActionKind.Dash => CanEvade() && DashCooldown == 0 && StartDash(world, input),
            ActionKind.Light or ActionKind.Heavy => TryAttack(world, input, action == ActionKind.Heavy),
            _ => false,
        };
        if (done) _buffer.Clear();
    }

    private bool CanEvade() => State switch
    {
        ActorState.Free => true,
        ActorState.Attacking => Phase == AttackPhase.Recovery || (Phase == AttackPhase.Startup && !Attack!.Commit),
        _ => false,
    };

    private bool StartDodge(CombatWorld world, in InputFrame input)
    {
        Facing = Geometry.SafeNormalize(input.Move, Facing);
        ForgetCombo();
        Enter(ActorState.Dodging);
        Invulnerable = Math.Max(Invulnerable, _def.DodgeInvulnerable);
        world.Emit(new(SimEventKind.Dodge, Position, Facing, Id));
        return true;
    }

    private bool StartDash(CombatWorld world, in InputFrame input)
    {
        Facing = Geometry.SafeNormalize(input.Move, Facing);
        ForgetCombo();
        Enter(ActorState.Dashing);
        DashCooldown = _def.DashCooldown;
        world.Emit(new(SimEventKind.Dash, Position, Facing, Id));
        return true;
    }

    private bool TryAttack(CombatWorld world, in InputFrame input, bool heavy)
    {
        string? next;
        switch (State)
        {
            case ActorState.Free:
                next = Follow(_comboSource, heavy) ?? (heavy ? _def.HeavyOpener : _def.LightOpener);
                break;
            case ActorState.Attacking when StateFrame >= Attack!.ComboFrom && Phase == AttackPhase.Recovery:
                next = Follow(Attack, heavy);
                break;
            case ActorState.Dashing:
                next = heavy ? _def.DashHeavy : _def.DashLight;
                break;
            case ActorState.Dodging when StateFrame >= _def.DodgeInvulnerable:
                next = heavy ? _def.HeavyOpener : _def.LightOpener;
                break;
            default:
                return false;
        }
        if (next is null) return false;

        Vector2 wanted = Geometry.SafeNormalize(input.Aim, Geometry.SafeNormalize(input.Move, Facing));
        Facing = world.AssistAim(wanted, _def.AimAssistRange, _def.AimAssistDegrees);
        ForgetCombo();
        BeginAttack(world.Content.Attacks[next]);
        return true;
    }

    private static string? Follow(AttackDef? source, bool heavy) => heavy ? source?.NextHeavy : source?.NextLight;

    private void ForgetCombo()
    {
        _comboSource = null;
        _comboGrace = 0;
    }
}
