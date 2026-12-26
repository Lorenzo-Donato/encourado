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

    private readonly Texture2D[] _decals =
        [.. new[] { "bones", "pebbles", "tuft", "coroa" }.Select(n => GD.Load<Texture2D>($"res://assets/tiles/decal_{n}.png"))];
    private static readonly Color Earth = new(0.8f, 0.74f, 0.7f), Shade = new(0.36f, 0.27f, 0.31f);

    private readonly Texture2D _varas = GD.Load<Texture2D>("res://assets/tiles/varas.png");
    private readonly Texture2D[] _beyond =
        [.. new[] { "cactus", "tree", "bush", "cactus", "macambira", "rocks" }.Select(n => GD.Load<Texture2D>($"res://assets/tiles/{n}.png"))];

    private readonly Dictionary<string, Texture2D> _casters = [];

    public required EncounterDef Encounter { get; set; }

    public override void _Ready()
    {
        ZIndex = -10;
        AddChild(_stains);
    }

    public override void _Draw()
    {
        // Mancha de terreno por ruído: cada vértice é um dos dois solos e o tile certo sai dos quatro cantos.
        var noise = new FastNoiseLite { Seed = 11, Frequency = 0.07f };
        bool Upper(int x, int y) => noise.GetNoise2D(x, y) > 0.16f;
        int right = (int)(Encounter.Width / Tile), bottom = (int)(Encounter.Height / Tile);
        for (int y = -8; y < bottom + 8; y++)
            for (int x = -12; x < right + 12; x++)
            {
                int mask = (Upper(x, y) ? 1 : 0) | (Upper(x + 1, y) ? 2 : 0) | (Upper(x, y + 1) ? 4 : 0) | (Upper(x + 1, y + 1) ? 8 : 0);
                bool outside = x < 0 || y < 0 || x >= right || y >= bottom;
                DrawTextureRectRegion(_texture, new Rect2(x * Tile, y * Tile, Tile, Tile), new Rect2(mask * Tile, 0, Tile, Tile), outside ? Shade : Earth);
            }
        Beyond();
        Scatter();
        foreach (ObstacleDef o in Encounter.Obstacles) CastShadow(o);
        DrawSetTransform(Vector2.Zero);
        DrawFence();
    }

    /// <summary>Sombra com a silhueta do próprio objeto, deitada para a direita: a luz vem de cima, à esquerda.</summary>
    private void CastShadow(ObstacleDef o)
    {
        if (!_casters.TryGetValue(o.Kind, out Texture2D? t)) _casters[o.Kind] = t = GD.Load<Texture2D>($"res://assets/tiles/{o.Kind}.png");
        var foot = new Vector2(o.X + o.W / 2, o.Y + o.H + 1);
        DrawSetTransformMatrix(new Transform2D(new Vector2(1, 0), new Vector2(-0.55f, 0.42f), foot));
        DrawTexture(t, new Vector2(-t.GetWidth() / 2f, -t.GetHeight() + 2), new Color(0.1f, 0.03f, 0.08f, 0.38f));
    }

    /// <summary>Detalhes sem colisão, sempre nos mesmos lugares e longe dos obstáculos.</summary>
    private void Scatter()
    {
        var random = new Random(5);
        for (int i = 0; i < 90; i++)
        {
            var at = new Vector2(random.NextSingle() * Encounter.Width, 24 + random.NextSingle() * (Encounter.Height - 30)).Round();
            Texture2D t = _decals[i % 23 == 0 ? 0 : i % 11 == 0 ? 3 : i % 3 == 0 ? 1 : 2];
            if (Encounter.Obstacles.Any(o => new Rect2(o.X, o.Y, o.W, o.H).Grow(18).HasPoint(at))) continue;
            DrawTexture(t, at - t.GetSize() / 2, new Color(Earth, 0.85f));
        }
    }

    public void Stain(Vector2 at, float radius, Color color) => _stains.Add(at, radius, color);

    public void Clear() => _stains.Clear();

    /// <summary>Caatinga fechada do lado de fora, na sombra: dá contexto sem competir com a luta.</summary>
    private void Beyond()
    {
        var random = new Random(9);
        var spots = new List<Vector2>();
        for (int i = 0; i < 260; i++)
        {
            var at = new Vector2(random.NextSingle() * (Encounter.Width + 700) - 350, random.NextSingle() * (Encounter.Height + 460) - 230).Round();
            if (!new Rect2(-30, -22, Encounter.Width + 60, Encounter.Height + 110).HasPoint(at)) spots.Add(at);
        }
        foreach (Vector2 at in spots.OrderBy(p => p.Y))
        {
            Texture2D t = _beyond[random.Next(_beyond.Length)];
            DrawTexture(t, at - new Vector2(t.GetWidth() / 2f, t.GetHeight()), new Color(0.42f, 0.32f, 0.36f));
        }
    }

    /// <summary>Cerca de varas em cima e embaixo; nas laterais, só os mourões vistos de lado.</summary>
    private void DrawFence()
    {
        Color dark = new(0.2f, 0.11f, 0.11f), wood = new(0.42f, 0.27f, 0.2f);
        float w = Encounter.Width, h = Encounter.Height, step = _varas.GetWidth() - 3;
        for (float y = 0; y < h; y += 16)
            foreach (float x in new[] { -4f, w + 4 })
            {
                DrawRect(new Rect2(x - 3, y - 18, 6, 21), dark);
                DrawRect(new Rect2(x - 2, y - 17, 4, 19), wood);
            }
        foreach (float y in new[] { 0, h + _varas.GetHeight() - 4 })
            for (float x = -4; x < w; x += step)
            {
                float width = Mathf.Min(_varas.GetWidth(), w + 6 - x);
                DrawTextureRectRegion(_varas, new Rect2(x, y - _varas.GetHeight(), width, _varas.GetHeight()), new Rect2(0, 0, width, _varas.GetHeight()), new Color(0.85f, 0.76f, 0.74f));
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
