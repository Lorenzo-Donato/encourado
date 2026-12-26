using System.Numerics;

namespace Encourado.Core;

/// <summary>
/// Simulação completa do combate, sem dependência da engine. Avança 1/60 s por Step;
/// mesma semente e mesmas entradas produzem sempre o mesmo resultado.
/// </summary>
public sealed class CombatWorld
{
    public const float Dt = 1f / 60f;
    private const float KnockFriction = 900;
    private const int ComboTimeout = 110;

    private readonly List<Enemy> _enemies = [];
    private readonly List<SimEvent> _events = [];
    private int _nextId = 1;
    private int _comboTimer;

    public CombatContent Content { get; private set; }
    public Player Player { get; private set; }
    public IReadOnlyList<Enemy> Enemies => _enemies;
    /// <summary>Eventos do último Step.</summary>
    public IReadOnlyList<SimEvent> Events => _events;
    public WaveDirector Director { get; private set; }
    public Random Random { get; }
    public Box Arena { get; private set; }
    public int Tick { get; private set; }
    public int Kills { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public int DamageTaken { get; private set; }
    public bool GodMode { get; set; }
    public bool SpawningEnabled { get; set; } = true;
    public int AliveEnemies => _enemies.Count(e => e.Alive);

    public CombatWorld(CombatContent content, int seed)
    {
        Content = content;
        Random = new Random(seed);
        Arena = new Box(0, 0, content.Encounter.Width, content.Encounter.Height);
        Player = CreatePlayer();
        Director = new WaveDirector(content.Encounter);
        Director.StartAt(0);
    }

    public void Step(in InputFrame input)
    {
        _events.Clear();
        Tick++;
        Player.PreviousPosition = Player.Position;
        foreach (Enemy e in _enemies) e.PreviousPosition = e.Position;

        Player.Update(this, input);
        foreach (Enemy e in _enemies) EnemyBrain.Update(this, e);

        Integrate(Player);
        foreach (Enemy e in _enemies) Integrate(e);
        ResolveBowling();
        SeparateActors();

        _enemies.RemoveAll(e => !e.Alive && e.StateFrame > EnemyBrain.CorpseFrames);
        if (_comboTimer > 0 && --_comboTimer == 0) Combo = 0;
        if (SpawningEnabled && Player.Alive) Director.Update(this);
    }

    /// <summary>Recomeça a onda atual com vida cheia.</summary>
    public void RestartWave(int? wave = null)
    {
        _enemies.Clear();
        Player = CreatePlayer();
        Combo = 0;
        Director.StartAt(wave ?? Director.WaveIndex);
    }

    /// <summary>Troca os dados de balanceamento e recomeça a onda atual.</summary>
    public void ReplaceContent(CombatContent content)
    {
        int wave = Director.WaveIndex;
        Content = content;
        Arena = new Box(0, 0, content.Encounter.Width, content.Encounter.Height);
        Director = new WaveDirector(content.Encounter);
        RestartWave(wave);
    }

    public Enemy SpawnEnemy(string id, Vector2? at = null)
    {
        EnemyDef def = Content.Enemies[id];
        Vector2 position = at ?? PickSpawn(def.Radius);
        var enemy = new Enemy
        {
            Id = _nextId++, Def = def, Radius = def.Radius, MaxHealth = def.Health, Health = def.Health,
            Mass = def.Mass, Poise = def.Poise, Position = position, PreviousPosition = position,
            OrbitSide = Random.Next(2) == 0 ? -1 : 1, Cooldown = Random.Next(10, 50),
        };
        enemy.Enter(ActorState.Spawning);
        _enemies.Add(enemy);
        Emit(new(SimEventKind.Spawn, position, ActorId: enemy.Id));
        return enemy;
    }

    public void KillAllEnemies()
    {
        foreach (Enemy e in _enemies) if (e.Alive) Kill(e, Vector2.UnitY, null);
    }

    internal void Emit(in SimEvent e) => _events.Add(e);

    internal void HealPlayer(float fraction) =>
        Player.Health = Math.Min(Player.MaxHealth, Player.Health + (int)(Player.MaxHealth * fraction));

    internal bool HasAttackSlot()
    {
        int busy = 0;
        foreach (Enemy e in _enemies)
            if (e.Phase is AttackPhase.Startup or AttackPhase.Active) busy++;
        return busy < Director.MaxAttackers;
    }

    /// <summary>Corrige de leve a mira para o alvo mais alinhado, sem virar o golpe para trás.</summary>
    internal Vector2 AssistAim(Vector2 wanted, float range, float degrees)
    {
        Vector2 best = wanted;
        float bestScore = float.MaxValue;
        foreach (Enemy e in _enemies)
        {
            if (!e.Alive || e.State == ActorState.Spawning) continue;
            Vector2 to = e.Position - Player.Position;
            float distance = to.Length();
            float angle = Geometry.AngleBetween(wanted, to);
            if (distance > range + e.Radius || distance < 0.01f || angle > degrees * MathF.PI / 180f) continue;
            float score = distance / range + angle;
            if (score < bestScore) { bestScore = score; best = to / distance; }
        }
        return best;
    }

    internal void ResolvePlayerAttack(AttackDef attack)
    {
        foreach (Enemy e in _enemies)
        {
            if (!CanBeHit(e) || Player.AlreadyHit.Contains(e.Id)) continue;
            if (!Geometry.ArcHitsCircle(Player.Position, Player.Facing, attack.Range, attack.Arc, e.Position, e.Radius)) continue;
            Player.AlreadyHit.Add(e.Id);
            Vector2 away = Geometry.SafeNormalize(e.Position - Player.Position, Player.Facing);
            Vector2 dir = Geometry.SafeNormalize(away + Player.Facing * 0.6f, Player.Facing);
            DamageEnemy(e, attack.Damage, dir, attack);
            Player.Hitstop = Math.Max(Player.Hitstop, attack.Hitstop);
        }
    }

    internal void ShoveWithDash(Player player, PlayerDef def)
    {
        foreach (Enemy e in _enemies)
        {
            if (!CanBeHit(e) || Vector2.Distance(e.Position, player.Position) > e.Radius + player.Radius + 8) continue;
            if (!player.AlreadyHit.Add(e.Id)) continue;
            Vector2 away = Geometry.SafeNormalize(e.Position - player.Position, player.Facing);
            DamageEnemy(e, def.DashDamage, Geometry.SafeNormalize(away + player.Facing, player.Facing), null, def.DashShove, 16);
        }
    }

    internal void ResolveEnemyAttack(Enemy attacker, AttackDef attack)
    {
        if (!Player.Alive || attacker.AlreadyHit.Contains(Player.Id)) return;
        if (!Geometry.ArcHitsCircle(attacker.Position, attacker.Facing, attack.Range, attack.Arc, Player.Position, Player.Radius)) return;
        attacker.AlreadyHit.Add(Player.Id);
        if (Player.Invulnerable > 0 || GodMode)
        {
            if (Player.State == ActorState.Dodging) Emit(new(SimEventKind.Evaded, Player.Position, Player.Facing, Player.Id));
            return;
        }

        Vector2 dir = Geometry.SafeNormalize(Player.Position - attacker.Position, attacker.Facing);
        Player.Health = Math.Max(0, Player.Health - attack.Damage);
        DamageTaken += attack.Damage;
        Combo = 0;
        Player.Knock = dir * attack.Knockback;
        attacker.Hitstop = attack.Hitstop;
        if (Player.Health == 0)
        {
            Player.Enter(ActorState.Dead);
            Emit(new(SimEventKind.PlayerDied, Player.Position, dir, Player.Id, attack.Damage, attack));
            return;
        }
        Player.Stagger(attack.Stagger);
        Player.Hitstop = attack.Hitstop;
        Player.Invulnerable = Content.Player.HurtInvulnerable;
        Emit(new(SimEventKind.PlayerHurt, Player.Position, dir, Player.Id, attack.Damage, attack));
    }

    private static bool CanBeHit(Enemy e) => e.Alive && e.State != ActorState.Spawning;

    private void DamageEnemy(Enemy e, int damage, Vector2 dir, AttackDef? attack, float knockback = 0, int stagger = 0)
    {
        e.Health -= damage;
        Combo++;
        BestCombo = Math.Max(BestCombo, Combo);
        _comboTimer = ComboTimeout;

        e.Knock = dir * (attack?.Knockback ?? knockback) / e.Mass;
        e.Launched = attack?.Launches ?? false;
        e.Bowled.Clear();
        e.Hitstop = attack?.Hitstop ?? 0;
        Emit(new(SimEventKind.Hit, e.Position, dir, e.Id, damage, attack));
        if (e.Health <= 0) { Kill(e, dir, attack); return; }
        if ((attack?.Impact ?? 1) >= e.Poise) e.Stagger(attack?.Stagger ?? stagger);
    }

    private void Kill(Enemy e, Vector2 dir, AttackDef? attack)
    {
        e.Health = 0;
        e.Enter(ActorState.Dead);
        Kills++;
        // Cadáver sempre voa um pouco: matar precisa ter peso.
        e.Knock = dir * MathF.Max(e.Knock.Length() * 1.25f, 190 / e.Mass);
        Emit(new(SimEventKind.Kill, e.Position, dir, e.Id, 0, attack));
    }

    private void Integrate(Actor a)
    {
        if (a.Hitstop > 0) return;
        a.Position += (a.Velocity + a.Knock) * Dt;
        a.Knock = Geometry.MoveToward(a.Knock, Vector2.Zero, KnockFriction * Dt);

        Vector2 normal = Vector2.Zero;
        foreach (ObstacleDef o in Content.Encounter.Obstacles)
        {
            Vector2 n = Geometry.ResolveCircleBox(ref a.Position, a.Radius, o.Box);
            if (n != Vector2.Zero) normal = n;
        }
        Vector2 wall = Geometry.ClampInside(ref a.Position, a.Radius, Arena);
        if (wall != Vector2.Zero) normal = wall;
        if (normal == Vector2.Zero) return;

        float into = -Vector2.Dot(a.Knock, normal);
        if (into <= 0) return;
        if (a is Enemy { Launched: true } e && into > Content.Impact.LaunchSpeed)
        {
            e.Launched = false;
            Emit(new(SimEventKind.WallSlam, e.Position, normal, e.Id, Content.Impact.WallDamage));
            if (e.Alive) DamageEnemy(e, Content.Impact.WallDamage, normal, null, into * 0.35f, 34);
            return;
        }
        a.Knock += normal * into;
    }

    /// <summary>Inimigos arremessados, inclusive mortos, derrubam quem estiver no caminho.</summary>
    private void ResolveBowling()
    {
        foreach (Enemy flying in _enemies)
        {
            if (!flying.Launched || flying.Hitstop > 0) continue;
            float speed = flying.Knock.Length();
            if (speed < Content.Impact.LaunchSpeed) { flying.Launched = false; continue; }
            foreach (Enemy other in _enemies)
            {
                if (other == flying || !CanBeHit(other) || flying.Bowled.Contains(other.Id)) continue;
                if (Vector2.Distance(other.Position, flying.Position) > other.Radius + flying.Radius + 3) continue;
                flying.Bowled.Add(other.Id);
                // Quem lançou junto não se machuca no mesmo golpe.
                if (other.Launched) continue;
                Vector2 dir = Geometry.SafeNormalize(
                    Geometry.SafeNormalize(other.Position - flying.Position, Vector2.UnitX) + flying.Knock / speed, Vector2.UnitX);
                Emit(new(SimEventKind.Bowl, other.Position, dir, other.Id, Content.Impact.BowlDamage));
                DamageEnemy(other, Content.Impact.BowlDamage, dir, null, speed * Content.Impact.BowlTransfer, 26);
            }
        }
    }

    private void SeparateActors()
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            Enemy a = _enemies[i];
            if (!a.Alive) continue;
            for (int j = i + 1; j < _enemies.Count; j++)
                if (_enemies[j].Alive) Push(a, _enemies[j], 0.5f, 0.35f);
            if (Player.Alive && Player.State is not (ActorState.Dodging or ActorState.Dashing))
                Push(a, Player, 0.85f, 0.7f);
        }
        ConfineToArena(Player);
        foreach (Enemy e in _enemies) ConfineToArena(e);
    }

    private static void Push(Actor a, Actor b, float shareA, float stiffness)
    {
        Vector2 d = a.Position - b.Position;
        float min = a.Radius + b.Radius, len = d.Length();
        if (len >= min) return;
        Vector2 n = len > 0.001f ? d / len : Vector2.UnitX;
        float push = (min - len) * stiffness;
        a.Position += n * push * shareA;
        b.Position -= n * push * (1 - shareA);
    }

    private void ConfineToArena(Actor a)
    {
        foreach (ObstacleDef o in Content.Encounter.Obstacles) Geometry.ResolveCircleBox(ref a.Position, a.Radius, o.Box);
        Geometry.ClampInside(ref a.Position, a.Radius, Arena);
    }

    private Player CreatePlayer()
    {
        var center = new Vector2(Arena.W / 2, Arena.H / 2);
        return new Player(Content.Player)
        {
            Id = 0, Radius = Content.Player.Radius, MaxHealth = Content.Player.Health, Health = Content.Player.Health,
            Position = center, PreviousPosition = center,
        };
    }

    /// <summary>Nasce fora do alcance imediato do jogador e nunca dentro de um obstáculo.</summary>
    private Vector2 PickSpawn(float radius)
    {
        Vector2 best = Arena.Center;
        float bestDistance = -1;
        for (int i = 0; i < 24; i++)
        {
            float angle = Random.NextSingle() * MathF.Tau;
            Vector2 p = Player.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (150 + Random.NextSingle() * 90);
            Vector2 original = p;
            foreach (ObstacleDef o in Content.Encounter.Obstacles) Geometry.ResolveCircleBox(ref p, radius, o.Box);
            Geometry.ClampInside(ref p, radius, Arena);
            if (p == original) return p;
            float distance = Vector2.Distance(p, Player.Position);
            if (distance > bestDistance) { bestDistance = distance; best = p; }
        }
        return best;
    }
}
