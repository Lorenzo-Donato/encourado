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
    public void One_swing_hits_each_target_once_and_hits_many()
    {
        CombatWorld w = Empty();
        Enemy a = Ready(w, "esfomeado", new(26, -10)), b = Ready(w, "esfomeado", new(26, 10)), behind = Ready(w, "esfomeado", new(-26, 0));
        w.Step(Press(ActionKind.Light));
        Run(w, 25);
        Assert.Equal(20, a.Health);
        Assert.Equal(20, b.Health);
        Assert.Equal(30, behind.Health);
    }

    [Fact]
    public void Light_attack_staggers_small_but_not_big_enemies()
    {
        CombatWorld w = Empty();
        Enemy small = Ready(w, "esfomeado", new(24, -12)), big = Ready(w, "ossada", new(28, 14));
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
        Enemy e = Ready(w, "esfomeado", new(22, 0));
        e.BeginAttack(w.Content.Attacks["esfomeado_claw"]);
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
        Ready(w, "esfomeado", new(34, 0));
        Enemy behind = Ready(w, "esfomeado", new(95, 0));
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
        Enemy e = Ready(w, "ossada", new(30, 0));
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
    public void Death_and_restart_keep_the_wave()
    {
        CombatWorld w = Empty();
        w.RestartWave(2);
        w.Player.Health = 1;
        Enemy e = Ready(w, "esfomeado", new(20, 0));
        e.BeginAttack(w.Content.Attacks["esfomeado_claw"]);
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
