using System.Numerics;
using Encourado.Core;
using Xunit;
using Xunit.Abstractions;

namespace Encourado.Tests;

public class CombatTests(ITestOutputHelper output)
{
    private static string Combat => File.ReadAllText("content/combat/combat.json");
    private static string Encounter => File.ReadAllText("content/encounters/sandbox.json");
    private static CombatContent Load() => CombatContent.Parse(Combat, Encounter);

    internal static CombatFile CombatFile() => CombatContent.ReadCombat(Combat);
    internal static EncounterDef EncounterFile() => CombatContent.ReadEncounter(Encounter);

    private static CombatWorld Empty() => new(Load(), 1) { SpawningEnabled = false };

    private static InputFrame Press(ActionKind a, Vector2 move = default) => new(move, Vector2.UnitX, a);

    private static void Run(CombatWorld w, int ticks, InputFrame input = default, Action? each = null)
    {
        for (int i = 0; i < ticks; i++) { w.Step(input); each?.Invoke(); }
    }

    private static Enemy Ready(CombatWorld w, string id, Vector2 offset)
    {
        Enemy e = w.SpawnEnemy(id, w.Player.Position + offset);
        e.Enter(ActorState.Free);
        e.Cooldown = 100000;
        return e;
    }

    private static List<string> SwingsWhile(CombatWorld w, int ticks, Func<int, ActionKind> input)
    {
        var swings = new List<string>();
        for (int i = 0; i < ticks; i++)
        {
            w.Step(Press(input(i)));
            swings.AddRange(w.Events.Where(e => e.Kind == SimEventKind.Swing && e.ActorId == 0).Select(e => e.Attack!.Id));
        }
        return swings;
    }

    [Fact]
    public void Mashing_light_walks_the_whole_combo()
    {
        List<string> swings = SwingsWhile(Empty(), 60, i => i % 5 == 0 ? ActionKind.Light : ActionKind.None);
        Assert.Equal(["light_1", "light_2", "light_3"], swings.Take(3));
    }

    [Fact]
    public void Two_lights_then_heavy_is_the_whirl()
    {
        List<string> swings = SwingsWhile(Empty(), 50, i => i switch { 0 or 7 => ActionKind.Light, 16 => ActionKind.Heavy, _ => ActionKind.None });
        Assert.Equal(["light_1", "light_2", "whirl"], swings);
    }

    [Fact]
    public void Combo_resets_after_the_grace_window()
    {
        List<string> swings = SwingsWhile(Empty(), 90, i => i is 0 or 60 ? ActionKind.Light : ActionKind.None);
        Assert.Equal(["light_1", "light_1"], swings);
    }

    [Fact]
    public void Buffer_expires()
    {
        var b = new InputBuffer(3);
        b.Push(ActionKind.Light);
        for (int i = 0; i < 3; i++) b.Tick();
        Assert.Equal(ActionKind.Light, b.Pending);
        b.Tick();
        Assert.Equal(ActionKind.None, b.Pending);
    }

    [Fact]
    public void Light_swing_hits_each_target_once_and_focuses_the_nearest()
    {
        CombatWorld w = Empty();
        Enemy a = Ready(w, "caititu", new(24, -10)), b = Ready(w, "caititu", new(32, 10)), behind = Ready(w, "caititu", new(-26, 0));
        w.Step(Press(ActionKind.Light));
        Run(w, 25);
        Assert.Equal(20, a.Health);
        Assert.Equal(25, b.Health);
        Assert.Equal(30, behind.Health);
    }

