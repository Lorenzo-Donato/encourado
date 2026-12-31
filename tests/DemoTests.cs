using System.Numerics;
using Encourado.Core;
using Xunit;

namespace Encourado.Tests;

/// <summary>Regras fechadas da Demo v1, com os números que vão no jogo.</summary>
public class DemoTests
{
    private static string Read(string path) => File.ReadAllText("data/" + path);

    private static DemoContent Data(Func<string, string>? economy = null) => DemoContent.Parse(
        Read("tuning/demo_combat_tuning.json"), Read("world/demo_regiao.json"),
        (economy ?? (s => s))(Read("tuning/demo_upgrades_economy.json")), Read("tuning/dialogue_tutorial_pt_en.json"));

    /// <summary>Sessão já em campo aberto, sem bandos por perto.</summary>
    private static DemoSession Field()
    {
        var s = new DemoSession(Data(), 7);
        Run(s, 100);
        s.DebugSkip();
        s.World.Player.Position = new Vector2(700, 1180);
        s.World.KillAllEnemies();
        Run(s, 60);
        return s;
    }

    private static List<SimEvent> Run(DemoSession s, int ticks, Func<int, InputFrame>? input = null)
    {
        var events = new List<SimEvent>();
        for (int i = 0; i < ticks; i++) { s.Step(input?.Invoke(i) ?? InputFrame.Empty); events.AddRange(s.World.Events); }
        return events;
    }

    private static InputFrame Press(ActionKind a, Vector2 move = default) => new(move, Vector2.UnitX, a);
    private static List<SimEvent> Tap(DemoSession s, ActionKind a, int ticks) => Run(s, ticks, i => i == 0 ? Press(a) : InputFrame.Empty);

    private static Enemy Put(DemoSession s, string id, float x, float y = 0)
    {
        Enemy e = s.World.SpawnEnemy(id, s.World.Player.Position + new Vector2(x, y));
        e.Enter(ActorState.Free);
        e.Cooldown = 100000;
        return e;
    }

    [Fact]
    public void Starts_at_the_hub_with_disguise_and_free_upgrades_off()
    {
        var s = new DemoSession(Data(), 1);
        Assert.False(s.Data.Economy.Disguise);
        Assert.False(s.FreeUpgrades);
        Assert.False(s.GateOpen);
        Assert.Equal(6, s.Hour.Hour);
        Assert.Equal(ArrivalKind.Pieces, s.World.Player.Arrival);
        Run(s, 100);
        Assert.Equal(ActorState.Free, s.World.Player.State);
    }

    [Fact]
    public void Tap_dodges_and_hold_runs_until_released()
    {
        DemoSession s = Field();
        Run(s, 40, i => new InputFrame(-Vector2.UnitX, default, i == 0 ? ActionKind.Dodge : ActionKind.None) { EvadeHeld = i < 6 });
        Assert.NotEqual(ActorState.Dashing, s.World.Player.State);
        Run(s, 40);
        Run(s, 60, i => new InputFrame(-Vector2.UnitX, default, i == 0 ? ActionKind.Dodge : ActionKind.None) { EvadeHeld = true });
        Assert.Equal(ActorState.Dashing, s.World.Player.State);
        Assert.True(s.World.Player.Stamina < 80);
        Run(s, 2);
        Assert.Equal(ActorState.Free, s.World.Player.State);
    }

    [Fact]
    public void Running_out_of_breath_stops_the_charge()
    {
        DemoSession s = Field();
        s.World.Player.Position = new Vector2(1000, 1230);
        Run(s, 400, i => new InputFrame(new Vector2(MathF.Cos(i / 9f), MathF.Sin(i / 9f)), default, i == 0 ? ActionKind.Dodge : ActionKind.None) { EvadeHeld = true });
        Assert.NotEqual(ActorState.Dashing, s.World.Player.State);
    }

    [Fact]
    public void Walking_softly_shrinks_the_aggro_radius()
    {
        DemoSession s = Field();
        Enemy e = Put(s, "caititu", 150);
        Run(s, 5, _ => new InputFrame(new Vector2(0, 0.4f), default, ActionKind.None));
        Assert.True(s.World.Player.Walking);
        Assert.False(e.Alerted);
        Run(s, 5, _ => new InputFrame(new Vector2(0, -1), default, ActionKind.None));
        Assert.True(e.Alerted);
    }

