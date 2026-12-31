using System.Text.Json;
using System.Text.Json.Serialization;

namespace Encourado.Core;

public sealed record Point(float X, float Y)
{
    [JsonIgnore] public System.Numerics.Vector2 Vector => new(X, Y);
}

/// <summary>Colisão de uma peça do mapa. W ou H zero: só enfeite. A peça fica apoiada no ponto (x, y).</summary>
public sealed record PropDef
{
    public float W { get; set; }
    public float H { get; set; }
    public bool BlocksShots { get; set; } = true;
    public bool BlocksSight { get; set; } = true;
    /// <summary>Quadro em props_hub_e_caatinga.png, ou -1 para usar assets/tiles/{Tile}.png.</summary>
    public int Cell { get; set; } = -1;
    public string? Tile { get; set; }
    /// <summary>Linha do quadro que toca o chão.</summary>
    public int Foot { get; set; }
}

public sealed record PropPlace(string Kind, float X, float Y);

public sealed record CampDef
{
    public required float X { get; init; }
    public required float Y { get; init; }
    public required Dictionary<string, int> Enemies { get; init; }
    /// <summary>Reforço nas horas de bicho zumbificado.</summary>
    public Dictionary<string, int> Night { get; set; } = [];
}

/// <summary>Mapa contínuo da demo (data/world/demo_regiao.json).</summary>
public sealed record RegionDef
{
    public required float Width { get; init; }
    public required float Height { get; init; }
    public required Box SafeZone { get; init; }
    public required Point PontoRiscado { get; init; }
    public required Point Bodega { get; init; }
    public required Point Fulo { get; init; }
    public required Point Balcao { get; init; }
    public required Point Boneco { get; init; }
    public required Point Porteira { get; init; }
    public required Box PorteiraBox { get; init; }
    public float TalkRange { get; set; } = 54;
    public required List<Box> Solids { get; init; }
    public required Dictionary<string, PropDef> Props { get; init; }
    public required List<PropPlace> Places { get; init; }
    /// <summary>Trilha de areia, em blocos de tiles 32 x 32.</summary>
    public required List<Box> Trail { get; init; }
    public required List<CampDef> Camps { get; init; }

    public const string GateKind = "porteira";

    public EncounterDef ToEncounter(bool gateOpen)
    {
        var obstacles = Solids.Select(b => new ObstacleDef("solido", b.X, b.Y, b.W, b.H)).ToList();
        foreach (PropPlace p in Places)
        {
            PropDef d = Props[p.Kind];
            if (d.W <= 0 || d.H <= 0) continue;
            obstacles.Add(new ObstacleDef(p.Kind, p.X - d.W / 2, p.Y - d.H, d.W, d.H) { BlocksShots = d.BlocksShots, BlocksSight = d.BlocksSight });
        }
        if (!gateOpen) obstacles.Add(new ObstacleDef(GateKind, PorteiraBox.X, PorteiraBox.Y, PorteiraBox.W, PorteiraBox.H));
        return new EncounterDef { Id = "demo_regiao", Width = Width, Height = Height, Obstacles = obstacles, Waves = [new WaveDef { Groups = [] }] };
    }
}

public sealed record CoinRange(int Min, int Max);

public sealed record DropChances
{
    public float Erva { get; set; } = 0.08f;
    public float Charuto { get; set; } = 0.04f;
    public float Garrafa { get; set; } = 0.04f;
    public float Pemba { get; set; } = 0.03f;
}

public sealed record UpgradeDef
{
    public required string Id { get; init; }
    /// <summary>Preço de cada nível, em moedas.</summary>
    public required List<int> Prices { get; init; }
    public required string Pt { get; init; }
    public required string En { get; init; }
    public required string DescPt { get; init; }
    public required string DescEn { get; init; }
}

public sealed record TrackDef(string Id, string Pt, string En, List<UpgradeDef> Upgrades);

public sealed record ShopItem(PickupKind Kind, int Price, string Pt, string En);

public sealed record StartKit
{
    public int Garrafas { get; set; } = 2;
    public int Charutos { get; set; }
    public int Pembas { get; set; } = 1;
}

