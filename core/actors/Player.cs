using System.Numerics;

namespace Encourado.Core;

public sealed partial class Player : Actor
{
    private PlayerDef _def;
    private InputBuffer _buffer;
    private bool _refused;
    private AttackDef? _comboSource;
    private int _comboGrace, _staminaDelay, _reclaimHold;
    private float _healCarry;
    private bool _refunded;

    public int DodgeCooldown { get; private set; }
    public int DashCooldown { get; private set; }
    public float Stamina { get; private set; }
    public float Thirst { get; private set; }
    /// <summary>Vida perdida que ainda pode ser recuperada batendo.</summary>
    public float Reclaimable { get; private set; }
    public ThirstState ThirstState => Frenzy ? _def.ThirstStates[^1]
        : _rules is null ? _def.ThirstStates.FindLast(s => Thirst >= s.From)! : _def.ThirstStates[..^1].FindLast(s => Thirst >= s.From)!;
    public Enemy? Victim { get; private set; }
    public ActionKind Buffered => _buffer.Pending;

    public Player(PlayerDef def, DemoRules? rules = null)
    {
        _rules = rules;
        _def = def;
        _buffer = new InputBuffer(def.BufferWindow);
        Stamina = def.Stamina;
        Thirst = def.ThirstStart;
    }

    public void Update(CombatWorld world, in InputFrame input)
    {
        _buffer.Push(input.Pressed);
        if (input.Pressed != ActionKind.None) _refused = false;
        // Durante o hitstop o botão é guardado, mas não envelhece.
        if (Hitstop > 0) { Hitstop--; return; }

        if (Invulnerable > 0) Invulnerable--;
        if (DodgeCooldown > 0) DodgeCooldown--;
        if (DashCooldown > 0) DashCooldown--;
        if (_comboGrace > 0 && --_comboGrace == 0) _comboSource = null;

        // O quadro avança mesmo morto: é ele que faz o corpo tombar.
        if (State == ActorState.Dead) { Velocity = Vector2.Zero; StateFrame++; return; }
        if (State == ActorState.Spawning) { UpdateArrival(); return; }
        UpdateResources(world);
        if (_rules is not null) UpdateDemo(world, input);
        StateFrame++;
        switch (State)
        {
            case ActorState.Free:
                Locomotion(input, Walking ? _rules!.Movement.WalkScale : 1);
                break;
            case ActorState.Attacking:
                UpdateAttack(world);
                break;
            case ActorState.Dodging:
                Velocity = Facing * _def.DodgeSpeed * (1 - 0.65f * StateFrame / _def.DodgeFrames);
                if (StateFrame >= _def.DodgeFrames) { DodgeCooldown = _def.DodgeCooldown; Enter(ActorState.Free); }
                break;
            case ActorState.Dashing when _rules is not null:
                UpdateRun(world, input);
                break;
            case ActorState.Parrying:
                Velocity = Vector2.Zero;
                if (StateFrame >= _rules!.Parry.Total) Enter(ActorState.Free);
                break;
            case ActorState.UsingItem:
                UpdateItem(world, input);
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
            case ActorState.Devouring:
                Velocity = Vector2.Zero;
                if (StateFrame >= _def.DevourFrames) FinishDevour(world);
                break;
        }

        TryConsumeBuffer(world, input);
        _buffer.Tick();
    }

    private void UpdateResources(CombatWorld world)
    {
        if (_staminaDelay > 0) _staminaDelay--;
        else Stamina = MathF.Min(_def.Stamina, Stamina + _def.StaminaRegen * ThirstState.StaminaRegen * CombatWorld.Dt);
        if (_reclaimHold > 0) _reclaimHold--;
        else Reclaimable = MathF.Max(0, Reclaimable - _def.ReclaimDecay * CombatWorld.Dt);
        if (_rules is not null) UpdateStyle(world);
        else if (world.Director.Fighting) Thirst = MathF.Min(100, Thirst + _def.ThirstPerSecond * CombatWorld.Dt);
    }

    private void Spend(float cost)
    {
        if (cost <= 0) return;
        Stamina = MathF.Max(0, Stamina - cost);
        _staminaDelay = _def.StaminaDelay;
    }

    private bool CanAfford(CombatWorld world, float cost)
    {
        if (Stamina >= cost) return true;
        // O pedido continua na janela do buffer: sai assim que o fôlego chegar. O aviso toca uma vez por aperto.
        if (!_refused) world.Emit(new(SimEventKind.Denied, Position, Facing, Id));
        _refused = true;
        return false;
    }

    /// <summary>Um golpe do jogador causou dano cheio: devolve fôlego e parte do sangue perdido.</summary>
    internal void OnHitLanded(CombatWorld world, AttackDef attack, int damage, bool reclaims, float reclaimScale = 1)
    {
        if (!_refunded)
        {
            _refunded = true;
            Stamina = MathF.Min(_def.Stamina, Stamina + attack.StaminaGain);
            if (_rules is not null) StyleFromHit(world, attack);
        }
        if (!reclaims || Reclaimable <= 0) return;
        float amount = MathF.Min(Reclaimable, damage * attack.Reclaim * ThirstState.Reclaim * reclaimScale);
        Reclaimable -= amount;
        // Vida é inteira; a fração fica guardada para o próximo golpe.
        _healCarry += amount;
        int whole = (int)_healCarry;
        if (whole == 0) return;
        _healCarry -= whole;
        Health = Math.Min(MaxHealth, Health + whole);
        world.Emit(new(SimEventKind.Reclaimed, Position, Facing, Id, whole));
    }