    [Fact]
    public void Knife_opens_wounds_and_the_machete_bursts_them()
    {
        DemoSession s = Field();
        Enemy e = Put(s, "boi", 34);
        Tap(s, ActionKind.Light, 25);
        Assert.Equal(1, e.Wounds);
        int before = e.Health;
        List<SimEvent> events = Tap(s, ActionKind.Heavy, 40);
        Assert.Contains(events, x => x.Kind == SimEventKind.Detonated);
        Assert.Equal(48, before - e.Health); // 32 + 50%
        Assert.Equal(0, e.Wounds);
    }

    [Fact]
    public void Fourth_light_in_a_row_hits_for_forty_percent_less()
    {
        DemoSession s = Field();
        Enemy e = Put(s, "boi", 30);
        var damage = Run(s, 90, i => { e.Position = s.World.Player.Position + new Vector2(30, 0); return i % 4 == 0 ? Press(ActionKind.Light) : InputFrame.Empty; })
            .Where(x => x.Kind == SimEventKind.Hit).Select(x => x.Value).Take(4).ToList();
        Assert.Equal([9, 9, 9, 5], damage);
    }

    [Fact]
    public void Whip_pulls_light_beasts_and_drags_lu_to_heavy_ones()
    {
        DemoSession s = Field();
        Enemy pig = Put(s, "caititu", 100);
        float start = s.World.Player.Position.X;
        Tap(s, ActionKind.Whip, 50);
        Assert.InRange(Vector2.Distance(pig.Position, s.World.Player.Position), 10, 45);
        Assert.InRange(s.World.Player.Position.X - start, -3, 3);
        s = Field();
        Enemy ox = Put(s, "boi", 110);
        start = s.World.Player.Position.X;
        Tap(s, ActionKind.Whip, 50);
        Assert.True(s.World.Player.Position.X - start > 40);
    }

    [Fact]
    public void Parry_stuns_the_attacker_and_costs_no_health()
    {
        DemoSession s = Field();
        Enemy ox = Put(s, "boi", 40);
        ox.Facing = -Vector2.UnitX;
        ox.BeginAttack(s.World.Content.Attacks["boi_pisao"]);
        List<SimEvent> events = Run(s, 45, i => i == 26 ? Press(ActionKind.Parry) : InputFrame.Empty);
        Assert.Contains(events, x => x.Kind == SimEventKind.Parried);
        Assert.Equal(ActorState.Staggered, ox.State);
        Assert.Equal(100, s.World.Player.Health);
        Assert.True(s.World.Player.Thirst > 15);
    }

    [Fact]
    public void A_late_parry_does_not_protect()
    {
        DemoSession s = Field();
        Enemy ox = Put(s, "boi", 40);
        ox.BeginAttack(s.World.Content.Attacks["boi_pisao"]);
        Run(s, 45, i => i == 10 ? Press(ActionKind.Parry) : InputFrame.Empty);
        Assert.True(s.World.Player.Health < 100);
    }

    [Fact]
    public void Parried_thorn_goes_back_to_the_cactus()
    {
        DemoSession s = Field();
        Enemy cactus = Put(s, "xiquexique", 110);
        cactus.Facing = -Vector2.UnitX;
        s.World.Fire(cactus, s.World.Content.Attacks["xiquexique_espinho"]);
        bool pressed = false;
        List<SimEvent> events = Run(s, 90, _ =>
        {
            Projectile? p = s.World.Projectiles.FirstOrDefault();
            if (pressed || p is null || Vector2.Distance(p.Position, s.World.Player.Position) > 34) return InputFrame.Empty;
            pressed = true;
            return Press(ActionKind.Parry);
        });
        Assert.Contains(events, x => x.Kind == SimEventKind.Reflected);
        Assert.True(cactus.Health < cactus.MaxHealth);
        Assert.Equal(100, s.World.Player.Health);
    }

