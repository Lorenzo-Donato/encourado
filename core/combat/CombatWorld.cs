using System.Numerics;

namespace Encourado.Core;

public enum ShotKind { Thorn, Blade, Bottle }

public sealed class Projectile
{
    public required int Id { get; init; }
    public required AttackDef Attack { get; init; }
    public Vector2 Position;
    public Vector2 PreviousPosition;
    public Vector2 Velocity;
    public int Life = 240;
    public ShotKind Kind;
    public bool FromPlayer;
    public bool Pierces;
    public float DamageScale = 1;
    internal int ShooterId;
    internal readonly HashSet<int> Hit = [];
    public bool Spent;
}

/// <summary>
/// Simulação completa do combate, sem dependência da engine. Avança 1/60 s por Step;
/// mesma semente e mesmas entradas produzem sempre o mesmo resultado.
/// </summary>
public sealed partial class CombatWorld
{
    public const float Dt = 1f / 60f;
    private const float KnockFriction = 900;
    private const int ComboTimeout = 110;

    private readonly List<Enemy> _enemies = [];
    private readonly List<Projectile> _projectiles = [];
    private readonly List<Enemy> _struck = [];
    private readonly List<SimEvent> _events = [];
    private int _nextId = 1;
    private int _comboTimer;

    public CombatContent Content { get; private set; }
    public Player Player { get; private set; }
    public IReadOnlyList<Enemy> Enemies => _enemies;
    public IReadOnlyList<Projectile> Projectiles => _projectiles;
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
    public int Reclaimed { get; private set; }
    public int Devours { get; private set; }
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
        if (Rules is not null) RememberDemoPositions();

        Player.Update(this, input);
        foreach (Enemy e in _enemies) EnemyBrain.Update(this, e);

        Integrate(Player);
        foreach (Enemy e in _enemies) Integrate(e);
        ResolveBowling();
        UpdateProjectiles();
        if (Rules is not null) UpdateDemo();
        SeparateActors();

