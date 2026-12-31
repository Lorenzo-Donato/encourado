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

    /// <summary>Custo de fôlego. Sem fôlego suficiente o golpe é recusado.</summary>
    public float Stamina { get; set; }
    /// <summary>Fôlego devolvido uma vez por golpe que acerta alguém.</summary>
    public float StaminaGain { get; set; }
    /// <summary>Fração do dano causado que recupera sangue reclamável.</summary>
    public float Reclaim { get; set; }
    /// <summary>Quantos alvos levam dano cheio; os demais recebem CleaveFalloff do dano.</summary>
    public int CleaveFull { get; set; } = 99;
    public float CleaveFalloff { get; set; } = 1;
    /// <summary>Falso: só os alvos de dano cheio são interrompidos. Separa golpe individual de controle de grupo.</summary>
    public bool StaggersAll { get; set; }
    /// <summary>Multiplicador contra alvos já atordoados: recompensa preparar a finalização.</summary>
    public float StaggeredBonus { get; set; } = 1;
    public bool BreaksGuard { get; set; }
    /// <summary>Maior que zero: o golpe dispara um projétil em vez de atingir em arco.</summary>
    public float ProjectileSpeed { get; set; }
    public float ProjectileRadius { get; set; } = 5;

    // Demo v1
    /// <summary>peixeira, facao ou chicote. Trocar de arma alimenta o Frenesi.</summary>
    public string? Weapon { get; set; }
    /// <summary>Pilhas de Talho Aberto aplicadas por acerto.</summary>
    public int Wound { get; set; }
    /// <summary>Consome o Talho Aberto por dano e sangue extras.</summary>
    public bool Detonates { get; set; }
    /// <summary>Golpe que só existe com esta melhoria no nível indicado; sem ela, vale Fallback.</summary>
    public string? Upgrade { get; set; }
    public int UpgradeLevel { get; set; } = 1;
    public string? Fallback { get; set; }
    public bool Pulls { get; set; }
    /// <summary>Ticks de sangramento no jogador (sem sangue reclamável).</summary>
    public int Bleed { get; set; }
    /// <summary>Tiros em leque quando o atirador está zumbificado.</summary>
    public int NightFan { get; set; } = 1;
    /// <summary>Maior que zero: bater em obstáculo durante o avanço atordoa quem atacou por estes ticks.</summary>
    public int SplatStun { get; set; }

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
    /// <summary>Distância que tenta manter. Zero: corpo a corpo.</summary>
    public float KeepDistance { get; set; }
    /// <summary>Abertura em graus da guarda frontal. Zero: não bloqueia.</summary>
    public float GuardArc { get; set; }
    /// <summary>Passa por cima de obstáculos enquanto não for atingido.</summary>
    public bool Flies { get; set; }
    // Demo v1
    /// <summary>Não sai do lugar, nem empurrado.</summary>
    public bool Rooted { get; set; }
    /// <summary>Boneco de treino: a vida volta em vez de acabar.</summary>
    public bool Immortal { get; set; }
    /// <summary>Distância em que percebe o jogador andando normalmente.</summary>
    public float Aggro { get; set; } = 190;
    /// <summary>Graus por segundo para virar. Zero: vira na hora.</summary>
    public float TurnRate { get; set; }
    public string? Secondary { get; set; }
    public float SecondaryRange { get; set; }
    /// <summary>Etiquetas da tabela de fraquezas (fauna, planta, zumbi, vampiro).</summary>
    public List<string> Tags { get; set; } = [];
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
    public float Stamina { get; set; } = 100;
    public float StaminaRegen { get; set; } = 34;
    public int StaminaDelay { get; set; } = 30;
    public float DodgeStamina { get; set; } = 18;
    public float DashStamina { get; set; } = 16;
    /// <summary>Esquiva sem fôlego ainda sai, mas protege menos: o jogador nunca fica sem resposta.</summary>
    public int TiredInvulnerable { get; set; } = 6;
    public float ReclaimFraction { get; set; } = 0.7f;
    public float ReclaimCap { get; set; } = 40;
    public int ReclaimHold { get; set; } = 60;
    public float ReclaimDecay { get; set; } = 14;
    public float DevourRange { get; set; } = 44;
    public int DevourFrames { get; set; } = 40;
    public float DevourThreshold { get; set; } = 0.4f;
    public float DevourHealBase { get; set; } = 5;
    public float DevourHealThirst { get; set; } = 15;
    public float DevourQuench { get; set; } = 32;
    public float ThirstStart { get; set; } = 40;
    public float ThirstPerSecond { get; set; } = 1.1f;
    /// <summary>Em ordem crescente de From; vale a última cujo limite foi atingido.</summary>
    public List<ThirstState> ThirstStates { get; set; } = [new ThirstState { Id = "sedento" }];
    public float AimAssistRange { get; set; } = 74;
    public float AimAssistDegrees { get; set; } = 40;
}

public sealed record ThirstState
{
    public required string Id { get; init; }
    public float From { get; set; }
    public float Damage { get; set; } = 1;
    public float Reclaim { get; set; } = 1;
    public float StaminaRegen { get; set; } = 1;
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
    /// <summary>Regras da Demo v1. Ausente na arena de teste, que segue com as regras antigas.</summary>
    public DemoRules? Demo { get; set; }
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
    /// <summary>Uma cerca viva pode barrar o passo sem barrar tiro nem visão.</summary>
    public bool BlocksShots { get; set; } = true;
    public bool BlocksSight { get; set; } = true;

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
    public DemoRules? Demo { get; }

    public CombatContent(CombatFile combat, EncounterDef encounter)
    {
        Player = combat.Player;
        Impact = combat.Impact;
        Demo = combat.Demo;
        Encounter = encounter;
        Attacks = combat.Attacks.ToDictionary(a => a.Id);
        Enemies = combat.Enemies.ToDictionary(e => e.Id);
        Validate();
    }

    public static CombatContent Parse(string combatJson, string encounterJson) => new(ReadCombat(combatJson), ReadEncounter(encounterJson));

    public static CombatFile ReadCombat(string json) =>
        JsonSerializer.Deserialize(json, ContentJson.Default.CombatFile) ?? throw new InvalidDataException("Combate vazio.");

    public static EncounterDef ReadEncounter(string json) =>
        JsonSerializer.Deserialize(json, ContentJson.Default.EncounterDef) ?? throw new InvalidDataException("Encontro vazio.");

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
            NeedAttack(a.Fallback, a.Id);
            if (a.Startup < 1 || a.Active < 1 || a.Recovery < 1)
                throw new InvalidDataException($"'{a.Id}' precisa de startup, active e recovery positivos.");
        }
        if (Player.ThirstStates.Count == 0 || Player.ThirstStates[0].From > 0)
            throw new InvalidDataException("thirstStates precisa começar em 0.");
        foreach (EnemyDef e in Enemies.Values) { NeedAttack(e.Attack, e.Id); NeedAttack(e.Secondary, e.Id); }
        if (Demo is not null)
            foreach (string id in new[] { Demo.Whip.Attack, Demo.Throw.Attack, Demo.Items.FireBottle.Attack }) NeedAttack(id, "demo");
        if (Encounter.Waves.Count == 0) throw new InvalidDataException("O encontro não tem ondas.");
        foreach (SpawnGroup g in Encounter.Waves.SelectMany(w => w.Groups))
            if (!Enemies.ContainsKey(g.Enemy)) throw new InvalidDataException($"Onda usa o inimigo inexistente '{g.Enemy}'.");
    }
}
