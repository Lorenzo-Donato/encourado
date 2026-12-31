using System.Numerics;

namespace Encourado.Core;

public enum ArrivalKind { None, Pieces, Smoke }

/// <summary>Kit da Demo v1: investida, passo leve, aparar, chicote, arremesso, Frenesi por estilo e itens.</summary>
public sealed partial class Player
{
    private readonly DemoRules? _rules;
    private int _runLock, _lightHeld, _throwCooldown, _streak, _sinceSwing, _idle, _sameWeapon, _bleedTicks, _arrivalTicks;
    private bool _threw, _itemDone;
    private string? _lastWeapon;
    private ShieldDef? _smoke;

    /// <summary>Melhorias compradas, por id.</summary>
    public Dictionary<string, int> Upgrades { get; } = [];
    public bool Walking { get; private set; }
    public bool Frenzy { get; private set; }
    public bool ParryActive => State == ActorState.Parrying && StateFrame <= _rules!.Parry.Window;
    /// <summary>Leves seguidos sem trocar de arma, contando o atual.</summary>
    public int LightStreak => _streak;
    public float Shield { get; internal set; }
    public float ShieldMax { get; private set; }
    public int ShieldTicks { get; private set; }
    public bool Bleeding => _bleedTicks > 0;
    /// <summary>Item em uso: 0 cura, 1 agressão, 2 suporte, 3 utilidade.</summary>
    public int ItemSlot { get; private set; } = -1;
    public ArrivalKind Arrival { get; private set; }
    public float MaxStamina => _def.Stamina;
    public int ArrivalTicks => _arrivalTicks;
    public int RitualTicks => _rules?.Items.RitualTicks ?? 1;

    /// <summary>Equipamento gasto: as melhorias continuam compradas, mas sem efeito até o conserto.</summary>
    public bool Worn { get; internal set; }

    /// <summary>Nível em efeito. O comprado está em Upgrades.</summary>
    public int Level(string upgrade) => Worn ? 0 : Upgrades.GetValueOrDefault(upgrade);

    /// <summary>Troca números sem perder vida, posição ou progresso (F8 e melhorias).</summary>
    internal void Retune(PlayerDef def)
    {
        _def = def;
        Stamina = MathF.Min(Stamina, def.Stamina);
    }

    /// <summary>Volta inteiro num ponto, tocando a chegada em pedaços ou na fumaça.</summary>
    public void Arrive(Vector2 at, ArrivalKind kind, int ticks)
    {
        Position = PreviousPosition = at;
        Velocity = Knock = Vector2.Zero;
        Facing = Vector2.UnitY;
        Health = MaxHealth;
        Stamina = _def.Stamina;
        (Reclaimable, Thirst, _healCarry, Shield) = (0, 0, 0, 0);
        (Hitstop, Invulnerable, ShieldTicks, _bleedTicks, _streak) = (0, 0, 0, 0, 0);
        Frenzy = false;
        Victim = null;
        _buffer.Clear();
        ForgetCombo();
        Arrival = kind;
        _arrivalTicks = ticks;
        Enter(ActorState.Spawning);
    }

    private void UpdateArrival()
    {
        Velocity = Vector2.Zero;
        _buffer.Clear();
        if (++StateFrame < _arrivalTicks) return;
        Arrival = ArrivalKind.None;
        Enter(ActorState.Free);
    }

    private void UpdateDemo(CombatWorld world, in InputFrame input)
    {
        if (_throwCooldown > 0) _throwCooldown--;
        if (ShieldTicks > 0 && --ShieldTicks == 0) Shield = 0;
        if (++_sinceSwing > _rules!.Blade.SpamForget && State != ActorState.Attacking) _streak = 0;
        if (!input.EvadeHeld) _runLock = 0;
        float tilt = input.Move.Length();
        Walking = tilt > 0.01f && (input.Walk || tilt < _rules.Movement.WalkTilt);

        // Sangramento tira vida aos poucos, sem sangue reclamável, e nunca dá o golpe final.
        if (_bleedTicks > 0 && --_bleedTicks % 30 == 0 && Health > 1)
        {
            Health--;
            Reclaimable = MathF.Min(Reclaimable, MaxHealth - Health);
            world.Emit(new(SimEventKind.Bled, Position, Facing, Id, 1));
        }

        if (Frenzy && State == ActorState.Attacking && world.Tick % Math.Max(2, _rules.Style.FrenzyTempo) == 0
            && (Phase == AttackPhase.Recovery || Phase == AttackPhase.Startup && StateFrame < Attack!.Startup - 1)) StateFrame++;

        if (State == ActorState.Dodging && input.EvadeHeld && StateFrame >= _rules.Movement.HoldTicks && _runLock == 0
            && Stamina >= _rules.Movement.RunMinStamina)
        {
            Enter(ActorState.Dashing);
            world.Emit(new(SimEventKind.Dash, Position, Facing, Id));
        }

        _lightHeld = input.LightHeld ? _lightHeld + 1 : 0;
        if (_lightHeld == 0) _threw = false;
        bool free = State == ActorState.Free || State == ActorState.Attacking && Phase == AttackPhase.Recovery;
        if (!_threw && _lightHeld >= _rules.Throw.HoldTicks && Level("arremesso") > 0 && _throwCooldown == 0 && free
            && Begin(world, input, world.Content.Attacks[_rules.Throw.Attack]))
        {
            _threw = true;
            _throwCooldown = _rules.Throw.Cooldown;
        }
    }

