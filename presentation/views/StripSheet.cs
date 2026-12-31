using System.Text.Json;
using Godot;

namespace Encourado.Game;

/// <summary>Tira de uma direção com o JSON do pacote de arte (cell_size, foot_y, animations). Ver assets/sprites/npcs.</summary>
public sealed class StripSheet
{
    private sealed record Anim(int Start, int Count, float Fps, bool Loop);

    private static readonly Dictionary<string, StripSheet> Loaded = [];
    private readonly Dictionary<string, Anim> _anims = [];

    public Texture2D Texture { get; }
    public int Cell { get; }
    public int FootY { get; }
    public int Height { get; }
    public int Columns { get; }

    public static StripSheet Get(string path) => Loaded.TryGetValue(path, out StripSheet? s) ? s : Loaded[path] = new StripSheet(path);
    public static void Unload() => Loaded.Clear();

    private StripSheet(string path)
    {
        Texture = GD.Load<Texture2D>(path + ".png");
        using JsonDocument json = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path + ".json"));
        JsonElement root = json.RootElement;
        int Int(string key, int fallback) => root.TryGetProperty(key, out JsonElement v) ? v.GetInt32() : fallback;
        Cell = Int("cell_size", 80);
        FootY = Int("foot_y", 73);
        Height = Int("height", 60);
        Columns = Texture.GetWidth() / Cell;
        foreach (JsonProperty a in root.GetProperty("animations").EnumerateObject())
            _anims[a.Name] = new Anim(a.Value.GetProperty("start_frame").GetInt32(), a.Value.GetProperty("frame_count").GetInt32(),
                a.Value.GetProperty("fps").GetSingle(), !a.Value.TryGetProperty("loop", out JsonElement loop) || loop.GetBoolean());
    }

    public int FrameAt(string name, float seconds)
    {
        Anim a = _anims[name];
        int frame = (int)(seconds * a.Fps);
        return a.Start + (a.Loop ? frame % a.Count : Math.Min(frame, a.Count - 1));
    }
}
