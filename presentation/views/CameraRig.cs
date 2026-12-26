using Godot;

namespace Encourado.Game;

public sealed partial class CameraRig : Camera2D
{
    private readonly FastNoiseLite _noise = new() { Frequency = 0.9f };
    private float _trauma, _time;
    private Vector2 _focus, _look;

    public required GameSettings Settings { get; init; }

    public void Kick(float amount) => _trauma = Mathf.Min(1, _trauma + amount);

    public void Snap(Vector2 at) { _focus = at; _look = Vector2.Zero; Position = at; }

    public void Follow(Vector2 target, Vector2 lookAt, Rect2 arena, float delta)
    {
        _time += delta * 24;
        _trauma = Mathf.MoveToward(_trauma, 0, delta * 1.9f);
        _look = _look.Lerp(lookAt.LimitLength(1) * 26, 1 - Mathf.Exp(-3.5f * delta));
        _focus = _focus.Lerp(target + _look, 1 - Mathf.Exp(-11 * delta));
        Vector2 half = GetViewportRect().Size / 2 - new Vector2(44, 44);
        Position = new Vector2(
            Mathf.Clamp(_focus.X, arena.Position.X + half.X, arena.End.X - half.X),
            Mathf.Clamp(_focus.Y, arena.Position.Y + half.Y, arena.End.Y - half.Y));
        float power = _trauma * _trauma * 11 * Settings.Shake;
        Offset = new Vector2(_noise.GetNoise2D(_time, 0), _noise.GetNoise2D(0, _time)) * power;
    }
}
