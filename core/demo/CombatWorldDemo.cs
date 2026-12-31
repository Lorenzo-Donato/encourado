using System.Numerics;

namespace Encourado.Core;

public enum PickupKind { Moeda, Erva, Charuto, Garrafa, Pemba }

public sealed class Pickup
{
    public required int Id { get; init; }
    public required PickupKind Kind { get; init; }
    public int Value { get; init; } = 1;
    public Vector2 Position, PreviousPosition, Velocity;
    public int Age;
}

public sealed class FireZone
{
    public required Vector2 Position { get; init; }
    public required float Radius { get; init; }
    public required int Total { get; init; }
    public int Age;
}

/// <summary>Os quatro papéis de itens.</summary>
public sealed class Satchel
{
    public int Goles, Garrafas, Cachimbo, Charutos, Pembas;

    public bool HasSmoke => Cachimbo + Charutos > 0;

    public int Count(int slot) => slot switch { 0 => Goles, 1 => Garrafas, 2 => Cachimbo + Charutos, _ => Pembas };

    /// <summary>O ritual pede dois itens: pemba ou carvão, mais uma carga de fumo.</summary>
    public bool CanUse(int slot, Player player) => slot switch
    {
        0 => Goles > 0 && player.Health < player.MaxHealth,
        3 => Pembas > 0 && HasSmoke,
        _ => Count(slot) > 0,
    };

    /// <summary>Gasta fumo e diz se foi charuto. O cachimbo vai primeiro: a Bodega enche de graça.</summary>
    internal bool SpendSmoke()
    {
        if (Cachimbo > 0) { Cachimbo--; return false; }
        Charutos--;
        return true;
    }

    internal void Add(PickupKind kind, int amount)
    {
        switch (kind)
        {
            case PickupKind.Charuto: Charutos += amount; break;
            case PickupKind.Garrafa: Garrafas += amount; break;
            case PickupKind.Pemba: Pembas += amount; break;
        }
    }
}

public sealed partial class CombatWorld
{
    private readonly List<Pickup> _pickups = [];
    private readonly List<FireZone> _fires = [];

    public DemoRules? Rules => Content.Demo;
    public IReadOnlyList<Pickup> Pickups => _pickups;
    public IReadOnlyList<FireZone> Fires => _fires;
    public Satchel? Satchel { get; internal set; }
    /// <summary>Terreiro: bicho não entra e tiro não passa.</summary>
    public Box? SafeZone { get; internal set; }
    public bool DummyStrikes { get; internal set; }

    public bool InSafeZone(Vector2 p) => SafeZone is { } z && p.X > z.X && p.X < z.X + z.W && p.Y > z.Y && p.Y < z.Y + z.H;

    /// <summary>Troca os números sem reiniciar nada (F8 no meio da luta).</summary>
    internal void Retune(CombatContent content, PlayerDef player)
    {
        Content = content;
        foreach (Enemy e in _enemies)
            if (content.Enemies.TryGetValue(e.Def.Id, out EnemyDef? def)) e.Def = def;
        Player.Retune(player);
    }

    internal void ClearHostiles()
    {
        _enemies.RemoveAll(e => !e.Def.Immortal);
        _projectiles.Clear();
        _fires.Clear();
    }

    internal void ClearPickups() => _pickups.Clear();

    private void RememberDemoPositions()
    {
        foreach (Pickup p in _pickups) p.PreviousPosition = p.Position;
    }

    private void UpdateDemo()
    {
        UpdateFires();
        UpdatePickups();
    }

    // ---- Percepção

    internal bool Perceives(Enemy e)
    {
        if (!Player.Alive || Player.State == ActorState.Spawning || InSafeZone(Player.Position)) return e.Alerted = false;
        float distance = Vector2.Distance(e.Position, Player.Position);
        if (e.Alerted) return e.Alerted = distance < Rules!.Spawns.LoseAt;
        float range = e.Def.Aggro * (Player.Walking ? Rules!.Movement.WalkAggro : 1);
        if (distance > range || !HasSight(e.Position, Player.Position)) return false;
        Alarm(e);
        return true;
    }

    /// <summary>Um bicho avisa o bando.</summary>
    private void Alarm(Enemy e)
    {
        e.Alerted = true;
        foreach (Enemy other in _enemies)
            if (other.Alive && other.Camp == e.Camp && Vector2.Distance(other.Position, e.Position) < Rules!.Spawns.PackAlarm) other.Alerted = true;
    }