    [Fact]
    public void Cactus_is_rooted_bleeds_lu_and_fans_at_night()
    {
        DemoSession s = Field();
        Enemy cactus = Put(s, "xiquexique", 120);
        Vector2 at = cactus.Position;
        cactus.Cooldown = 0;
        s.World.Player.Knock = default;
        Run(s, 200);
        Assert.Equal(at, cactus.Position);
        Assert.True(s.World.Player.Bleeding);
        Assert.Single(s.World.ShotWays(cactus, s.World.Content.Attacks["xiquexique_espinho"]));
        s.DebugJump(15);
        Assert.False(cactus.Zombie); // 21h ainda é bicho comum
        s.DebugJump(3);
        Assert.True(cactus.Zombie);
        Assert.Equal(3, s.World.ShotWays(cactus, s.World.Content.Attacks["xiquexique_espinho"]).Count());
    }

    [Fact]
    public void Style_rises_with_variety_not_with_time()
    {
        DemoSession s = Field();
        Run(s, 600);
        Assert.Equal(0, s.World.Player.Thirst);
        Enemy e = Put(s, "boi", 32);
        Tap(s, ActionKind.Light, 22);
        float one = s.World.Player.Thirst;
        Tap(s, ActionKind.Heavy, 45);
        Assert.True(s.World.Player.Thirst - one > one);
    }

    [Fact]
    public void Execution_heals_below_35_percent_and_lu_is_untouchable()
    {
        DemoSession s = Field();
        s.World.Player.Health = 50;
        Enemy e = Put(s, "boi", 30);
        e.Health = (int)(e.MaxHealth * 0.36f);
        Assert.Null(s.World.FindDevourable());
        e.Health = (int)(e.MaxHealth * 0.35f);
        Assert.NotNull(s.World.FindDevourable());
        Run(s, 3, i => i == 0 ? Press(ActionKind.Devour) : InputFrame.Empty);
        Assert.True(s.World.Player.Invulnerable > 20);
        Run(s, 30);
        Assert.Equal(68, s.World.Player.Health);
        Assert.False(e.Alive);
    }

    [Fact]
    public void Dummy_never_dies_and_can_be_executed()
    {
        var s = new DemoSession(Data(), 3);
        Run(s, 100);
        Enemy dummy = s.World.Enemies.Single(e => e.Def.Immortal);
        s.World.Player.Position = dummy.Position + new Vector2(-30, 0);
        for (int i = 0; i < 6; i++) Tap(s, ActionKind.Heavy, 60);
        Assert.True(dummy.Alive);
        Assert.Same(dummy, s.World.FindDevourable());
        List<SimEvent> events = Tap(s, ActionKind.Devour, 40);
        Assert.Contains(events, x => x.Kind == SimEventKind.Devoured);
        Assert.True(dummy.Alive);
        Assert.Equal(dummy.MaxHealth, dummy.Health);
        Assert.Equal(100, s.World.Player.Health);
    }

    [Fact]
    public void Ritual_needs_chalk_and_smoke_and_keeps_every_coin()
    {
        DemoSession s = Field();
        s.DebugCoins(41);
        s.Satchel.Cachimbo = 0;
        Tap(s, ActionKind.Item4, 100);
        Assert.Equal(1, s.Satchel.Pembas);
        s.Satchel.Charutos = 1;
        float clock = s.Clock;
        List<SimEvent> events = Tap(s, ActionKind.Item4, 80);
        Assert.Contains(events, x => x.Kind == SimEventKind.Teleported);
        Assert.Equal((41, 0, 0), (s.Coins, s.Satchel.Pembas, s.Satchel.Charutos));
        Assert.Equal(ArrivalKind.Smoke, s.World.Player.Arrival);
        Assert.True(s.World.InSafeZone(s.World.Player.Position));
        Assert.InRange(s.Clock - clock, 3, 3.1f);
    }

    [Fact]
    public void Death_takes_half_rounded_down_three_hours_and_rebuilds_lu()
    {
        DemoSession s = Field();
        s.DebugCoins(41);
        s.World.Player.Health = 1;
        Enemy ox = Put(s, "boi", 30);
        ox.BeginAttack(s.World.Content.Attacks["boi_pisao"]);
        Run(s, 60);
        Assert.False(s.World.Player.Alive);
        Assert.True(s.World.Player.StateFrame > 5); // o corpo tomba
        float clock = s.Clock;
        Run(s, 100);
        Assert.Equal(21, s.Coins);
        Assert.Equal(ArrivalKind.Pieces, s.World.Player.Arrival);
        Assert.Equal(100, s.World.Player.Health);
        Assert.InRange(s.Clock - clock, 3, 3.1f);
    }