    private void UpdateRun(CombatWorld world, in InputFrame input)
    {
        MovementRules m = _rules!.Movement;
        if (input.Move.LengthSquared() > 0.02f)
            Facing = Geometry.SafeNormalize(Vector2.Lerp(Facing, Vector2.Normalize(input.Move), 0.22f), Facing);
        Velocity = Facing * m.RunSpeed;
        Stamina = MathF.Max(0, Stamina - m.RunDrain * (1 - 0.25f * Level("investida")) * CombatWorld.Dt);
        _staminaDelay = _def.StaminaDelay;
        if (Level("fura_cerco") > 0)
        {
            world.ShoveWithDash(this, _def);
            // Empurra de novo quem voltar para a frente na mesma corrida.
            if (StateFrame % 20 == 0) AlreadyHit.Clear();
        }
        if (input.EvadeHeld && Stamina > 0) return;
        _runLock = 1;
        Enter(ActorState.Free);
    }

    private string Unlocked(CombatWorld world, string id, bool heavy)
    {
        for (int i = 0; i < 6; i++)
        {
            AttackDef a = world.Content.Attacks[id];
            if (a.Upgrade is null || Level(a.Upgrade) >= a.UpgradeLevel) return id;
            id = a.Fallback ?? (heavy ? _def.HeavyOpener : _def.LightOpener);
        }
        return heavy ? _def.HeavyOpener : _def.LightOpener;
    }

    private void CountStreak(AttackDef attack)
    {
        _sinceSwing = 0;
        _streak = attack.Weapon == "peixeira" && attack.ProjectileSpeed <= 0 ? _streak + 1 : 0;
    }

    private bool TryDemoAction(CombatWorld world, in InputFrame input, ActionKind action)
    {
        if (!CanEvade()) return false;
        switch (action)
        {
            case ActionKind.Whip:
                string? next = Attack?.Weapon == "chicote" || _comboSource?.Weapon == "chicote" ? (Attack ?? _comboSource)!.NextLight : null;
                return Begin(world, input, world.Content.Attacks[Unlocked(world, next ?? _rules!.Whip.Attack, false) is var id
                    && world.Content.Attacks[id].Weapon == "chicote" ? id : _rules!.Whip.Attack]);
            case ActionKind.Parry:
                Facing = Geometry.SafeNormalize(input.Aim, Geometry.SafeNormalize(input.Move, Facing));
                ForgetCombo();
                Enter(ActorState.Parrying);
                return true;
            default:
                int slot = action - ActionKind.Item1;
                if (!world.Satchel!.CanUse(slot, this))
                {
                    if (!_refused) world.Emit(new(SimEventKind.ItemRefused, Position, Facing, Id, slot));
                    _refused = true;
                    return false;
                }
                Facing = Geometry.SafeNormalize(input.Aim, Geometry.SafeNormalize(input.Move, Facing));
                ForgetCombo();
                Enter(ActorState.UsingItem);
                (ItemSlot, _itemDone) = (slot, false);
                world.Emit(new(SimEventKind.ItemStarted, Position, Facing, Id, slot));
                return true;
        }
    }

