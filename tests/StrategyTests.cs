using Encourado.Core;
using Xunit;
using Xunit.Abstractions;

namespace Encourado.Tests;

/// <summary>Compara estratégias em encontros fixos. Procura domínio, não mede diversão.</summary>
public class StrategyTests(ITestOutputHelper output)
{
    private const int Seeds = 24, Limit = 60 * 120;

    public static readonly (string Name, WaveDef Wave)[] Encounters =
    [
        ("enxame", new WaveDef { Groups = [new("caititu", 24)], MaxAlive = 14, SpawnInterval = 8, MaxAttackers = 3 }),
        ("brutos", new WaveDef { Groups = [new("boi", 5)], MaxAlive = 3, SpawnInterval = 30, MaxAttackers = 2 }),
        ("misto", new WaveDef { Groups = [new("caititu", 16), new("boi", 3)], MaxAlive = 13, SpawnInterval = 10, MaxAttackers = 3 }),
        ("à distância", new WaveDef { Groups = [new("caititu", 12), new("xiquexique", 5)], MaxAlive = 12, SpawnInterval = 10, MaxAttackers = 4 }),
        ("guarda", new WaveDef { Groups = [new("caititu", 10), new("peba", 4)], MaxAlive = 11, SpawnInterval = 12, MaxAttackers = 3 }),
        ("rasante", new WaveDef { Groups = [new("caititu", 10), new("carcara", 6)], MaxAlive = 12, SpawnInterval = 10, MaxAttackers = 3 }),
    ];

    private record Result(double Win, double Seconds, double Damage, double Reclaimed, double Devours, double Score);

    private static Result Run(WaveDef wave, BotStyle style)
    {
        int wins = 0;
        double ticks = 0, damage = 0, reclaimed = 0, devours = 0;
        for (int seed = 0; seed < Seeds; seed++)
        {
            CombatFile combat = CombatTests.CombatFile();
            EncounterDef arena = CombatTests.EncounterFile() with { Waves = [wave] };
            var w = new CombatWorld(new CombatContent(combat, arena), seed);
            var bot = new BotPilot(seed, 0.45f, style: style);
            int i = 0;
            for (; i < Limit && w.Player.Alive && w.Director.WaveIndex == 0; i++) w.Step(bot.Decide(w));
            if (w.Director.WaveIndex > 0) wins++;
            ticks += i;
            damage += w.DamageTaken;
            reclaimed += w.Reclaimed;
            devours += w.Devours;
        }
        double win = wins / (double)Seeds, seconds = ticks / Seeds / 60, hurt = damage / Seeds;
        return new(win, seconds, hurt, reclaimed / Seeds, devours / Seeds, win * 100 - hurt * 0.4 - seconds * 0.6);
    }

    [Fact]
    public void No_single_attack_dominates()
    {
        List<double> lightGap = [], loopGap = [];
        foreach ((string name, WaveDef wave) in Encounters)
        {
            var scores = new Dictionary<BotStyle, Result>();
            foreach (BotStyle style in Enum.GetValues<BotStyle>())
            {
                Result r = scores[style] = Run(wave, style);
                output.WriteLine($"| {name,-11} | {style,-9} | {r.Win,4:P0} | {r.Seconds,5:F1} | {r.Damage,5:F0} | {r.Reclaimed,4:F0} | {r.Devours,4:F1} | {r.Score,5:F0} |");
            }
            double mixed = scores[BotStyle.Mixed].Score;
            Assert.True(mixed > scores[BotStyle.HeavyOnly].Score, $"{name}: pesado sozinho venceu a mistura");
            Assert.True(mixed > scores[BotStyle.Kiter].Score, $"{name}: juntar a horda venceu a mistura");
            loopGap.Add(mixed - scores[BotStyle.WhirlLoop].Score);
            Assert.True(scores[BotStyle.Kiter].Win > 0.5, $"{name}: juntar a horda deixou de ser viável");
            lightGap.Add(mixed - scores[BotStyle.LightOnly].Score);
        }
        // O leve pode empatar em enxames, mas precisa perder com folga em algum encontro.
        Assert.True(lightGap.Max() > 8, $"leve sozinho nunca perde: {string.Join(", ", lightGap)}");
        // O giro é a ferramenta de enxame: pode ganhar ali, não em tudo.
        output.WriteLine($"| vantagem da mistura sobre leve-leve-giro: {string.Join(", ", loopGap.Select(g => g.ToString("F0")))} |");
        Assert.True(loopGap.Max() > 0, "leve-leve-giro venceu a mistura em todos os encontros");
        Assert.True(lightGap.Min() > -6, $"leve sozinho vence com folga: {string.Join(", ", lightGap)}");
    }

    private double Campaign(string name, float evade, BotStyle style, bool devours, out double survival)
    {
        double waves = 0;
        int alive = 0;
        for (int seed = 0; seed < Seeds; seed++)
        {
            var w = new CombatWorld(new CombatContent(CombatTests.CombatFile(), CombatTests.EncounterFile()), seed);
            var bot = new BotPilot(seed, evade, style: style, devours: devours);
            for (int i = 0; i < 60 * 300 && w.Player.Alive; i++) w.Step(bot.Decide(w));
            waves += w.Director.WaveIndex;
            if (w.Player.Alive) alive++;
        }
        survival = alive / (double)Seeds;
        output.WriteLine($"| campanha {name}: ondas {waves / Seeds:F1}, vivo aos 5 min {survival:P0} |");
        return waves / Seeds;
    }

    /// <summary>Regressões da revisão de balanceamento: laço sem esquiva e devorar que só atrapalha.</summary>
    [Fact]
    public void No_dodge_free_loop_survives_and_devouring_pays_off()
    {
        Campaign("leve-leve-giro sem esquiva", 0, BotStyle.WhirlLoop, false, out double loop);
        double skilled = Campaign("mista, esquiva 90%", 0.9f, BotStyle.Mixed, true, out _);
        double with = Campaign("mista, esquiva 50%, devora", 0.5f, BotStyle.Mixed, true, out _);
        double without = Campaign("mista, esquiva 50%, nunca devora", 0.5f, BotStyle.Mixed, false, out _);
        Assert.True(loop < 0.1, $"laço sem esquiva sobrevive em {loop:P0}");
        Assert.True(with > without, $"devorar atrapalha: {with:F1} contra {without:F1}");
        Assert.True(skilled > with, "esquivar deixou de compensar");
    }
}