    private void OnEnemyDamaged(Enemy e)
    {
        if (e.SinceHit > 120) e.RecentHits = 0;
        e.RecentHits++;
        e.SinceHit = 0;
        if (!e.Alerted) Alarm(e);
        // Insistir em cima do boi antecipa o pisão.
        if (e.Def.Secondary is not null && e.RecentHits >= 4) e.Cooldown = Math.Min(e.Cooldown, 6);
    }

    // ---- Golpes do Lu

    /// <summary>Multiplicador das regras da demo: insistir no leve rende menos; o facão detona o Talho Aberto.</summary>
    private float DemoScale(Enemy e, AttackDef attack, Vector2 dir, ref float reclaimScale)
    {
        BladeRules b = Rules!.Blade;
        float scale = 1;
        if (attack.Weapon == "peixeira" && Player.LightStreak >= b.SpamFrom) scale *= b.SpamScale;
        if (attack.Detonates && e.Wounds > 0)
        {
            scale *= 1 + b.DetonateBonus;
            reclaimScale = b.DetonateReclaim;
            Emit(new(SimEventKind.Detonated, e.Position, dir, e.Id, e.Wounds, attack));
            e.Wounds = e.WoundTicks = 0;
        }
        if (attack.Wound > 0)
        {
            e.Wounds = Math.Min(b.WoundMax, e.Wounds + attack.Wound);
            e.WoundTicks = b.WoundTicks;
            Emit(new(SimEventKind.WoundOpened, e.Position, dir, e.Id, e.Wounds));
        }
        return scale;
    }

    /// <summary>Bicho leve vem até o facão; pesado ou enraizado puxa o Lu.</summary>
    private void Pull(Enemy e, bool flying = false)
    {
        if (!e.Alive) return;
        WhipRules w = Rules!.Whip;
        Vector2 to = Player.Position - e.Position;
        float distance = MathF.Max(0, to.Length() - e.Radius - Player.Radius - w.PullGap);
        Vector2 dir = Geometry.SafeNormalize(to, Vector2.UnitY);
        // Velocidade inicial que o atrito consome exatamente nessa distância.
        float speed = MathF.Sqrt(2 * KnockFriction * distance);
        Emit(new(SimEventKind.WhipPulled, e.Position, dir, e.Id));
        if (e.Mass > w.LightMass || e.Def.Rooted)
        {
            Player.Knock = -dir * speed;
            if (Player.Level("chicote") >= 2) e.Stagger(w.HarpoonStun);
            return;
        }
        e.Launched = false;
        e.Knock = dir * speed;
        e.Stagger(flying ? w.GroundedTicks : Player.Level("chicote") >= 2 ? w.HarpoonStun : w.Stagger);
    }

    internal void ThrowBlade(AttackDef attack)
    {
        ThrowRules t = Rules!.Throw;
        int level = Math.Max(1, Player.Level("arremesso"));
        Vector2 at = Player.Position + Player.Facing * (Player.Radius + 4);
        _projectiles.Add(new Projectile
        {
            Id = _nextId++, Attack = attack, Kind = ShotKind.Blade, FromPlayer = true, Pierces = level >= t.PierceLevel,
            DamageScale = 1 + t.DamagePerLevel * (level - 1), Position = at, PreviousPosition = at,
            Velocity = Player.Facing * attack.ProjectileSpeed, Life = (int)(attack.Range / attack.ProjectileSpeed / Dt),
        });
        Emit(new(SimEventKind.Thrown, at, Player.Facing, Player.Id, 0, attack));
    }

    internal void ShoveAround(Vector2 center, float radius, float force)
    {
        foreach (Enemy e in _enemies)
        {
            if (!CanBeHit(e) || e.State == ActorState.Held || Vector2.Distance(e.Position, center) > radius + e.Radius) continue;
            e.Knock = Geometry.SafeNormalize(e.Position - center, Vector2.UnitY) * force / e.Mass;
            if (e.Poise < 3) e.Stagger(26);
        }
    }

    // ---- Aparar

    private void ParryBlow(Enemy attacker)
    {
        attacker.Hitstop = Rules!.Parry.Hitstop;
        attacker.Knock = Geometry.SafeNormalize(attacker.Position - Player.Position, attacker.Facing) * 120 / attacker.Mass;
        attacker.Stagger(Rules.Parry.Stun);
        Emit(new(SimEventKind.Parried, (attacker.Position + Player.Position) / 2, attacker.Facing, attacker.Id));
        Player.OnParried();
    }

