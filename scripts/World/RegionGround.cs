using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Chão da região: terra, trilha de areia, laje da Bodega e o escuro do lado de fora.</summary>
public sealed partial class RegionGround : Node2D, IStainable
{
    private const int Tile = 32, Margin = 14;
    private readonly StainsView _stains = new();
    private readonly Texture2D _tiles = GD.Load<Texture2D>("res://assets/map/tiles/tiles_caatinga_32x32.png");
    private RegionDef _region = null!;

    public void Bind(RegionDef region) { _region = region; QueueRedraw(); }
    public void Stain(Vector2 at, float radius, Color color) => _stains.Add(at, radius, color);

    public override void _Ready()
    {
        ZIndex = -10;
        AddChild(_stains);
    }

    private bool Sand(int x, int y)
    {
        float cx = x * Tile + 16, cy = y * Tile + 16;
        foreach (Box b in _region.Trail)
            if (cx > b.X && cx < b.X + b.W && cy > b.Y && cy < b.Y + b.H) return true;
        return false;
    }

    public override void _Draw()
    {
        if (_region is null) return;
        int right = (int)(_region.Width / Tile), bottom = (int)(_region.Height / Tile);
        for (int y = -Margin; y < bottom + Margin; y++)
            for (int x = -Margin; x < right + Margin; x++)
            {
                bool outside = x < 0 || y < 0 || x >= right || y >= bottom;
                (int column, int row) = Pick(x, y);
                DrawTextureRectRegion(_tiles, new Rect2(x * Tile, y * Tile, Tile, Tile), new Rect2(column * Tile, row * Tile, Tile, Tile),
                    outside ? new Color(0.62f, 0.56f, 0.55f) : Colors.White);
            }
        // Fim do mapa: um risco de tinta, sem parede no meio do nada.
        DrawRect(new Rect2(0, 0, _region.Width, _region.Height), new Color(0.18f, 0.145f, 0.157f, 0.7f), false, 3);
    }

    /// <summary>Coluna e linha em tiles_caatinga_32x32.png.</summary>
    private (int, int) Pick(int x, int y)
    {
        uint hash = (uint)(x * 73856093 ^ y * 19349663);
        hash = (hash ^ hash >> 13) * 1274126177;
        int roll = (int)(hash >> 8 & 0xff);
        if (Sand(x, y))
        {
            bool n = !Sand(x, y - 1), s = !Sand(x, y + 1), w = !Sand(x - 1, y), e = !Sand(x + 1, y);
            if (n && w) return (4, 1);
            if (n && e) return (5, 1);
            if (s && w) return (6, 1);
            if (s && e) return (7, 1);
            if (n) return (0, 1);
            if (s) return (1, 1);
            if (w) return (2, 1);
            if (e) return (3, 1);
            return (roll < 60 ? 5 : roll < 90 ? 6 : 4, 0);
        }
        float px = x * Tile + 16 - _region.Bodega.X, py = y * Tile + 16 - _region.Bodega.Y;
        if (px is > 16 and < 260 && py is > 130 and < 176) return (7, 0);
        return (roll < 14 ? 1 : roll < 40 ? 2 : roll < 52 ? 3 : 0, 0);
    }
}
