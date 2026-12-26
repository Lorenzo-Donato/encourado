using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Chão e manchas permanentes. Fica abaixo de todos os atores.</summary>
public sealed partial class GroundView : Node2D
{
    private const int MaxStains = 420, Tile = 32;
    private readonly Stains _stains = new();
    // Precisa ser campo: o desenho guarda só o RID, e uma variável local seria coletada, deixando o chão branco.
    private readonly Texture2D _texture = GD.Load<Texture2D>("res://assets/tiles/ground.png");

    public required EncounterDef Encounter { get; init; }

    public override void _Ready()
    {
        ZIndex = -10;
        AddChild(_stains);
    }

    public override void _Draw()
    {
        int variants = _texture.GetWidth() / Tile;
        var random = new Random(3);
        for (int y = -8; y < Encounter.Height / Tile + 8; y++)
            for (int x = -12; x < Encounter.Width / Tile + 12; x++)
            {
                int roll = random.Next(100);
                int variant = roll < 58 ? 2 : roll % variants;
                bool outside = x < 0 || y < 0 || x >= Encounter.Width / Tile || y >= Encounter.Height / Tile;
                DrawTextureRectRegion(_texture, new Rect2(x * Tile, y * Tile, Tile, Tile), new Rect2(variant * Tile, 0, Tile, Tile),
                    outside ? new Color(0.42f, 0.34f, 0.4f) : Colors.White);
            }
        DrawFence();
    }

    public void Stain(Vector2 at, float radius, Color color) => _stains.Add(at, radius, color);

    public void Clear() => _stains.Clear();

    private void DrawFence()
    {
        Color dark = new(0.2f, 0.11f, 0.11f), wood = new(0.42f, 0.27f, 0.2f);
        float w = Encounter.Width, h = Encounter.Height;
        for (float x = 0; x <= w; x += 32) { Post(new Vector2(x, 0)); Post(new Vector2(x, h)); }
        for (float y = 32; y < h; y += 32) { Post(new Vector2(0, y)); Post(new Vector2(w, y)); }
        foreach (float o in new[] { -13f, -6f })
        {
            DrawLine(new Vector2(0, o), new Vector2(w, o), wood, 2);
            DrawLine(new Vector2(0, h + o), new Vector2(w, h + o), wood, 2);
        }
        DrawLine(new Vector2(0, 0), new Vector2(0, h), wood, 2);
        DrawLine(new Vector2(w, 0), new Vector2(w, h), wood, 2);

        void Post(Vector2 p)
        {
            DrawRect(new Rect2(p.X - 3, p.Y - 18, 6, 21), dark);
            DrawRect(new Rect2(p.X - 2, p.Y - 17, 4, 19), wood);
        }
    }

    private sealed partial class Stains : Node2D
    {
        private readonly Queue<(Vector2 At, float Radius, Color Color)> _items = [];

        public void Add(Vector2 at, float radius, Color color)
        {
            if (_items.Count >= MaxStains) _items.Dequeue();
            _items.Enqueue((at.Round(), radius, color));
            QueueRedraw();
        }

        public void Clear() { _items.Clear(); QueueRedraw(); }

        public override void _Draw()
        {
            foreach ((Vector2 at, float radius, Color color) in _items)
            {
                float r = Mathf.Round(radius);
                DrawRect(new Rect2(at.X - r, at.Y - r / 2, r * 2, r), color);
                DrawRect(new Rect2(at.X - r / 2, at.Y - r * 0.8f, r, r * 1.6f), color);
            }
        }
    }
}