    private void Reflect(Projectile p)
    {
        Enemy? shooter = _enemies.Find(e => e.Id == p.ShooterId && e.Alive);
        Vector2 way = shooter is null ? -Vector2.Normalize(p.Velocity) : Geometry.SafeNormalize(shooter.Position - p.Position, -p.Velocity);
        p.Velocity = way * p.Velocity.Length() * 1.6f;
        p.FromPlayer = true;
        p.DamageScale = Rules!.Parry.ReflectDamage;
        p.Life = 240;
        Emit(new(SimEventKind.Reflected, p.Position, way, p.ShooterId));
        Player.OnParried();
    }

    private void UpdatePlayerShot(Projectile p)
    {
        Vector2 dir = Geometry.SafeNormalize(p.Velocity, Vector2.UnitY);
        bool over = --p.Life <= 0;
        if (p.Kind == ShotKind.Bottle)
        {
            if (!over) return;
            p.Spent = true;
            Ignite(p.Position);
            return;
        }
        if (over || Content.Encounter.Obstacles.Any(o => o.BlocksShots && Geometry.SegmentHitsBox(p.PreviousPosition, p.Position, o.Box)))
        {
            p.Spent = true;
            Emit(new(SimEventKind.ShotBroken, p.Position, -dir));
            return;
        }
        foreach (Enemy e in _enemies)
        {
            if (!CanBeHit(e) || e.State == ActorState.Held || Vector2.Distance(e.Position, p.Position) > e.Radius + p.Attack.ProjectileRadius + 3 || !p.Hit.Add(e.Id)) continue;
            if (Blocks(e, dir))
            {
                p.Spent = true;
                Emit(new(SimEventKind.Blocked, e.Position, -dir, e.Id));
                return;
            }
            bool flying = e.Airborne;
            int damage = Math.Max(1, (int)MathF.Round(p.Attack.Damage * p.DamageScale * Player.ThirstState.Damage));
            if (p.Kind == ShotKind.Blade && p.Attack.Wound > 0)
            {
                e.Wounds = Math.Min(Rules!.Blade.WoundMax, e.Wounds + p.Attack.Wound);
                e.WoundTicks = Rules.Blade.WoundTicks;
            }
            DamageEnemy(e, damage, dir, p.Attack);
            if (p.Kind == ShotKind.Blade) Player.OnHitLanded(this, p.Attack, damage, true);
            if (flying && e.Alive) e.Stagger(Rules!.Whip.GroundedTicks);
            if (p.Pierces) continue;
            p.Spent = true;
            return;
        }
    }