    [Fact]
    public void Clock_runs_by_itself_and_night_raises_the_dead()
    {
        DemoSession s = Field();
        float clock = s.Clock;
        Run(s, 60 * 90);
        Assert.InRange(s.Clock - clock, 2.98f, 3.02f);
        Assert.Equal([6, 9, 12, 15, 18, 21, 0, 3], Enumerable.Range(2, 8).Select(i => s.HourAt(i * 3 + 0.5f).Hour));
        Assert.Equal([0, 3], Enumerable.Range(2, 8).Select(i => s.HourAt(i * 3 + 0.5f)).Where(h => h.Zombies).Select(h => h.Hour));
        Assert.Equal(1.2f, s.HourAt(22).EnemyDamage);
        Assert.Equal((1.3f, 2f), (s.HourAt(27.5f).EnemyDamage, s.HourAt(27.5f).Coins));
    }

    [Fact]
    public void Shield_soaks_damage_and_fire_hurts_the_cactus_most()
    {
        DemoSession s = Field();
        Tap(s, ActionKind.Item3, 40);
        float tap = s.World.Player.Shield;
        Assert.InRange(tap, 4, 8);
        Run(s, 360);
        Assert.Equal(0, s.World.Player.Shield);
        Run(s, 130, i => Press(i == 0 ? ActionKind.Item3 : ActionKind.None) with { SmokeHeld = true });
        Assert.Equal((40f, 0), (s.World.Player.Shield, s.Satchel.Cachimbo));
        Assert.Equal(ActorState.Free, s.World.Player.State);
        Enemy ox = Put(s, "boi", 30);
        ox.BeginAttack(s.World.Content.Attacks["boi_pisao"]);
        Run(s, 40);
        Assert.Equal((100, 22f), (s.World.Player.Health, s.World.Player.Shield));

        s = Field();
        Enemy cactus = Put(s, "xiquexique", 100);
        cactus.Health = 1000;
        Enemy pig = Put(s, "caititu", 100, 26);
        pig.Health = 1000;
        Tap(s, ActionKind.Item2, 60);
        Assert.Equal(1, s.Satchel.Garrafas);
        Assert.True(1000 - cactus.Health > 2 * (1000 - pig.Health));
        Assert.True(pig.Health < 1000);
    }

    [Fact]
    public void Swigs_heal_forty_and_the_bodega_refills_them()
    {
        DemoSession s = Field();
        s.World.Player.Health = 30;
        Tap(s, ActionKind.Item1, 40);
        Assert.Equal((70, 1), (s.World.Player.Health, s.Satchel.Goles));
        s.Finish("balcao");
        Assert.Equal(2, s.Satchel.Goles);
    }

    [Fact]
    public void Upgrades_cost_coins_unlock_moves_and_can_be_free()
    {
        DemoSession s = Field();
        UpgradeDef reap = s.Data.Economy.Upgrades.Single(u => u.Id == "ceifa");
        Assert.False(s.Buy(reap));
        s.DebugCoins(25);
        Assert.True(s.Buy(reap));
        Assert.Equal(0, s.Coins);
        var swings = Run(s, 60, i => i switch { 0 or 8 => Press(ActionKind.Light), 17 => Press(ActionKind.Heavy), _ => InputFrame.Empty })
            .Where(e => e.Kind == SimEventKind.Swing).Select(e => e.Attack!.Id);
        Assert.Equal(["peixeira_1", "peixeira_2", "ceifa_180"], swings);
        s.FreeUpgrades = true;
        Assert.True(s.Buy(reap));
        Assert.Null(s.PriceOf(reap));
    }

    [Fact]
    public void Holding_the_knife_throws_it_once_learned()
    {
        DemoSession s = Field();
        InputFrame Hold(int i) => Press(i == 0 ? ActionKind.Light : ActionKind.None) with { LightHeld = true };
        Assert.DoesNotContain(Run(s, 60, Hold), e => e.Kind == SimEventKind.Thrown);
        Run(s, 60);
        s.Upgrades["arremesso"] = 1;
        Enemy bird = Put(s, "carcara", -72);
        s.World.Player.Facing = -Vector2.UnitX;
        InputFrame Aimed(int i) => Hold(i) with { Aim = Vector2.Normalize(bird.Position - s.World.Player.Position) };
        Assert.Contains(Run(s, 40, Aimed), e => e.Kind == SimEventKind.Thrown);
        Run(s, 20);
        Assert.True(!bird.Airborne, $"{bird.State} {bird.StateFrame} {bird.Position - s.World.Player.Position} {bird.Health}");
    }

