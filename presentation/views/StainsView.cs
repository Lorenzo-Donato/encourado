using Godot;

namespace Encourado.Game;

/// <summary>Chão que guarda manchas.</summary>
public interface IStainable
{
    void Stain(Vector2 at, float radius, Color color);
}

/// <summary>Sangue e fuligem que ficam no chão, com teto de quantidade.</summary>
public sealed partial class StainsView : Node2D
{
    private const int MaxStains = 420;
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
