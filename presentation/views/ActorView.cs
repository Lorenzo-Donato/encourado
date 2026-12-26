using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Desenha um ator da simulação. Lê o estado; nunca escreve nele.</summary>
public sealed partial class ActorView : Node2D
{
    private const int FrameSize = 48;
    private readonly Sprite2D _sprite = new();
    private readonly string _sheet;
    private ShaderMaterial _material = null!;
    private float _flash, _squash, _walk;
    private Color _flashColor = new(1, 0.95f, 0.85f);

    public Actor Actor { get; }

    public ActorView(Actor actor, string sheet)
    {
        Actor = actor;
        _sheet = sheet;
    }

    public override void _Ready()
    {
        var texture = GD.Load<Texture2D>($"res://assets/sprites/{_sheet}.png");
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://presentation/shaders/actor.gdshader") };
        _sprite.Texture = texture;
        _sprite.Hframes = texture.GetWidth() / FrameSize;
        _sprite.Vframes = texture.GetHeight() / FrameSize;
        _sprite.Offset = new Vector2(0, -19);
        _sprite.Material = _material;
        AddChild(_sprite);
    }

    public void Flash(float amount, Color color)
    {
        _flash = amount;
        _flashColor = color;
        _squash = 0.22f;
    }

    public void Sync(float alpha, float delta)
    {
        Position = Actor.PreviousPosition.ToGodot().Lerp(Actor.Position.ToGodot(), alpha);
        _flash = Mathf.MoveToward(_flash, 0, delta * 9);
        _squash = Mathf.MoveToward(_squash, 0, delta * 1.8f);

        Vector2 f = Actor.Facing.ToGodot();
        bool side = Mathf.Abs(f.X) > Mathf.Abs(f.Y) * 0.8f;
        int row = side ? 1 : f.Y > 0 ? 0 : 2;
        _sprite.FlipH = side && f.X < 0;
        _sprite.Frame = row * _sprite.Hframes + PickColumn(delta);

        float stretch = Actor.State is ActorState.Dashing or ActorState.Dodging ? 0.16f : 0;
        float anticipation = Actor.Phase == AttackPhase.Startup ? 0.07f : 0;
        _sprite.Scale = new Vector2(1 + _squash + stretch + anticipation, 1 - _squash - stretch - anticipation);

        // Tremor local durante o hitstop: o peso do golpe aparece no alvo, não só na câmera.
        _sprite.Position = Actor.Hitstop > 0 && Actor.State is ActorState.Staggered or ActorState.Dead && Actor.Hitstop > 0
            ? new Vector2(Actor.Hitstop % 2 == 0 ? 1.5f : -1.5f, 0) : Vector2.Zero;

        float hidden = 0, opacity = 1;
        _sprite.Rotation = 0;
        if (Actor.State == ActorState.Spawning)
        {
            hidden = 1 - Actor.StateFrame / (float)EnemyBrain.SpawnFrames;
            _sprite.Position = new Vector2(0, hidden * 40);
        }
        else if (Actor.State == ActorState.Dead)
        {
            float t = Mathf.Min(1, Actor.StateFrame / 9f);
            _sprite.Rotation = t * Mathf.Pi / 2 * (Actor.Knock.X < 0 || f.X > 0 ? -1 : 1);
            _sprite.Position += new Vector2(0, -4 * t - 14 * Mathf.Sin(t * Mathf.Pi));
            if (Actor is Enemy) opacity = 1 - Mathf.Clamp((Actor.StateFrame - 28) / 17f, 0, 1);
        }
        else if (Actor is Player && Actor.Invulnerable > 0 && Actor.State != ActorState.Dodging)
            opacity = Actor.Invulnerable / 4 % 2 == 0 ? 0.65f : 1;
        else if (Actor.State == ActorState.Dodging)
            opacity = 0.7f;

        _material.SetShaderParameter("flash", _flash);
        _material.SetShaderParameter("flash_color", _flashColor);
        _material.SetShaderParameter("hidden", hidden);
        _sprite.Modulate = new Color(1, 1, 1, opacity);
        QueueRedraw();
    }

    public override void _Draw()
    {
        float r = Actor.Radius;
        if (Actor.State == ActorState.Dead) return;
        DrawSetTransform(new Vector2(0, 3), 0, new Vector2(1, 0.45f));
        DrawCircle(Vector2.Zero, r + 2, new Color(0.08f, 0.03f, 0.05f, 0.42f));
        // Anel do jogador: acha-se o Encourado no meio da horda sem depender da cor do couro.
        if (Actor is Player) DrawArc(Vector2.Zero, r + 5, 0, Mathf.Tau, 28, new Color(0.62f, 0.05f, 0.1f, 0.9f), 2);
        DrawSetTransform(Vector2.Zero);
        if (Actor is Player) DrawAimMark(Actor.Facing.ToGodot());
        if (Actor is Enemy && Actor.Health < Actor.MaxHealth && Actor.MaxHealth > 60)
        {
            float w = 30, top = -48;
            DrawRect(new Rect2(-w / 2 - 1, top - 1, w + 2, 5), new Color(0.07f, 0.03f, 0.05f));
            DrawRect(new Rect2(-w / 2, top, w * Actor.Health / Actor.MaxHealth, 3), new Color(0.76f, 0.13f, 0.16f));
        }
    }

    private void DrawAimMark(Vector2 dir)
    {
        Vector2 tip = new Vector2(0, 3) + new Vector2(dir.X, dir.Y * 0.6f) * (Actor.Radius + 13), side = dir.Orthogonal() * 3.5f;
        DrawColoredPolygon([tip, tip - dir * 6 + side, tip - dir * 6 - side], new Color(0.62f, 0.05f, 0.1f, 0.9f));
    }

    private int PickColumn(float delta)
    {
        switch (Actor.State)
        {
            case ActorState.Attacking: return Actor.Phase == AttackPhase.Startup ? 3 : 4;
            case ActorState.Staggered or ActorState.Dead: return 5;
            case ActorState.Dashing: return 4;
            case ActorState.Dodging: return 3;
        }
        float speed = Actor.Velocity.Length();
        if (speed < 14) { _walk = 0; return 0; }
        _walk += speed * delta / 15;
        return ((int)_walk % 4) switch { 0 => 1, 2 => 2, _ => 0 };
    }
}

public static class VectorExtensions
{
    public static Vector2 ToGodot(this System.Numerics.Vector2 v) => new(v.X, v.Y);
}