    [Fact]
    public void Ox_that_charges_into_rock_stuns_itself()
    {
        DemoSession s = Field();
        PropPlace rock = s.Data.Region.Places.Last(p => p.Kind == "lajedo_grande");
        var at = new Vector2(rock.X, rock.Y - 10);
        s.World.Player.Position = at + new Vector2(-200, 0);
        Enemy ox = s.World.SpawnEnemy("boi", at + new Vector2(80, 0));
        ox.Enter(ActorState.Free);
        ox.Facing = -Vector2.UnitX;
        ox.BeginAttack(s.World.Content.Attacks["boi_chifrada"]);
        ox.StateFrame = 30;
        Assert.Contains(Run(s, 40), e => e.Kind == SimEventKind.WallSlam);
        Assert.Equal(ActorState.Staggered, ox.State);
    }

    [Fact]
    public void Beasts_never_enter_the_yard()
    {
        var s = new DemoSession(Data(), 5);
        Run(s, 100);
        s.DebugSkip();
        s.World.Player.Position = new Vector2(496, 680);
        Run(s, 200);
        s.World.Player.Position = new Vector2(496, 560);
        Run(s, 300);
        Assert.DoesNotContain(s.World.Enemies, e => e.Alive && !e.Def.Immortal && s.World.InSafeZone(e.Position));
    }

    [Fact]
    public void Reload_keeps_the_fight_going()
    {
        DemoSession s = Field();
        Enemy e = Put(s, "boi", 60);
        s.DebugCoins(9);
        s.World.Player.Health = 44;
        s.Reload(Data(t => t.Replace("\"upgrades_gratis_playtest\": false", "\"upgrades_gratis_playtest\": true")));
        Run(s, 5);
        Assert.Equal((44, 9, true, true), (s.World.Player.Health, s.Coins, s.FreeUpgrades, s.GateOpen));
        Assert.Contains(e, s.World.Enemies);
        Assert.Throws<InvalidDataException>(() => Data(t => t.Replace("fraction\": 0.5", "fraction\": 5")));
    }

    [Fact]
    public void Third_death_wears_the_gear_until_it_is_restored()
    {
        DemoSession s = Field();
        UpgradeDef lungs = s.Data.Economy.Upgrades.Single(u => u.Id == "folego");
        s.DebugCoins(15);
        Assert.True(s.Buy(lungs));
        for (int i = 1; i <= 3; i++)
        {
            Assert.Equal(120, s.World.Player.MaxStamina);
            s.World.Player.Position = new Vector2(700, 1180);
            s.World.Player.Health = 1;
            Put(s, "boi", 30).BeginAttack(s.World.Content.Attacks["boi_pisao"]);
            Run(s, 250);
            Assert.Equal(i, s.Wear);
        }
        Assert.True(s.Worn);
        Assert.Equal((100f, 1), (s.World.Player.MaxStamina, s.LevelsOwned));
        s.DebugCoins(100);
        Assert.False(s.Buy(lungs));
        int price = s.RepairPrice, coins = s.Coins;
        Assert.True(s.Repair());
        Assert.Equal((120f, coins - price), (s.World.Player.MaxStamina, s.Coins));
    }

    [Fact]
    public void Saved_progress_comes_back_whole()
    {
        DemoSession s = Field();
        s.DebugCoins(100);
        UpgradeDef lungs = s.Data.Economy.Upgrades.Single(u => u.Id == "folego");
        s.Buy(lungs);
        s.DebugJump(20);
        var again = new DemoSession(Data(), 1);
        again.Import(DemoSave.FromJson(s.Export().ToJson())!);
        Assert.Equal((85, 1, DemoStage.Hunt, true), (again.Coins, again.LevelsOwned, again.Stage, again.GateOpen));
        Assert.Equal(120, again.World.Player.MaxStamina);
        Assert.Equal(s.Hour.Hour, again.Hour.Hour);
        Assert.Null(DemoSave.FromJson("{estragado"));
    }

