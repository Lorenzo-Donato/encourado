using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Peças em pé: Bodega em duas camadas, cercas, porteira, pedras, juremas, ossadas e mandacarus. Tudo ordenado por Y.</summary>
public sealed class RegionView
{
    private const int Cell = 64;
    private readonly List<Sprite2D> _all = [];
    private readonly Node2D _parent;
    private readonly RegionDef _region;
    private readonly Texture2D _props = GD.Load<Texture2D>("res://assets/map/props/props_hub_e_caatinga.png");
    private readonly Sprite2D _gate;
    /// <summary>Lampiões, em coordenadas do mundo, com o raio da luz.</summary>
    public List<Vector3> Lamps { get; } = [];

    public RegionView(Node2D parent, RegionDef region)
    {
        (_parent, _region) = (parent, region);
        foreach (PropPlace p in region.Places)
        {
            PropDef d = region.Props[p.Kind];
            Sprite2D s = d.Tile is { } tile ? Whole($"res://assets/tiles/{tile}.png", p) : Prop(d.Cell, d.Foot, p.X, p.Y);
            if (p.Kind == "ponto_riscado") s.ZIndex = -4;
            if (p.Kind == "cruzeiro_encruzilhada") Lamps.Add(new Vector3(p.X, p.Y - 14, 92));
        }
        Vector2 at = region.Bodega.Vector.ToGodot();
        // O cliente nunca entra: a base fica atrás de quem está no balcão, e o alpendre cobre os dois.
        Layer("base", at, 130);
        Layer("telhado", at, 150);
        foreach (Vector2 lamp in new Vector2[] { new(108, 56), new(163, 88), new(220, 56) }) Lamps.Add(new Vector3(at.X + lamp.X, at.Y + lamp.Y + 30, 118));
        _gate = Prop(4, 55, region.Porteira.X, region.Porteira.Y + 4);
    }

    public void Clear()
    {
        foreach (Sprite2D s in _all) s.QueueFree();
        _all.Clear();
    }

    public void SetGate(bool open) => ((AtlasTexture)_gate.Texture).Region = Region(open ? 5 : 4);

    /// <summary>Some um pouco com o que estiver na frente do Lu.</summary>
    public void Fade(Vector2 player, float delta)
    {
        foreach (Sprite2D s in _all)
        {
            Vector2 d = s.Position - player;
            float height = s.Texture.GetHeight(), half = s.Texture.GetWidth() / 2f;
            bool hides = s.ZIndex == 0 && height > 40 && d.Y > 1 && d.Y < height * 0.8f && Mathf.Abs(d.X) < half * 0.8f;
            s.Modulate = new Color(1, 1, 1, Mathf.MoveToward(s.Modulate.A, hides ? 0.5f : 1, delta * 5));
        }
    }

    private static Rect2 Region(int cell) => new(cell % 6 * Cell, cell / 6 * Cell, Cell, Cell);

    private Sprite2D Prop(int cell, int foot, float x, float y) =>
        Add(new AtlasTexture { Atlas = _props, Region = Region(cell) }, new Vector2(x, y), Cell / 2f - foot);

    private Sprite2D Whole(string path, PropPlace p)
    {
        var texture = GD.Load<Texture2D>(path);
        return Add(texture, new Vector2(p.X, p.Y), -texture.GetHeight() / 2f + 3);
    }

    private void Layer(string name, Vector2 at, int sortY)
    {
        var texture = GD.Load<Texture2D>($"res://assets/map/bodega/bodega_encruzilhada_{name}.png");
        Add(texture, at + new Vector2(texture.GetWidth() / 2f, sortY), texture.GetHeight() / 2f - sortY);
    }

    private Sprite2D Add(Texture2D texture, Vector2 at, float offsetY)
    {
        var s = new Sprite2D { Texture = texture, Position = at, Offset = new Vector2(0, offsetY) };
        _parent.AddChild(s);
        _all.Add(s);
        return s;
    }
}
