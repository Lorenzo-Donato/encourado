using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Relógio na tela: troca a paleta cordel-16 (dia, entardecer, noite) por LUT e acende os lampiões.
/// As LUT são calculadas dos .gpl em assets/palettes. A interface fica em camadas acima, sempre na paleta do dia.
/// </summary>
public sealed partial class DayNightCycle : CanvasLayer
{
    public const int LayerIndex = 1;
    private const int Side = 32, MaxLights = 16;
    private const float FadeSeconds = 2.5f;
    /// <summary>Contorno oficial dos sprites, fora das 16 cores: acompanha o Nanquim.</summary>
    private static readonly Color Outline = Color.Color8(0x18, 0x0E, 0x12);

    private readonly Dictionary<string, Texture2D> _luts = [];
    private readonly ColorRect _rect = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private ShaderMaterial _material = null!;
    private string _from = "dia", _to = "dia";
    private float _blend = 1;

    public bool Dark => _to != "dia";

    public override void _Ready()
    {
        Layer = LayerIndex;
        Color[] day = ReadPalette("dia");
        foreach (string name in new[] { "dia", "entardecer", "noite" }) _luts[name] = Bake(day, ReadPalette(name));
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://presentation/shaders/cordel_lut.gdshader") };
        _rect.Material = _material;
        _rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rect);
        Apply();
    }

    public void Show(string palette, bool instant)
    {
        if (palette == _to && !instant) return;
        (_from, _to, _blend) = (instant ? palette : _to, palette, instant ? 1 : 0);
        Apply();
    }

    private void Apply()
    {
        _material.SetShaderParameter("lut_from", _luts[_from]);
        _material.SetShaderParameter("lut_to", _luts[_to]);
        _material.SetShaderParameter("from_day", _from == "dia" ? 1f : 0f);
        _material.SetShaderParameter("to_day", _to == "dia" ? 1f : 0f);
    }

    /// <summary>De dia não há o que trocar, então a camada some e não custa nada ao celular.</summary>
    public void Advance(float delta, Vector2 origin, Vector2 viewSize, IReadOnlyList<Vector3> lights)
    {
        _blend = Mathf.MoveToward(_blend, 1, delta / FadeSeconds);
        _rect.Visible = _to != "dia" || _blend < 1 && _from != "dia";
        if (!_rect.Visible) return;
        var packed = new Vector3[MaxLights];
        int count = Math.Min(MaxLights, lights.Count);
        for (int i = 0; i < count; i++) packed[i] = lights[i];
        _material.SetShaderParameter("blend", _blend);
        _material.SetShaderParameter("origin", origin);
        _material.SetShaderParameter("view_size", viewSize);
        _material.SetShaderParameter("lights", packed);
        _material.SetShaderParameter("light_count", count);
    }

    public static Color[] ReadPalette(string name)
    {
        string text = Godot.FileAccess.GetFileAsString($"res://assets/palettes/cordel-16-{name}.gpl");
        var colors = new List<Color>();
        foreach (string line in text.Split('\n'))
        {
            string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3 && byte.TryParse(parts[0], out byte r) && byte.TryParse(parts[1], out byte g) && byte.TryParse(parts[2], out byte b))
                colors.Add(Color.Color8(r, g, b));
        }
        if (colors.Count != 16) throw new InvalidDataException($"cordel-16-{name}.gpl precisa de 16 cores e tem {colors.Count}.");
        return [.. colors];
    }

    /// <summary>
    /// Cubo 32 x 32 x 32 deitado em 1024 x 32. Cor da paleta vira a irmã exata da outra hora;
    /// cor de fora (folhas de combate antigas) segue a irmã da mais parecida e guarda parte da diferença, para não perder volume.
    /// </summary>
    private static ImageTexture Bake(Color[] day, Color[] target)
    {
        var data = new byte[Side * Side * Side * 3];
        for (int b = 0; b < Side; b++)
            for (int g = 0; g < Side; g++)
                for (int r = 0; r < Side; r++)
                {
                    var c = new Vector3(r * 8 + 4, g * 8 + 4, b * 8 + 4) / 255;
                    int best = 0;
                    float distance = float.MaxValue;
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 d = c - V(day[i]);
                        float far = d.X * d.X * 0.35f + d.Y * d.Y * 0.5f + d.Z * d.Z * 0.15f;
                        if (far < distance) (best, distance) = (i, far);
                    }
                    Vector3 result = V(target[best]) + (c - V(day[best])) * 0.55f;
                    Put(data, r, g, b, result);
                }
        Exact(Outline, target[7]);
        for (int i = 0; i < 16; i++) Exact(day[i], target[i]);
        return ImageTexture.CreateFromImage(Image.CreateFromData(Side * Side, Side, false, Image.Format.Rgb8, data));

        void Exact(Color from, Color to) => Put(data, from.R8 / 8, from.G8 / 8, from.B8 / 8, V(to));
        static Vector3 V(Color c) => new(c.R, c.G, c.B);
        static void Put(byte[] data, int r, int g, int b, Vector3 c)
        {
            int at = (g * Side * Side + b * Side + r) * 3;
            for (int k = 0; k < 3; k++) data[at + k] = (byte)Mathf.Clamp(Mathf.RoundToInt(c[k] * 255), 0, 255);
        }
    }
}
