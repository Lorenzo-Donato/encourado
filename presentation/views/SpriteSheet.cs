using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace Encourado.Game;

public sealed record SheetAnim(int Start, int Count, int[] Peak);

public sealed record SheetData(int Cell, int Feet, int Height, Dictionary<string, SheetAnim> Anims);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SheetData))]
internal sealed partial class SheetJson : JsonSerializerContext;

/// <summary>Folha de 8 direções descrita por JSON. Ver tools/build_sheets.py.</summary>
public sealed class SpriteSheet
{
    public const int Directions = 8;

    public Texture2D Texture { get; }
    public SheetData Data { get; }
    public int Columns { get; }

    private static readonly Dictionary<string, SpriteSheet> Loaded = [];

    /// <summary>Uma leitura por personagem: inimigos nascem no meio da luta e não podem engasgar o quadro.</summary>
    public static SpriteSheet Get(string id) => Loaded.TryGetValue(id, out SpriteSheet? s) ? s : Loaded[id] = new SpriteSheet(id);

    /// <summary>Solta as texturas antes de o motor encerrar.</summary>
    public static void Unload() => Loaded.Clear();

    private SpriteSheet(string id)
    {
        string path = $"res://assets/sprites/{id}";
        Texture = GD.Load<Texture2D>(path + ".png");
        Data = JsonSerializer.Deserialize(Godot.FileAccess.GetFileAsString(path + ".json"), SheetJson.Default.SheetData)!;
        Columns = Texture.GetWidth() / Data.Cell;
    }

    /// <summary>Linhas em sentido anti-horário a partir do sul.</summary>
    public static int Row(Vector2 facing) => Mathf.PosMod(Mathf.RoundToInt((Mathf.Pi / 2 - facing.Angle()) / (Mathf.Pi / 4)), Directions);

    public SheetAnim? Find(string name) => Data.Anims.GetValueOrDefault(name);
}
