using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Moedas e achados no chão, e o fogo da garrafa.</summary>
public sealed partial class PickupsView : Node2D
{
    private readonly Texture2D _icons = GD.Load<Texture2D>("res://assets/items/items_e_vfx_hud.png");
    public CombatWorld World = null!;

    public override void _Ready() => ZIndex = -2;

    public override void _Draw()
    {
        float now = Time.GetTicksMsec() / 1000f, alpha = (float)Engine.GetPhysicsInterpolationFraction();
        foreach (FireZone f in World.Fires)
        {
            float left = 1 - f.Age / (float)f.Total, r = f.Radius * Mathf.Min(1, f.Age / 6f);
            Vector2 at = f.Position.ToGodot();
            DrawSetTransform(at, 0, new Vector2(1, 0.62f));
            DrawCircle(Vector2.Zero, r, new Color(0.09f, 0.055f, 0.07f, 0.45f * Mathf.Min(1, left * 4)));
            DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 40, new Color(0.76f, 0.15f, 0.18f, Mathf.Min(1, left * 4)), 2);
            DrawSetTransform(Vector2.Zero);
            for (int i = 0; i < 16; i++)
            {
                if (i / 16f > left * 1.6f) break;
                Vector2 p = at + Vector2.FromAngle(i * 2.4f) * r * Mathf.Sqrt((i + 0.5f) / 16) * new Vector2(0.92f, 0.57f);
                float h = 9 + 7 * Mathf.Sin(now * 9 + i * 1.7f);
                DrawColoredPolygon([p + new Vector2(-5, 0), p + new Vector2(5, 0), p + new Vector2(Mathf.Sin(now * 7 + i) * 2, -h - 5)], new Color(0.76f, 0.15f, 0.18f));
                DrawColoredPolygon([p + new Vector2(-3, 0), p + new Vector2(3, 0), p + new Vector2(0, -h - 1)], new Color(0.91f, 0.35f, 0.2f));
                DrawRect(new Rect2(p + new Vector2(-1, -4), new Vector2(2, 3)), new Color(0.99f, 0.88f, 0.6f));
            }
        }
        foreach (Pickup p in World.Pickups)
        {
            // Pisca antes de sumir.
            if (World.Rules!.Items.PickupLife - p.Age is < 180 and var end && end / 10 % 2 == 0) continue;
            Vector2 at = p.PreviousPosition.ToGodot().Lerp(p.Position.ToGodot(), alpha);
            DrawSetTransform(at, 0, new Vector2(1, 0.45f));
            DrawCircle(Vector2.Zero, 5, new Color(0.09f, 0.055f, 0.07f, 0.4f));
            DrawSetTransform(Vector2.Zero);
            at += new Vector2(0, -8 - 2 * Mathf.Sin(now * 4 + p.Id) - Mathf.Max(0, 14 - Mathf.Abs(p.Age - 12)));
            if (p.Kind == PickupKind.Erva) { DrawHerb(at); continue; }
            int cell = p.Kind switch { PickupKind.Moeda => 5, PickupKind.Garrafa => 1, PickupKind.Charuto => 3, _ => 4 };
            float size = p.Kind == PickupKind.Moeda ? 12 + Math.Min(4, p.Value) : 20;
            DrawTextureRectRegion(_icons, new Rect2(at - Vector2.One * size / 2, Vector2.One * size), new Rect2(cell * 32, 0, 32, 32));
        }
    }

    /// <summary>Erva de cura: não veio no pacote de ícones, então é desenhada.</summary>
    private void DrawHerb(Vector2 at)
    {
        foreach (float x in new[] { -4f, 0f, 4f })
        {
            DrawLine(at + new Vector2(0, 7), at + new Vector2(x, -5), new Color(0.09f, 0.055f, 0.07f), 4);
            DrawLine(at + new Vector2(0, 7), at + new Vector2(x, -5), new Color(0.37f, 0.43f, 0.27f), 2);
        }
        DrawRect(new Rect2(at + new Vector2(-1, -7), Vector2.One * 3), new Color(0.76f, 0.15f, 0.18f));
    }
}
