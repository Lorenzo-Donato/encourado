using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Hurtboxes, hitboxes e estado de cada ator (F1).</summary>
public sealed partial class DebugView : Node2D
{
    public CombatWorld World = null!;

    public override void _Ready() { ZIndex = 50; Visible = false; }

    public override void _Draw()
    {
        foreach (ObstacleDef o in World.Content.Encounter.Obstacles)
            DrawRect(new Rect2(o.X, o.Y, o.W, o.H), new Color(0.4f, 0.7f, 1, 0.6f), false, 1);
        Box(World.Player);
        foreach (Enemy e in World.Enemies) Box(e);
    }

    private void Box(Actor a)
    {
        Vector2 at = a.Position.ToGodot();
        Color hurt = a.Invulnerable > 0 ? Colors.Cyan : a.State == ActorState.Staggered ? Colors.Yellow : Colors.LimeGreen;
        DrawArc(at, a.Radius, 0, Mathf.Tau, 20, hurt, 1);
        DrawLine(at, at + a.Facing.ToGodot() * a.Radius, hurt, 1);
        if (a.Attack is { } atk)
        {
            Color c = a.Phase == AttackPhase.Active ? Colors.Red : new Color(1, 0.6f, 0.2f, 0.45f);
            float half = Mathf.DegToRad(atk.Arc) / 2, angle = a.Facing.ToGodot().Angle();
            DrawArc(at, atk.Range, angle - half, angle + half, 24, c, a.Phase == AttackPhase.Active ? 2 : 1);
        }
        string text = $"{a.State} {a.StateFrame}{(a.Hitstop > 0 ? $" H{a.Hitstop}" : "")} {a.Health}";
        DrawString(ThemeDB.FallbackFont, at + new Vector2(-24, a.Radius + 12), text, HorizontalAlignment.Left, -1, 7, Colors.White);
    }
}