    /// <summary>Cura que não vem do contra-ataque. O sangue reclamável nunca passa da vida que falta.</summary>
    internal void Heal(int amount)
    {
        Health = Math.Min(MaxHealth, Health + amount);
        Reclaimable = MathF.Min(Reclaimable, MaxHealth - Health);
    }

    internal void OnDamaged(int damage)
    {
        ReleaseVictim();
        if (_rules is not null) StyleFromHurt();
        Reclaimable = MathF.Min(_def.ReclaimCap, Reclaimable + damage * _def.ReclaimFraction);
        Reclaimable = MathF.Min(Reclaimable, MaxHealth - Health);
        _reclaimHold = _def.ReclaimHold;
    }

    private void ReleaseVictim()
    {
        if (Victim is { State: ActorState.Held } v) v.Stagger(24);
        Victim = null;
    }

    private bool StartDevour(CombatWorld world)
    {
        if (world.FindDevourable() is not { } victim) return false;
        Facing = Geometry.SafeNormalize(victim.Position - Position, Facing);
        ForgetCombo();
        Enter(ActorState.Devouring);
        Victim = victim;
        victim.Enter(ActorState.Held);
        victim.Knock = Vector2.Zero;
        if (_rules is not null) Invulnerable = Math.Max(Invulnerable, _def.DevourFrames + _rules.Execution.ExtraInvulnerable);
        world.Emit(new(SimEventKind.DevourStarted, victim.Position, Facing, victim.Id));
        return true;
    }

    private void FinishDevour(CombatWorld world)
    {
        Enemy? victim = Victim;
        Victim = null;
        Enter(ActorState.Free);
        if (victim is not { State: ActorState.Held }) return;
        if (_rules is not null) { FinishExecution(world, victim); return; }
        // Quanto maior a sede, mais o sangue alimenta: devorar em sequência rende cada vez menos.
        int heal = (int)(_def.DevourHealBase + _def.DevourHealThirst * Thirst / 100);
        Heal(heal);
        Thirst = MathF.Max(0, Thirst - _def.DevourQuench);
        world.Emit(new(SimEventKind.Devoured, victim.Position, Facing, Id, heal));
        world.KillDevoured(victim, Facing);
    }

    private void Locomotion(in InputFrame input, float scale)
    {
        Vector2 move = input.Move.Length() > 1 || Walking && input.Move != Vector2.Zero ? Vector2.Normalize(input.Move) : input.Move;
        Velocity = Geometry.MoveToward(Velocity, move * _def.Speed * scale, _def.Acceleration * CombatWorld.Dt);
        if (move.LengthSquared() > 0.01f) Facing = Vector2.Normalize(move);
    }

    private void UpdateAttack(CombatWorld world)
    {
        AttackDef attack = Attack!;
        if (StateFrame == attack.Startup)
        {
            if (attack.ProjectileSpeed > 0) world.ThrowBlade(attack);
            else world.Emit(new(SimEventKind.Swing, Position, Facing, Id, 0, attack));
        }
        Velocity = Phase == AttackPhase.Recovery
            ? Geometry.MoveToward(Velocity, Vector2.Zero, 1600 * CombatWorld.Dt)
            : Facing * attack.Lunge;
        if (Phase == AttackPhase.Active && attack.ProjectileSpeed <= 0) world.ResolvePlayerAttack(attack);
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
            ActionKind.Whip or ActionKind.Parry or >= ActionKind.Item1 => _rules is not null && TryDemoAction(world, input, action),
            ActionKind.Devour => CanEvade() && StartDevour(world),
            ActionKind.Light or ActionKind.Heavy => TryAttack(world, input, action == ActionKind.Heavy),
            _ => false,
        };
        if (done) _buffer.Clear();
    }

    private bool CanEvade() => State switch
    {
        ActorState.Free => true,
        ActorState.Dashing => _rules is not null,
        ActorState.Attacking => Phase == AttackPhase.Recovery || (Phase == AttackPhase.Startup && !Attack!.Commit),
        _ => false,
    };

    private bool StartDodge(CombatWorld world, in InputFrame input)
    {
        Facing = Geometry.SafeNormalize(input.Move, Facing);
        ForgetCombo();
        Enter(ActorState.Dodging);
        Invulnerable = Math.Max(Invulnerable, Stamina >= _def.DodgeStamina ? _def.DodgeInvulnerable : _def.TiredInvulnerable);
        Spend(_def.DodgeStamina);
        world.Emit(new(SimEventKind.Dodge, Position, Facing, Id));
        return true;
    }

    private bool StartDash(CombatWorld world, in InputFrame input)
    {
        if (!CanAfford(world, _def.DashStamina)) return false;
        Spend(_def.DashStamina);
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
        return Begin(world, input, world.Content.Attacks[Unlocked(world, next, heavy)]);
    }

    private bool Begin(CombatWorld world, in InputFrame input, AttackDef attack)
    {
        if (!CanAfford(world, attack.Stamina)) return false;
        Spend(attack.Stamina);
        _refunded = false;

        Vector2 wanted = Geometry.SafeNormalize(input.Aim, Geometry.SafeNormalize(input.Move, Facing));
        Facing = world.AssistAim(wanted, _def.AimAssistRange, _def.AimAssistDegrees);
        ForgetCombo();
        CountStreak(attack);
        BeginAttack(attack);
        return true;
    }

    private static string? Follow(AttackDef? source, bool heavy) => heavy ? source?.NextHeavy : source?.NextLight;

    private void ForgetCombo()
    {
        _comboSource = null;
        _comboGrace = 0;
    }
}
