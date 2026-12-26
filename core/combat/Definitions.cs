using System.Text.Json;
using System.Text.Json.Serialization;

namespace Encourado.Core;

// Propriedades com valor padrão usam "set": o gerador de System.Text.Json zera padrões de "init" ausentes no JSON.

/// <summary>Durações em ticks de 1/60 s, distâncias em pixels, velocidades em pixels por segundo.</summary>
public sealed record AttackDef
{
    public required string Id { get; init; }
    public required int Startup { get; init; }
    public required int Active { get; init; }
    public required int Recovery { get; init; }
    /// <summary>Tick a partir do qual o próximo golpe do combo pode sair.</summary>
    public int ComboFrom { get; init; }
    public required int Damage { get; init; }
    public required float Range { get; init; }
    public required float Arc { get; init; }
    public float Knockback { get; init; }
    public int Hitstop { get; init; }
    public int Stagger { get; init; }
    /// <summary>Interrompe alvos cujo Poise seja menor ou igual a este valor.</summary>
    public int Impact { get; set; } = 1;
    public float Lunge { get; init; }
    /// <summary>Golpe comprometido: a esquiva não cancela a preparação.</summary>
    public bool Commit { get; init; }
    /// <summary>Alvos arremessados derrubam outros e se machucam em paredes.</summary>
    public bool Launches { get; init; }
    public float Shake { get; init; }
    public string? NextLight { get; init; }
    public string? NextHeavy { get; init; }

    [JsonIgnore] public int Total => Startup + Active + Recovery;
}

public sealed record EnemyDef
{
    public required string Id { get; init; }
    public required int Health { get; init; }
    public required float Radius { get; init; }
    public required float Speed { get; init; }
    public float Mass { get; set; } = 1;
    public int Poise { get; init; }
    public required string Attack { get; init; }
    public required float AttackRange { get; init; }
    public int CooldownMin { get; set; } = 50;
    public int CooldownMax { get; set; } = 100;
}

public sealed record PlayerDef
{
    public int Health { get; set; } = 100;
    public float Radius { get; set; } = 9;
    public float Speed { get; set; } = 150;
    public float Acceleration { get; set; } = 1800;
    public int BufferWindow { get; set; } = 10;
    public int ComboGrace { get; set; } = 16;
    public string LightOpener { get; set; } = "light_1";
    public string HeavyOpener { get; set; } = "heavy";
    public string DashLight { get; set; } = "dash_light";
    public string DashHeavy { get; set; } = "dash_heavy";
    public int DodgeFrames { get; set; } = 18;
    public int DodgeInvulnerable { get; set; } = 13;
    public float DodgeSpeed { get; set; } = 330;
    public int DodgeCooldown { get; set; } = 8;
    public int DashFrames { get; set; } = 14;
    public float DashSpeed { get; set; } = 440;
    public int DashCooldown { get; set; } = 45;
    public int DashDamage { get; set; } = 4;
    public float DashShove { get; set; } = 210;
    public int HurtInvulnerable { get; set; } = 42;
    public float AimAssistRange { get; set; } = 74;
    public float AimAssistDegrees { get; set; } = 40;
}

public sealed record ImpactRules
{
    public float LaunchSpeed { get; set; } = 170;
    public int BowlDamage { get; set; } = 8;
    public float BowlTransfer { get; set; } = 0.55f;
    public int WallDamage { get; set; } = 14;
}

public sealed record CombatFile
{
    public PlayerDef Player { get; set; } = new();
    public ImpactRules Impact { get; set; } = new();
    public required List<AttackDef> Attacks { get; init; }
    public required List<EnemyDef> Enemies { get; init; }
}

public sealed record SpawnGroup(string Enemy, int Count);

public sealed record WaveDef
{
    public required List<SpawnGroup> Groups { get; init; }
    public int MaxAlive { get; set; } = 12;
    public int SpawnInterval { get; set; } = 20;
    public int MaxAttackers { get; set; } = 2;
}

public sealed record ObstacleDef(string Kind, float X, float Y, float W, float H)
{
    [JsonIgnore] public Box Box => new(X, Y, W, H);
}

public sealed record EncounterDef
{
    public required string Id { get; init; }
    public required float Width { get; init; }
    public required float Height { get; init; }
    public int Intermission { get; set; } = 100;
    public float IntermissionHeal { get; set; } = 0.3f;
    /// <summary>Crescimento por onda depois que a lista termina.</summary>
    public float EndlessGrowth { get; set; } = 0.2f;
    public required List<ObstacleDef> Obstacles { get; init; }
    public required List<WaveDef> Waves { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(CombatFile))]
[JsonSerializable(typeof(EncounterDef))]
internal sealed partial class ContentJson : JsonSerializerContext;

/// <summary>Conteúdo validado. Referências quebradas falham no carregamento, não no meio da luta.</summary>
public sealed class CombatContent
{
    public PlayerDef Player { get; }
    public ImpactRules Impact { get; }
    public EncounterDef Encounter { get; }
    public IReadOnlyDictionary<string, AttackDef> Attacks { get; }
    public IReadOnlyDictionary<string, EnemyDef> Enemies { get; }

    public CombatContent(CombatFile combat, EncounterDef encounter)
    {
        Player = combat.Player;
        Impact = combat.Impact;
        Encounter = encounter;
        Attacks = combat.Attacks.ToDictionary(a => a.Id);
        Enemies = combat.Enemies.ToDictionary(e => e.Id);
        Validate();
    }

    public static CombatContent Parse(string combatJson, string encounterJson) => new(
        JsonSerializer.Deserialize(combatJson, ContentJson.Default.CombatFile) ?? throw new InvalidDataException("Combate vazio."),
        JsonSerializer.Deserialize(encounterJson, ContentJson.Default.EncounterDef) ?? throw new InvalidDataException("Encontro vazio."));

    private void Validate()
    {
        void NeedAttack(string? id, string owner)
        {
            if (id is not null && !Attacks.ContainsKey(id))
                throw new InvalidDataException($"'{owner}' referencia o ataque inexistente '{id}'.");
        }

        foreach (string id in new[] { Player.LightOpener, Player.HeavyOpener, Player.DashLight, Player.DashHeavy })
            NeedAttack(id, "player");
        foreach (AttackDef a in Attacks.Values)
        {
            NeedAttack(a.NextLight, a.Id);
            NeedAttack(a.NextHeavy, a.Id);
            if (a.Startup < 1 || a.Active < 1 || a.Recovery < 1)
                throw new InvalidDataException($"'{a.Id}' precisa de startup, active e recovery positivos.");
        }
        foreach (EnemyDef e in Enemies.Values) NeedAttack(e.Attack, e.Id);
        if (Encounter.Waves.Count == 0) throw new InvalidDataException("O encontro não tem ondas.");
        foreach (SpawnGroup g in Encounter.Waves.SelectMany(w => w.Groups))
            if (!Enemies.ContainsKey(g.Enemy)) throw new InvalidDataException($"Onda usa o inimigo inexistente '{g.Enemy}'.");
    }
}