    /// <summary>Direções de um disparo: um tiro só, ou leque se o atirador está zumbificado.</summary>
    public IEnumerable<Vector2> ShotWays(Enemy shooter, AttackDef attack)
    {
        int count = shooter.Zombie ? attack.NightFan : 1;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) / 2f) * 0.24f, c = MathF.Cos(angle), s = MathF.Sin(angle);
            yield return new Vector2(shooter.Facing.X * c - shooter.Facing.Y * s, shooter.Facing.X * s + shooter.Facing.Y * c);
        }
    }

    // ---- Dano no Lu

    /// <summary>Escudo e sangramento. Falso: o golpe parou no escudo.</summary>
    private bool DemoBlow(AttackDef attack, Vector2 dir, ref int damage)
    {
        if (damage <= 0)
        {
            Player.Knock = dir * attack.Knockback;
            return false;
        }
        if (Player.Shield > 0)
        {
            float held = MathF.Min(Player.Shield, damage);
            Player.Shield -= held;
            damage -= (int)held;
            Emit(new(Player.Shield <= 0 ? SimEventKind.ShieldBroken : SimEventKind.ShieldHit, Player.Position, dir, Player.Id, (int)held));
            if (damage <= 0)
            {
                Player.Invulnerable = Math.Max(Player.Invulnerable, 18);
                return false;
            }
        }
        if (attack.Bleed > 0) Player.Bleed(attack.Bleed);
        return true;
    }

    // ---- Itens

    internal void UseItem(int slot)
    {
        ItemRules r = Rules!.Items;
        Satchel bag = Satchel!;
        string tag = "";
        switch (slot)
        {
            case 0:
                bag.Goles--;
                Player.Heal(r.CachacaHeal);
                tag = "cachaca";
                break;
            case 1:
                bag.Garrafas--;
                Vector2 way = AssistAim(Player.Facing, r.FireBottle.Range + 30, 35);
                Enemy? mark = _enemies.Where(e => CanBeHit(e) && Geometry.AngleBetween(way, e.Position - Player.Position) < 0.1f)
                    .MinBy(e => Vector2.DistanceSquared(e.Position, Player.Position));
                float reach = mark is null ? r.FireBottle.Range : MathF.Min(r.FireBottle.Range, Vector2.Distance(mark.Position, Player.Position));
                _projectiles.Add(new Projectile
                {
                    Id = _nextId++, Attack = Content.Attacks[r.FireBottle.Attack], Kind = ShotKind.Bottle, FromPlayer = true,
                    Position = Player.Position, PreviousPosition = Player.Position, Life = r.FireBottle.FlightTicks,
                    Velocity = way * reach / (r.FireBottle.FlightTicks * Dt),
                });
                tag = "garrafa_fogo";
                break;
            case 2:
                bool cigar = bag.SpendSmoke();
                Player.RaiseShield(cigar ? r.CharutoShield : r.CachimboShield);
                tag = cigar ? "charuto" : "cachimbo";
                break;
            case 3:
                bag.Pembas--;
                bag.SpendSmoke();
                Emit(new(SimEventKind.RitualDone, Player.Position, ActorId: Player.Id));
                tag = "pemba_carvao";
                break;
        }
        Emit(new(SimEventKind.ItemUsed, Player.Position, Player.Facing, Player.Id, slot, Tag: tag));
    }

    private void Ignite(Vector2 at)
    {
        FireRules f = Rules!.Items.FireBottle;
        _fires.Add(new FireZone { Position = at, Radius = f.Radius, Total = f.BurnTicks });
        Emit(new(SimEventKind.FireBurst, at));
        Burn(at, f.Radius, Content.Attacks[f.Attack], Content.Attacks[f.Attack].Damage);
    }

    private void Burn(Vector2 at, float radius, AttackDef? attack, int damage)
    {
        foreach (Enemy e in _enemies)
        {
            if (!CanBeHit(e) || e.State == ActorState.Held || Vector2.Distance(e.Position, at) > radius + e.Radius) continue;
            int dealt = (int)MathF.Round(damage * Rules!.Items.Weakness("garrafa_fogo", e));
            if (dealt > 0) DamageEnemy(e, dealt, Geometry.SafeNormalize(e.Position - at, Vector2.UnitY), attack, 0, 0, attack is not null);
        }
    }

    private void UpdateFires()
    {
        FireRules f = Rules!.Items.FireBottle;
        foreach (FireZone zone in _fires)
            if (++zone.Age % f.Interval == 0) Burn(zone.Position, zone.Radius, null, f.BurnDamage);
        _fires.RemoveAll(z => z.Age >= z.Total);
    }

    internal void Drop(PickupKind kind, int value, Vector2 at)
    {
        float angle = Random.NextSingle() * MathF.Tau;
        _pickups.Add(new Pickup
        {
            Id = _nextId++, Kind = kind, Value = value, Position = at, PreviousPosition = at,
            Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (50 + 70 * Random.NextSingle()),
        });
    }

    private void UpdatePickups()
    {
        ItemRules r = Rules!.Items;
        for (int i = _pickups.Count - 1; i >= 0; i--)
        {
            Pickup p = _pickups[i];
            p.Age++;
            Vector2 to = Player.Position - p.Position;
            float distance = to.Length();
            bool wanted = Player.Alive && Player.State != ActorState.Spawning && p.Age > 24;
            p.Velocity = wanted && distance < r.PickupRadius ? Geometry.SafeNormalize(to, Vector2.UnitY) * 230 : Geometry.MoveToward(p.Velocity, Vector2.Zero, 260 * Dt);
            p.Position += p.Velocity * Dt;
            // Nada cai dentro de pedra nem do lado de lá da cerca.
            foreach (ObstacleDef o in Content.Encounter.Obstacles)
                if (!wanted || distance >= r.PickupRadius) Geometry.ResolveCircleBox(ref p.Position, 5, o.Box);
            Geometry.ClampInside(ref p.Position, 6, Arena);
            if (wanted && distance < Player.Radius + 8)
            {
                Emit(new(SimEventKind.PickedUp, p.Position, ActorId: Player.Id, Value: p.Value, Tag: p.Kind.ToString()));
                _pickups.RemoveAt(i);
            }
            else if (p.Age > r.PickupLife) _pickups.RemoveAt(i);
        }
    }
}