public sealed record EconomyFile
{
    [JsonPropertyName("upgrades_gratis_playtest")] public bool FreeUpgrades { get; set; }
    [JsonPropertyName("disguise_enabled_in_demo")] public bool Disguise { get; set; }
    [JsonPropertyName("death_coin_loss_fraction")] public float DeathCoinLoss { get; set; } = 0.5f;
    /// <summary>A cada tantas mortes o equipamento gasta: as melhorias param de valer até regenerar. Zero desliga.</summary>
    [JsonPropertyName("desgaste_mortes")] public int WearDeaths { get; set; } = 3;
    /// <summary>Moedas para regenerar, por nível comprado.</summary>
    [JsonPropertyName("regenerar_por_nivel")] public int RepairPerLevel { get; set; } = 3;
    [JsonPropertyName("moedas_por_bicho")] public required Dictionary<string, CoinRange> Coins { get; init; }
    [JsonPropertyName("achados")] public DropChances Drops { get; set; } = new();
    [JsonPropertyName("comeco")] public StartKit Start { get; set; } = new();
    [JsonPropertyName("trilhas")] public required List<TrackDef> Tracks { get; init; }
    [JsonPropertyName("balcao")] public required List<ShopItem> Shop { get; init; }
    /// <summary>Quanto cada nível soma aos números do Lu.</summary>
    [JsonPropertyName("folego_por_nivel")] public float StaminaPerLevel { get; set; } = 20;
    [JsonPropertyName("respiro_por_nivel")] public float RegenPerLevel { get; set; } = 0.2f;

    public IEnumerable<UpgradeDef> Upgrades => Tracks.SelectMany(t => t.Upgrades);
}

public sealed record ChoiceDef(string Pt, string En, string Action);

public sealed record LineDef
{
    /// <summary>Busto em assets/portraits, sem extensão: lu_neutro, fulo_serio...</summary>
    public required string Portrait { get; init; }
    public required string Pt { get; init; }
    public required string En { get; init; }
}

public sealed record SceneDef
{
    public required List<LineDef> Lines { get; init; }
    public List<ChoiceDef> Choices { get; set; } = [];
}

public sealed record CaptionDef(string Pt, string En)
{
    /// <summary>Versão para os controles de toque, quando a dica cita teclas.</summary>
    public string? PtTouch { get; set; }
    public string? EnTouch { get; set; }
}

public sealed record DialogueFile
{
    public required Dictionary<string, SceneDef> Scenes { get; init; }
    /// <summary>Onde começa o recorte horizontal de um busto vertical, em fração da altura. Busto já horizontal ignora.</summary>
    public Dictionary<string, float> PortraitTop { get; set; } = [];
    public required Dictionary<string, CaptionDef> Captions { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(RegionDef))]
[JsonSerializable(typeof(EconomyFile))]
[JsonSerializable(typeof(DialogueFile))]
[JsonSerializable(typeof(DemoSave))]
internal sealed partial class DemoJson : JsonSerializerContext;

/// <summary>Os quatro JSON da demo, lidos e conferidos juntos. Erro em um deles não troca nenhum.</summary>
public sealed class DemoContent
{
    public required CombatFile Combat { get; init; }
    public required RegionDef Region { get; init; }
    public required EconomyFile Economy { get; init; }
    public required DialogueFile Dialogue { get; init; }

    public static DemoContent Parse(string combat, string region, string economy, string dialogue)
    {
        var content = new DemoContent
        {
            Combat = CombatContent.ReadCombat(combat),
            Region = JsonSerializer.Deserialize(region, DemoJson.Default.RegionDef)!,
            Economy = JsonSerializer.Deserialize(economy, DemoJson.Default.EconomyFile)!,
            Dialogue = JsonSerializer.Deserialize(dialogue, DemoJson.Default.DialogueFile)!,
        };
        content.Validate();
        return content;
    }

    private void Validate()
    {
        static void Need(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }
        Need(Combat.Demo is not null, "demo_combat_tuning.json precisa da chave 'demo'.");
        Need(Combat.Demo!.Clock.Hours.Count == 8, "clock.hours precisa das 8 faixas de 3 horas.");
        Need(Combat.Demo.Clock.SecondsPerBlock > 0, "clock.secondsPerBlock precisa ser positivo.");
        Need(Economy.DeathCoinLoss is >= 0 and <= 1, "death_coin_loss_fraction vai de 0 a 1.");
        HashSet<string> enemies = Combat.Enemies.Select(e => e.Id).ToHashSet(), upgrades = Economy.Upgrades.Select(u => u.Id).ToHashSet();
        foreach (string id in Region.Camps.SelectMany(c => c.Enemies.Keys.Concat(c.Night.Keys)))
            Need(enemies.Contains(id), $"Acampamento usa o bicho inexistente '{id}'.");
        Need(enemies.Contains(DemoSession.DummyId), "Falta o boneco de treino.");
        foreach (PropPlace p in Region.Places) Need(Region.Props.ContainsKey(p.Kind), $"Peça sem definição: '{p.Kind}'.");
        foreach (AttackDef a in Combat.Attacks) Need(a.Upgrade is null || upgrades.Contains(a.Upgrade), $"'{a.Id}' pede a melhoria inexistente '{a.Upgrade}'.");
        foreach (string id in DemoSession.SceneIds) Need(Dialogue.Scenes.ContainsKey(id), $"Falta o diálogo '{id}'.");
        foreach (string id in DemoSession.CaptionIds) Need(Dialogue.Captions.ContainsKey(id), $"Falta a legenda '{id}'.");
    }
}