        _enemies.RemoveAll(e => !e.Alive && e.StateFrame > EnemyBrain.CorpseFrames);
        if (_comboTimer > 0 && --_comboTimer == 0) Combo = 0;
        if (SpawningEnabled && Player.Alive) Director.Update(this);
    }

    /// <summary>Recomeça a onda atual com vida cheia.</summary>
    public void RestartWave(int? wave = null)
    {
        _enemies.Clear();
        _projectiles.Clear();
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

    public Enemy SpawnEnemy(string id, Vector2? at = null, int camp = -1)
    {
        EnemyDef def = Content.Enemies[id];
        Vector2 position = at ?? PickSpawn(def.Radius);
        var enemy = new Enemy
        {
            Id = _nextId++, Def = def, Radius = def.Radius, MaxHealth = def.Health, Health = def.Health,
            Mass = def.Mass, Poise = def.Poise, Home = position, Camp = camp, Position = position, PreviousPosition = position,
            OrbitSide = Random.Next(2) == 0 ? -1 : 1, Cooldown = Random.Next(10, 50),
        };
        enemy.Enter(ActorState.Spawning);
        _enemies.Add(enemy);
        Emit(new(SimEventKind.Spawn, position, ActorId: enemy.Id));
        return enemy;
    }

    public void KillAllEnemies()
    {
        foreach (Enemy e in _enemies) if (e.Alive && !e.Def.Immortal && e.State != ActorState.Held) Kill(e, Vector2.UnitY, null);
    }

    internal void Emit(in SimEvent e)
    {
        if (e.Kind == SimEventKind.Reclaimed) Reclaimed += e.Value;
        if (e.Kind == SimEventKind.Devoured) Devours++;
        _events.Add(e);
    }

    /// <summary>Inimigo fraco o bastante para ser devorado, o mais perto primeiro.</summary>
    /// <summary>Tira os bichos de cena sem matar: não conta abate nem solta moeda.</summary>
    public void DismissEnemies() => _enemies.RemoveAll(e => !e.Def.Immortal);

    public Enemy? FindDevourable() => _enemies.Where(CanDevour).MinBy(e => Vector2.DistanceSquared(e.Position, Player.Position));

    public bool CanDevour(Enemy e) => CanBeHit(e) && e.State != ActorState.Held
        && e.Health <= e.MaxHealth * Content.Player.DevourThreshold
        && Vector2.Distance(e.Position, Player.Position) <= Content.Player.DevourRange + e.Radius
        && HasReach(Player.Position, e.Position);

    internal void KillDevoured(Enemy e, Vector2 dir) => Kill(e, dir, null);

    public bool HasSight(Vector2 from, Vector2 to)
    {
        foreach (ObstacleDef o in Content.Encounter.Obstacles)
            if (o.BlocksSight && Geometry.SegmentHitsBox(from, to, o.Box)) return false;
        return true;
    }

    /// <summary>Golpes e mordidas não atravessam o que barra tiros.</summary>
    public bool HasReach(Vector2 from, Vector2 to)
    {
        foreach (ObstacleDef o in Content.Encounter.Obstacles)
            if (o.BlocksShots && Geometry.SegmentHitsBox(from, to, o.Box)) return false;
        return true;
    }

    /// <summary>Contorna obstáculos à frente. O lado escolhido vale até o caminho direto abrir, para não oscilar nas quinas.</summary>
    internal Vector2 Steer(Enemy self, Vector2 wish)
    {
        if (wish.LengthSquared() < 0.01f || self.Airborne) return wish;
        if (self.DetourBox is { } around && !Geometry.SegmentHitsBox(self.Position, Player.Position, around.Box, self.Radius + 1))
        {
            self.DetourSide = 0;
            self.DetourBox = null;
        }

        ObstacleDef? block = self.DetourBox;
        Vector2 ahead = self.Position + Vector2.Normalize(wish) * 34;
        foreach (ObstacleDef o in Content.Encounter.Obstacles)
            if (o != block && Geometry.SegmentHitsBox(self.Position, ahead, o.Box, self.Radius + 1)) { block = o; self.DetourSide = 0; break; }
        if (block is null) return wish;

        // Segue o contorno da caixa: para fora se encostado, tangente a ela caso contrário.
        Box b = block.Box;
        var closest = new Vector2(Math.Clamp(self.Position.X, b.X, b.X + b.W), Math.Clamp(self.Position.Y, b.Y, b.Y + b.H));
        Vector2 away = Geometry.SafeNormalize(self.Position - closest, Geometry.SafeNormalize(self.Position - b.Center, Vector2.UnitY));
        if (Vector2.Distance(self.Position, closest) > self.Radius + 40) { self.DetourBox = null; self.DetourSide = 0; return wish; }
        var tangent = new Vector2(-away.Y, away.X);
        if (self.DetourSide == 0)
        {
            float lean = Vector2.Dot(tangent, wish);
            self.DetourSide = MathF.Abs(lean) < 0.15f ? self.OrbitSide : MathF.Sign(lean);
            self.DetourBox = block;
        }
        float gap = Vector2.Distance(self.Position, closest) - self.Radius;
        return Geometry.SafeNormalize(tangent * self.DetourSide + away * Math.Clamp((5 - gap) / 8, -0.5f, 0.6f), tangent) * wish.Length();
    }

    /// <summary>Afasta de vizinhos próximos para que a horda cerque em vez de empilhar.</summary>
    internal Vector2 Crowding(Enemy self)
    {
        Vector2 push = Vector2.Zero;
        foreach (Enemy e in _enemies)
        {
            if (e == self || !e.Alive) continue;
            Vector2 d = self.Position - e.Position;
            float room = self.Radius + e.Radius + 12, len = d.Length();
            if (len < room && len > 0.01f) push += d / len * (1 - len / room);
        }
        return push * 0.9f;
    }

    public void Fire(Enemy shooter, AttackDef attack)
    {
        Vector2 at = shooter.Position + shooter.Facing * (shooter.Radius + 4);
        foreach (Vector2 way in ShotWays(shooter, attack))
            _projectiles.Add(new Projectile
            {
                Id = _nextId++, Attack = attack, Position = at, PreviousPosition = at, Velocity = way * attack.ProjectileSpeed,
                ShooterId = shooter.Id, DamageScale = shooter.DamageScale,
            });
        Emit(new(SimEventKind.ShotFired, at, shooter.Facing, shooter.Id, 0, attack));
    }

    private void UpdateProjectiles()
    {
        foreach (Projectile p in _projectiles)
        {
            p.PreviousPosition = p.Position;
            p.Position += p.Velocity * Dt;
            if (p.FromPlayer) { UpdatePlayerShot(p); continue; }
            Vector2 dir = Vector2.Normalize(p.Velocity);
            bool blocked = Content.Encounter.Obstacles.Any(o => o.BlocksShots && Geometry.SegmentHitsBox(p.PreviousPosition, p.Position, o.Box));
            bool outside = p.Position.X < 0 || p.Position.Y < 0 || p.Position.X > Arena.W || p.Position.Y > Arena.H || InSafeZone(p.Position);
            bool swatted = Player.Phase == AttackPhase.Active && Geometry.ArcHitsCircle(
                Player.Position, Player.Facing, Player.Attack!.Range, Player.Attack.Arc, p.Position, p.Attack.ProjectileRadius);
            if (blocked || outside || swatted || --p.Life <= 0)
            {
                p.Spent = true;
                Emit(new(SimEventKind.ShotBroken, p.Position, -dir));
                continue;
            }
            if (!Player.Alive || Vector2.Distance(p.Position, Player.Position) > Player.Radius + p.Attack.ProjectileRadius) continue;
            if (Player.ParryActive) { Reflect(p); continue; }
            // Esquivar atravessa o tiro em vez de destruí-lo.
            if (Player.Invulnerable > 0 || GodMode) continue;
            p.Spent = true;
            HurtPlayer(p.Attack, dir, p.DamageScale);
        }
        _projectiles.RemoveAll(p => p.Spent);
    }

    internal void HealPlayer(float fraction) => Player.Heal((int)(Player.MaxHealth * fraction));

    internal bool HasAttackSlot()
    {
        int busy = 0;
        foreach (Enemy e in _enemies)
            if (e.Phase is AttackPhase.Startup or AttackPhase.Active) busy++;
        return busy < (Rules?.Spawns.MaxAttackers ?? Director.MaxAttackers);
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
        _struck.Clear();
        foreach (Enemy e in _enemies)
            if (CanBeHit(e) && !Player.AlreadyHit.Contains(e.Id)
                && Geometry.ArcHitsCircle(Player.Position, Player.Facing, attack.Range, attack.Arc, e.Position, e.Radius)
                && (e.Airborne || HasReach(Player.Position, e.Position))) _struck.Add(e);
        // Os mais próximos primeiro: são eles que levam o dano cheio.
        _struck.Sort((a, b) => Vector2.DistanceSquared(a.Position, Player.Position).CompareTo(Vector2.DistanceSquared(b.Position, Player.Position)));
        foreach (Enemy e in _struck)
        {
            bool full = Player.AlreadyHit.Count < attack.CleaveFull;
            Player.AlreadyHit.Add(e.Id);
            Vector2 away = Geometry.SafeNormalize(e.Position - Player.Position, Player.Facing);
            Vector2 dir = Geometry.SafeNormalize(away + Player.Facing * 0.6f, Player.Facing);
            Player.Hitstop = Math.Max(Player.Hitstop, attack.Hitstop);
            if (Blocks(e, away) && !attack.BreaksGuard)
            {
                e.Knock = dir * attack.Knockback * 0.5f;
                // Bater na guarda chama o contra-ataque.
                e.Cooldown = 0;
                Player.Knock = -dir * 70;
                if (attack.Pulls) Pull(e);
                Emit(new(SimEventKind.Blocked, e.Position, -dir, e.Id));
                continue;
            }
            if (Blocks(e, away)) Emit(new(SimEventKind.GuardBroken, e.Position, dir, e.Id));
            float scale = Player.ThirstState.Damage * (full ? 1 : attack.CleaveFalloff) * (e.State == ActorState.Staggered ? attack.StaggeredBonus : 1);
            float reclaimScale = 1;
            if (Rules is not null) scale *= DemoScale(e, attack, dir, ref reclaimScale);
            int damage = Math.Max(1, (int)MathF.Round(attack.Damage * scale));
            int dealt = Math.Min(damage, e.Health);
            bool flying = e.Airborne;
            DamageEnemy(e, damage, dir, attack, interrupts: full || attack.StaggersAll);
            Player.OnHitLanded(this, attack, dealt, full, reclaimScale);
            if (attack.Pulls) Pull(e, flying);
        }
    }

    private static bool Blocks(Enemy e, Vector2 blowDirection) =>
        e.Guarding && Geometry.AngleBetween(e.Facing, -blowDirection) <= e.Def.GuardArc * MathF.PI / 360f;

    internal void ShoveWithDash(Player player, PlayerDef def)
    {
        foreach (Enemy e in _enemies)
        {
            if (!CanBeHit(e) || e.Def.Immortal || Vector2.Distance(e.Position, player.Position) > e.Radius + player.Radius + 8) continue;
            if (!player.AlreadyHit.Add(e.Id)) continue;
            Vector2 away = Geometry.SafeNormalize(e.Position - player.Position, player.Facing);
            DamageEnemy(e, def.DashDamage, Geometry.SafeNormalize(away + player.Facing, player.Facing), null, def.DashShove, 16);
        }
    }

    internal void ResolveEnemyAttack(Enemy attacker, AttackDef attack)
    {
        if (!Player.Alive || attacker.AlreadyHit.Contains(Player.Id)) return;
        if (!Geometry.ArcHitsCircle(attacker.Position, attacker.Facing, attack.Range, attack.Arc, Player.Position, Player.Radius)) return;
        if (!HasReach(attacker.Position, Player.Position)) return;
        attacker.AlreadyHit.Add(Player.Id);
        if (Player.ParryActive) { ParryBlow(attacker); return; }
        if (Player.Invulnerable > 0 || GodMode)
        {
            if (Player.State == ActorState.Dodging)
            {
                Player.StyleFromEvade();
                Emit(new(SimEventKind.Evaded, Player.Position, Player.Facing, Player.Id));
            }
            return;
        }

        attacker.Hitstop = attack.Hitstop;
        HurtPlayer(attack, Geometry.SafeNormalize(Player.Position - attacker.Position, attacker.Facing), attacker.DamageScale);
    }

    private void HurtPlayer(AttackDef attack, Vector2 dir, float scale = 1)
    {
        int damage = (int)MathF.Round(attack.Damage * scale);
        if (Rules is not null && !DemoBlow(attack, dir, ref damage)) return;
        Player.Health = Math.Max(0, Player.Health - damage);
        Player.OnDamaged(damage);
        DamageTaken += damage;
        Combo = 0;
        Player.Knock = dir * attack.Knockback;
        if (Player.Health == 0)
        {
            Player.Enter(ActorState.Dead);
            Emit(new(SimEventKind.PlayerDied, Player.Position, dir, Player.Id, damage, attack));
            return;
        }
        Player.Stagger(attack.Stagger);
        Player.Hitstop = attack.Hitstop;
        Player.Invulnerable = Content.Player.HurtInvulnerable;
        Emit(new(SimEventKind.PlayerHurt, Player.Position, dir, Player.Id, damage, attack));
    }

    private static bool CanBeHit(Enemy e) => e.Alive && e.State != ActorState.Spawning;

    private void DamageEnemy(Enemy e, int damage, Vector2 dir, AttackDef? attack, float knockback = 0, int stagger = 0, bool interrupts = true)
    {
        if (e.State == ActorState.Held) return;
        e.Health -= damage;
        if (Rules is not null) OnEnemyDamaged(e);
        Combo++;
        BestCombo = Math.Max(BestCombo, Combo);
        _comboTimer = ComboTimeout;

        e.Knock = dir * (attack?.Knockback ?? knockback) / e.Mass * (interrupts ? 1 : 0.35f);
        e.Launched = interrupts && (attack?.Launches ?? false);
        e.Bowled.Clear();
        e.Hitstop = attack?.Hitstop ?? 0;
        Emit(new(SimEventKind.Hit, e.Position, dir, e.Id, damage, attack));
        if (e.Def.Immortal && e.Health <= e.MaxHealth * Content.Player.DevourThreshold)
        {
            // O boneco nunca morre: fica torto, esperando a execução, e depois volta inteiro.
            e.Health = Math.Max(1, e.Health);
            e.Stagger(Rules?.Spawns.DummyStagger ?? 200);
            return;
        }
        if (e.Health <= 0) { Kill(e, dir, attack); return; }
        if (interrupts && (attack?.Impact ?? 1) >= e.Poise) e.Stagger(attack?.Stagger ?? stagger);
    }

    private void Kill(Enemy e, Vector2 dir, AttackDef? attack)
    {
        if (e.Def.Immortal) { e.Health = e.MaxHealth; e.Enter(ActorState.Free); return; }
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
        if (a is Enemy { Def.Rooted: true }) { a.Knock = Vector2.Zero; return; }
        a.Position += (a.Velocity + a.Knock) * Dt;
        a.Knock = Geometry.MoveToward(a.Knock, Vector2.Zero, KnockFriction * Dt);

        Vector2 normal = Vector2.Zero;
        foreach (ObstacleDef o in a is Enemy { Airborne: true } ? [] : Content.Encounter.Obstacles)
        {
            Vector2 n = Geometry.ResolveCircleBox(ref a.Position, a.Radius, o.Box);
            if (n != Vector2.Zero) normal = n;
        }
        Vector2 wall = Geometry.ClampInside(ref a.Position, a.Radius, Arena);
        if (wall != Vector2.Zero) normal = wall;
        if (normal == Vector2.Zero) return;
        if (a is Enemy { Attack.SplatStun: > 0, Phase: AttackPhase.Active } bull && Vector2.Dot(Geometry.SafeNormalize(bull.Velocity, normal), normal) < -0.45f)
        {
            // Errou a chifrada e achou a pedra: fica tonto e abre a guarda.
            int stun = bull.Attack!.SplatStun;
            Emit(new(SimEventKind.WallSlam, bull.Position, normal, bull.Id, Content.Impact.WallDamage));
            bull.Velocity = Vector2.Zero;
            DamageEnemy(bull, Content.Impact.WallDamage, normal, null, 60, stun);
            if (bull.Alive) bull.Stagger(stun);
            return;
        }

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
            if (!a.Alive || a.State == ActorState.Held) continue;
            for (int j = i + 1; j < _enemies.Count; j++)
                if (_enemies[j].Alive) Push(a, _enemies[j], 0.5f, 0.5f);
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
        if (a is Enemy { Def.Rooted: true }) shareA = 0;
        else if (b is Enemy { Def.Rooted: true }) shareA = 1;
        a.Position += n * push * shareA;
        b.Position -= n * push * (1 - shareA);
    }

    private void ConfineToArena(Actor a)
    {
        if (a is not Enemy { Airborne: true })
            foreach (ObstacleDef o in Content.Encounter.Obstacles) Geometry.ResolveCircleBox(ref a.Position, a.Radius, o.Box);
        if (a is Enemy { Def.Immortal: false } && SafeZone is { } zone) Geometry.ResolveCircleBox(ref a.Position, a.Radius, zone);
        Geometry.ClampInside(ref a.Position, a.Radius, Arena);
    }

    private Player CreatePlayer()
    {
        var center = new Vector2(Arena.W / 2, Arena.H / 2);
        return new Player(Content.Player, Content.Demo)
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