    private void UpdateItem(CombatWorld world, in InputFrame input)
    {
        ItemRules r = _rules!.Items;
        if (ItemSlot == 2) { Channel(world, input, r); return; }
        (int total, int at) = ItemSlot switch
        {
            0 => (r.DrinkTicks, r.DrinkAt), 1 => (r.ThrowTicks, r.ThrowAt), _ => (r.RitualTicks, r.RitualTicks),
        };
        // Beber e fumar deixam andar devagar; arremessar e riscar o chão, não.
        Vector2 move = ItemSlot == 0 ? input.Move : Vector2.Zero;
        Velocity = Geometry.MoveToward(Velocity, move * _def.Speed * 0.4f, _def.Acceleration * CombatWorld.Dt);
        if (!_itemDone && StateFrame >= at)
        {
            _itemDone = true;
            world.UseItem(ItemSlot);
        }
        if (State == ActorState.UsingItem && StateFrame >= total) Enter(ActorState.Free);
    }

    /// <summary>Fumar: quanto mais tempo segurando, mais escudo, até o teto do cachimbo ou do charuto.</summary>
    private void Channel(CombatWorld world, in InputFrame input, ItemRules r)
    {
        Velocity = Geometry.MoveToward(Velocity, input.Move * _def.Speed * 0.4f, _def.Acceleration * CombatWorld.Dt);
        if (StateFrame < r.SmokeAt) return;
        if (!_itemDone)
        {
            _itemDone = true;
            world.UseItem(2);
            Shield = MathF.Min(ShieldMax, Shield + ShieldMax * r.SmokeAt / _smoke!.FullTicks);
        }
        else Shield = MathF.Min(ShieldMax, Shield + ShieldMax / _smoke!.FullTicks);
        ShieldTicks = _smoke.Ticks;
        if (!input.SmokeHeld || Shield >= ShieldMax) Enter(ActorState.Free);
    }

    /// <summary>Começa a canalizar por cima do que restou do escudo anterior.</summary>
    internal void RaiseShield(ShieldDef shield)
    {
        _smoke = shield;
        ShieldMax = shield.Absorb;
        Shield = MathF.Min(Shield, ShieldMax);
    }

    internal void Bleed(int ticks) => _bleedTicks = Math.Max(_bleedTicks, ticks);

    // ---- Sede / Frenesi

    private void Gain(float amount)
    {
        _idle = 0;
        Thirst = MathF.Min(100, Thirst + amount * (1 + _rules!.Style.GainPerLevel * Level("sede_rapida")));
    }

    private void UpdateStyle(CombatWorld world)
    {
        StyleRules s = _rules!.Style;
        if (Frenzy)
        {
            Thirst -= s.FrenzyDrain * (1 - s.DrainPerLevel * Level("frenesi_longo")) * CombatWorld.Dt;
            if (Thirst > 0) return;
            Thirst = 0;
            Frenzy = false;
            world.Emit(new(SimEventKind.FrenzyEnded, Position, Facing, Id));
            return;
        }
        if (Thirst >= 100)
        {
            Frenzy = true;
            world.Emit(new(SimEventKind.FrenzyStarted, Position, Facing, Id));
            return;
        }
        if (++_idle > s.IdleTicks) Thirst = MathF.Max(0, Thirst - s.Decay * CombatWorld.Dt);
    }

    private void StyleFromHit(CombatWorld world, AttackDef attack)
    {
        StyleRules s = _rules!.Style;
        bool switched = _lastWeapon is not null && attack.Weapon != _lastWeapon;
        _sameWeapon = attack.Weapon == _lastWeapon ? _sameWeapon + 1 : 0;
        _lastWeapon = attack.Weapon;
        Gain(switched ? s.Switch : _sameWeapon >= 2 ? s.Repeat : s.Hit);
    }

    private void StyleFromHurt() => Thirst = MathF.Max(0, Thirst - _rules!.Style.Hurt);

    internal void StyleFromEvade()
    {
        if (_rules is not null) Gain(_rules.Style.Evade);
    }

    internal void OnParried()
    {
        Gain(_rules!.Style.Parry);
        _streak = 0;
        Enter(ActorState.Free);
        Invulnerable = Math.Max(Invulnerable, _rules.Parry.Invulnerable);
        Hitstop = Math.Max(Hitstop, _rules.Parry.Hitstop);
    }

    private void FinishExecution(CombatWorld world, Enemy victim)
    {
        ExecutionRules r = _rules!.Execution;
        int heal = r.Heal + r.HealPerLevel * Level("execucao_cura");
        Heal(heal);
        Gain(_rules.Style.Execution);
        _streak = 0;
        world.Emit(new(SimEventKind.Devoured, victim.Position, Facing, Id, heal));
        world.KillDevoured(victim, Facing);
        if (Level("execucao_recuo") > 0) world.ShoveAround(Position, r.ShoveRadius, r.ShoveForce);
    }
}