    [Fact]
    public void Light_attack_staggers_small_but_not_big_enemies()
    {
        CombatWorld w = Empty();
        Enemy small = Ready(w, "caititu", new(24, -12)), big = Ready(w, "boi", new(28, 14));
        w.Step(Press(ActionKind.Light));
        Run(w, 8);
        Assert.Equal(ActorState.Staggered, small.State);
        Assert.NotEqual(ActorState.Staggered, big.State);
        Assert.True(big.Health < big.MaxHealth);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dodge_avoids_a_telegraphed_attack(bool dodges)
    {
        CombatWorld w = Empty();
        Enemy e = Ready(w, "caititu", new(22, 0));
        e.BeginAttack(w.Content.Attacks["caititu_presa"]);
        Run(w, 24);
        w.Step(dodges ? Press(ActionKind.Dodge, Vector2.UnitY) : InputFrame.Empty);
        Run(w, 15);
        Assert.Equal(dodges ? 100 : 92, w.Player.Health);
    }

    [Fact]
    public void Heavy_startup_is_committed_but_light_startup_can_be_dodged_out_of()
    {
        CombatWorld heavy = Empty(), light = Empty();
        heavy.Step(Press(ActionKind.Heavy));
        light.Step(Press(ActionKind.Light));
        Run(heavy, 2); Run(light, 1);
        heavy.Step(Press(ActionKind.Dodge)); light.Step(Press(ActionKind.Dodge));
        Assert.Equal(ActorState.Attacking, heavy.Player.State);
        Assert.Equal(ActorState.Dodging, light.Player.State);
    }

    [Fact]
    public void Heavy_launch_bowls_over_enemies_behind_the_target()
    {
        CombatWorld w = Empty();
        Ready(w, "caititu", new(34, 0));
        Enemy behind = Ready(w, "caititu", new(95, 0));
        bool bowled = false;
        w.Step(Press(ActionKind.Heavy));
        Run(w, 60, default, () => bowled |= w.Events.Any(e => e.Kind == SimEventKind.Bowl && e.ActorId == behind.Id));
        Assert.True(bowled);
        Assert.True(behind.Health < behind.MaxHealth);
    }

    [Fact]
    public void Launching_into_a_wall_hurts()
    {
        CombatWorld w = Empty();
        w.Player.Position = new(w.Arena.W - 60, 320);
        Enemy e = Ready(w, "boi", new(30, 0));
        bool slam = false;
        w.Step(Press(ActionKind.Heavy));
        Run(w, 50, default, () => slam |= w.Events.Any(x => x.Kind == SimEventKind.WallSlam));
        Assert.True(slam);
        Assert.Equal(110 - 34 - 14, e.Health);
    }

    [Fact]
    public void Dash_goes_farther_than_dodge_but_does_not_protect()
    {
        CombatWorld dash = Empty(), dodge = Empty();
        Vector2 start = dash.Player.Position;
        dash.Step(Press(ActionKind.Dash, Vector2.UnitY)); dodge.Step(Press(ActionKind.Dodge, Vector2.UnitY));
        Assert.Equal(0, dash.Player.Invulnerable);
        Assert.True(dodge.Player.Invulnerable > 0);
        Run(dash, 14); Run(dodge, 18);
        Assert.True(Vector2.Distance(dash.Player.Position, start) > Vector2.Distance(dodge.Player.Position, start) + 15);
    }

    [Fact]
    public void Heavy_is_refused_without_stamina_but_light_and_dodge_still_work()
    {
        CombatWorld w = Empty();
        bool denied = false;
        for (int i = 0; i < 400 && !denied; i++) { w.Step(Press(ActionKind.Heavy)); denied = w.Events.Any(e => e.Kind == SimEventKind.Denied); }
        Assert.True(denied);
        while (w.Player.State != ActorState.Free) w.Step(InputFrame.Empty);
        CombatWorld dodge = w;
        w.Step(Press(ActionKind.Light));
        Assert.Equal("light_1", w.Player.Attack?.Id);
        dodge.Step(Press(ActionKind.Dodge, Vector2.UnitX));
        Assert.Equal(ActorState.Dodging, dodge.Player.State);
        Assert.True(dodge.Player.Invulnerable > 0);
    }

    private static CombatWorld Wounded(out Enemy target)
    {
        CombatWorld w = Empty();
        Enemy e = Ready(w, "caititu", new(20, 0));
        e.BeginAttack(w.Content.Attacks["boi_marrada"]);
        while (w.Player.Health == 100) w.Step(InputFrame.Empty);
        w.KillAllEnemies();
        while (w.Player.State != ActorState.Free) w.Step(InputFrame.Empty);
        target = Ready(w, "boi", new(24, 0));
        target.Position = w.Player.Position + new Vector2(24, 0);
        return w;
    }

    [Fact]
    public void Hitting_back_reclaims_blood_but_never_more_than_was_lost()
    {
        CombatWorld w = Wounded(out Enemy target);
        float pool = w.Player.Reclaimable;
        Assert.True(pool > 5);
        for (int i = 0; i < 200; i++)
        {
            target.Position = w.Player.Position + new Vector2(24, 0);
            target.Health = 110;
            w.Step(Press(i % 5 == 0 ? ActionKind.Light : ActionKind.None));
        }
        Assert.InRange(w.Player.Health, 79, 78 + (int)MathF.Ceiling(pool));
    }

    [Fact]
    public void Reclaimable_blood_fades_when_the_player_waits()
    {
        CombatWorld w = Wounded(out Enemy _);
        w.KillAllEnemies();
        Run(w, 300);
        Assert.Equal(0, w.Player.Reclaimable);
        Assert.Equal(78, w.Player.Health);
    }

    [Fact]
    public void Devouring_needs_a_weakened_enemy_heals_and_can_be_interrupted()
    {
        CombatWorld w = Empty();
        Enemy e = Ready(w, "caititu", new(24, 0));
        w.Step(Press(ActionKind.Devour));
        Assert.Equal(ActorState.Free, w.Player.State);
        e.Health = 8;
        w.Player.Health = 50;
        float thirst = w.Player.Thirst;
        w.Step(Press(ActionKind.Devour));
        Assert.Equal(ActorState.Devouring, w.Player.State);
        Run(w, 45);
        Assert.False(e.Alive);
        Assert.True(w.Player.Health > 50 && w.Player.Thirst < thirst);

        Enemy victim = Ready(w, "caititu", new(24, 0)), attacker = Ready(w, "caititu", new(-20, 0));
        victim.Health = 8;
        attacker.BeginAttack(w.Content.Attacks["caititu_presa"]);
        Run(w, 10);
        w.Step(Press(ActionKind.Devour));
        Run(w, 25);
        Assert.True(victim.Alive);
        Assert.NotEqual(ActorState.Held, victim.State);
    }

    [Fact]
    public void Guard_stops_light_from_the_front_and_heavy_breaks_it()
    {
        CombatWorld w = Empty();
        Enemy e = Ready(w, "peba", new(26, 0));
        w.Step(Press(ActionKind.Light));
        Run(w, 8);
        Assert.Equal(e.MaxHealth, e.Health);
        CombatWorld h = Empty();
        Enemy g = Ready(h, "peba", new(26, 0));
        h.Step(Press(ActionKind.Heavy));
        Run(h, 20);
        Assert.True(g.Health < g.MaxHealth);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Rock_covers_the_player_from_shots(bool behindRock)
    {
        CombatWorld w = Empty();
        ObstacleDef rock = w.Content.Encounter.Obstacles.First(o => o.Kind == "rock");
        w.Player.Position = new(rock.X + rock.W / 2, rock.Y - 14);
        Enemy e = w.SpawnEnemy("xiquexique", behindRock ? new(rock.X + rock.W / 2, rock.Y + 120) : new(rock.X + rock.W / 2, rock.Y - 130));
        e.Enter(ActorState.Free);
        e.Facing = Vector2.Normalize(w.Player.Position - e.Position);
        w.Fire(e, w.Content.Attacks["xiquexique_espinho"]);
        e.Cooldown = 100000;
        Run(w, 90);
        Assert.Equal(!behindRock, w.Player.Health < 100);
        Assert.Empty(w.Projectiles);
    }

    [Fact]
    public void Melee_and_devour_do_not_pass_through_cover()
    {
        CombatWorld w = Empty();
        ObstacleDef wall = w.Content.Encounter.Obstacles.First(o => o.Kind == "wall");
        w.Player.Position = new(wall.X + 40, wall.Y - 10);
        Enemy e = Ready(w, "caititu", Vector2.Zero);
        e.Position = new(wall.X + 40, wall.Y + wall.H + 10);
        e.Health = 5;
        Assert.Null(w.FindDevourable());
        e.BeginAttack(w.Content.Attacks["boi_marrada"]);
        w.Step(new InputFrame(Vector2.Zero, Vector2.UnitY, ActionKind.Light));
        Run(w, 60);
        Assert.Equal(5, e.Health);
        Assert.Equal(100, w.Player.Health);
    }

    [Theory]
    [InlineData("caititu")]
    [InlineData("peba")]
    [InlineData("boi")]
    [InlineData("carcara")]
    public void Enemies_find_their_way_around_obstacles(string id)
    {
        int stuck = 0;
        CombatContent content = Load();
        foreach (ObstacleDef o in content.Encounter.Obstacles)
            for (int side = 0; side < 4; side++)
                for (int from = 0; from < 8; from++)
                {
                    var w = new CombatWorld(content, from) { SpawningEnabled = false, GodMode = true };
                    Vector2 n = side switch { 0 => -Vector2.UnitY, 1 => Vector2.UnitY, 2 => -Vector2.UnitX, _ => Vector2.UnitX };
                    w.Player.Position = o.Box.Center + n * new Vector2(o.W / 2 + 10, o.H / 2 + 10);
                    float a = from * MathF.PI / 4;
                    Enemy e = w.SpawnEnemy(id, o.Box.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 130);
                    e.Cooldown = 0;
                    bool attacked = false;
                    Run(w, 900, default, () => attacked |= w.Events.Any(x => x.Kind == SimEventKind.Telegraph));
                    if (!attacked) { stuck++; output.WriteLine($"PRESO {id} {o.Kind}@{o.X},{o.Y} lado {side} de {from}: jogador {w.Player.Position} inimigo {e.Position} {e.State}"); }
                }
        Assert.Equal(0, stuck);
    }

    [Fact]
    public void Flier_crosses_obstacles_but_falls_when_hit()
    {
        CombatWorld w = Empty();
        ObstacleDef rock = w.Content.Encounter.Obstacles.First(o => o.Kind == "rock");
        w.Player.Position = rock.Box.Center + new Vector2(0, 120);
        Enemy bird = Ready(w, "carcara", Vector2.Zero);
        bird.Position = rock.Box.Center;
        w.Step(InputFrame.Empty);
        Assert.True(bird.Airborne);
        Assert.InRange(bird.Position.Y, rock.Y, rock.Y + rock.H);
        bird.Stagger(20);
        w.Step(InputFrame.Empty);
        Assert.False(bird.Airborne);
        Assert.False(bird.Position.Y > rock.Y && bird.Position.Y < rock.Y + rock.H && bird.Position.X > rock.X && bird.Position.X < rock.X + rock.W);
    }

    [Fact]
    public void Reclaimable_never_exceeds_missing_health()
    {
        for (int seed = 0; seed < 8; seed++)
            Play(seed, 0.5f, 6000, w => Assert.InRange(w.Player.Reclaimable, 0, w.Player.MaxHealth - w.Player.Health + 0.01f));
    }

    [Fact]
    public void Death_and_restart_keep_the_wave()
    {
        CombatWorld w = Empty();
        w.RestartWave(2);
        w.Player.Health = 1;
        Enemy e = Ready(w, "caititu", new(20, 0));
        e.BeginAttack(w.Content.Attacks["caititu_presa"]);
        Run(w, 40);
        Assert.Equal(ActorState.Dead, w.Player.State);
        w.RestartWave();
        Assert.True(w.Player.Alive);
        Assert.Equal(100, w.Player.Health);
        Assert.Equal(2, w.Director.WaveIndex);
        Assert.Empty(w.Enemies);
    }

    [Fact]
    public void Broken_content_reference_fails_on_load()
    {
        var ex = Assert.Throws<InvalidDataException>(() => CombatContent.Parse(Combat.Replace("\"nextLight\": \"light_2\"", "\"nextLight\": \"nope\""), Encounter));
        Assert.Contains("nope", ex.Message);
    }

    private static (CombatWorld World, int WavesCleared) Play(int seed, float evade, int maxTicks = 60 * 60 * 5, Action<CombatWorld>? check = null)
    {
        var w = new CombatWorld(Load(), seed);
        var bot = new BotPilot(seed, evade);
        for (int i = 0; i < maxTicks && w.Player.Alive; i++) { w.Step(bot.Decide(w)); check?.Invoke(w); }
        return (w, w.Director.WaveIndex);
    }

    [Fact]
    public void Same_seed_same_fight()
    {
        CombatWorld a = Play(7, 0.6f, 4000).World, b = Play(7, 0.6f, 4000).World;
        Assert.Equal((a.Kills, a.Tick, a.Player.Position, a.DamageTaken), (b.Kills, b.Tick, b.Player.Position, b.DamageTaken));
    }

    [Fact]
    public void Nobody_leaves_the_arena_or_enters_an_obstacle()
    {
        for (int seed = 0; seed < 15; seed++)
            Play(seed, 0.8f, 7000, w =>
            {
                foreach (Actor a in w.Enemies.Append<Actor>(w.Player))
                {
                    Assert.InRange(a.Position.X, 0, w.Arena.W);
                    Assert.InRange(a.Position.Y, 0, w.Arena.H);
                    if (a is Enemy { Airborne: true }) continue;
                    foreach (ObstacleDef o in w.Content.Encounter.Obstacles)
                        Assert.False(a.Position.X > o.X && a.Position.X < o.X + o.W && a.Position.Y > o.Y && a.Position.Y < o.Y + o.H);
                }
            });
    }

    /// <summary>Guarda-corpo de balanceamento; os números impressos alimentam BALANCING.md.</summary>
    [Fact]
    public void Difficulty_welcomes_mashers_and_rewards_dodging()
    {
        double Report(string name, float evade)
        {
            var runs = Enumerable.Range(0, 24).Select(s => Play(s, evade)).ToList();
            double waves = runs.Average(r => r.WavesCleared);
            output.WriteLine($"{name}: ondas {waves:F1} (min {runs.Min(r => r.WavesCleared)}, max {runs.Max(r => r.WavesCleared)}), abates {runs.Average(r => r.World.Kills):F0}, " +
                $"segundos {runs.Average(r => r.World.Tick) / 60:F0}, passou onda 1: {runs.Count(r => r.WavesCleared >= 1)}/24, dano/min {runs.Average(r => r.World.DamageTaken * 3600.0 / r.World.Tick):F0}");
            return waves;
        }
        double masher = Report("nunca esquiva", 0), casual = Report("esquiva 50%", 0.5f), skilled = Report("esquiva 90%", 0.9f);
        Assert.True(masher >= 1.5, $"masher={masher}");
        Assert.True(casual > masher);
        Assert.True(skilled > casual);
    }
}