    /// <summary>Contas prometidas no comentário de demo_upgrades_economy.json.</summary>
    [Fact]
    public void Economy_is_balanced()
    {
        DemoContent d = Data();
        double map = d.Region.Camps.SelectMany(c => c.Enemies).Sum(e => e.Value * (d.Economy.Coins[e.Key].Min + d.Economy.Coins[e.Key].Max) / 2.0);
        int all = d.Economy.Upgrades.Sum(u => u.Prices.Sum());
        Assert.InRange(all / map, 3, 4);
        double first = d.Region.Camps[0].Enemies.Sum(e => e.Value * (d.Economy.Coins[e.Key].Min + d.Economy.Coins[e.Key].Max) / 2.0);
        Assert.True(d.Economy.Upgrades.Min(u => u.Prices[0]) <= 2 * first);
        // Conserto com metade das melhorias custa menos que uma melhoria cara: morrer dói, mas não trava.
        Assert.True(d.Economy.Upgrades.Sum(u => u.Prices.Count) / 2 * d.Economy.RepairPerLevel <= map / 4);
    }

    [Fact]
    public void Whole_loop_from_first_talk_to_first_upgrade()
    {
        var s = new DemoSession(Data(), 11);
        Player lu = s.World.Player;
        Run(s, 100);
        lu.Position = s.Data.Region.Fulo.Vector + new Vector2(-10, 30);
        Assert.Equal("intro", s.Talk());
        s.Finish("intro");
        Enemy dummy = s.World.Enemies.Single(e => e.Def.Immortal);
        lu.Position = dummy.Position + new Vector2(-28, 0);
        for (int i = 0; i < 3; i++) Tap(s, ActionKind.Light, 30);
        Assert.Equal(Lesson.Facao, s.Lesson);
        Tap(s, ActionKind.Heavy, 60);
        Assert.Equal(Lesson.Chicote, s.Lesson);
        Tap(s, ActionKind.Whip, 60);
        Tap(s, ActionKind.Dodge, 40);
        Assert.Equal(Lesson.Investida, s.Lesson);
        Run(s, 50, i => new InputFrame(-Vector2.UnitX, default, i == 0 ? ActionKind.Dodge : ActionKind.None) { EvadeHeld = true });
        Assert.Equal(Lesson.Aparar, s.Lesson);
        Run(s, 30);
        lu.Position = dummy.Position + new Vector2(-28, 0);
        for (int t = 0; t < 400 && s.Lesson == Lesson.Aparar; t++)
        {
            // Quem está aprendendo volta para perto do boneco depois de apanhar.
            if (lu.State == ActorState.Free) lu.Position = dummy.Position + new Vector2(-28, 0);
            s.Step(dummy.Phase == AttackPhase.Startup && dummy.StateFrame == dummy.Attack!.Startup - 4 ? Press(ActionKind.Parry) : InputFrame.Empty);
        }
        Assert.Equal(Lesson.Execucao, s.Lesson);
        for (int i = 0; i < 6 && s.World.FindDevourable() is null; i++) Tap(s, ActionKind.Heavy, 45);
        Tap(s, ActionKind.Devour, 40);
        Assert.Equal(DemoStage.Mission, s.Stage);
        lu.Position = s.Data.Region.Fulo.Vector + new Vector2(-10, 30);
        Assert.Equal("missao", s.Talk());
        s.Finish("missao");
        Assert.True(s.GateOpen);

        // Mata um bando: as moedas caem e são recolhidas.
        lu.Position = new Vector2(496, 800);
        Run(s, 40);
        lu.Position = s.World.Enemies.First(e => e.Camp == 0).Position;
        s.DebugKill();
        Run(s, 200);
        Assert.True(s.Coins > 0);
        lu.Position = s.Data.Region.Fulo.Vector + new Vector2(-10, 30);
        Assert.Equal("caca", s.Talk());
        Assert.True(s.Finish("caca", "loja"));
        s.DebugCoins(1000);
        foreach (UpgradeDef u in s.Data.Economy.Upgrades) while (s.PriceOf(u) is not null) Assert.True(s.Buy(u));
        Assert.True(s.MissionReady);
        Assert.Equal("missao_fim", s.Talk());
        s.Finish("missao_fim");
        Assert.Equal(DemoStage.Done, s.Stage);
    }
}
