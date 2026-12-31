using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Avisos de ataque no chão. Mostram a área real, então não dependem das opções de efeitos.</summary>
public sealed partial class TelegraphView : Node2D
{
    public CombatWorld World = null!;

    public override void _Ready() => ZIndex = -5;

    public override void _Draw()
    {
        foreach (Enemy e in World.Enemies)
        {
            if (e.Phase != AttackPhase.Startup) continue;
            AttackDef a = e.Attack!;
            float t = e.StateFrame / (float)a.Startup;
            if (a.ProjectileSpeed > 0) { foreach (System.Numerics.Vector2 way in World.ShotWays(e, a)) AimLine(e, way, a, t); continue; }
            // O avanço do golpe faz parte da área perigosa.
            float reach = a.Range + a.Lunge * a.Active * CombatWorld.Dt;
            Vector2 at = e.Position.ToGodot();
            float angle = e.Facing.ToGodot().Angle();
            bool imminent = a.Startup - e.StateFrame <= 7;
            Sector(at, angle, a.Arc, reach, new Color(0.75f, 0.1f, 0.1f, 0.2f));
            Sector(at, angle, a.Arc, reach * t, imminent ? new Color(1, 0.85f, 0.6f, 0.6f) : new Color(0.9f, 0.2f, 0.12f, 0.4f));
        }
    }

    /// <summary>Linha de tiro: para na pedra, mostrando que ali é cobertura.</summary>
    private void AimLine(Enemy e, System.Numerics.Vector2 way, AttackDef a, float t)
    {
        System.Numerics.Vector2 end = e.Position;
        for (float d = 0; d < a.Range; d += 8)
        {
            System.Numerics.Vector2 next = e.Position + way * d;
            if (World.Content.Encounter.Obstacles.Any(o => o.BlocksShots && Geometry.SegmentHitsBox(end, next, o.Box))) break;
            end = next;
        }
        bool imminent = a.Startup - e.StateFrame <= 8;
        DrawDashedLine(e.Position.ToGodot(), end.ToGodot(), imminent ? new Color(1, 0.85f, 0.5f, 0.9f) : new Color(0.9f, 0.2f, 0.12f, 0.2f + 0.45f * t), imminent ? 3 : 2, 7);
    }

    private void Sector(Vector2 at, float angle, float arcDegrees, float radius, Color color)
    {
        if (radius < 2) return;
        // Volta completa: o leque fecharia sobre si mesmo.
        if (arcDegrees >= 359) { DrawCircle(at, radius, color); return; }
        const int steps = 12;
        float arc = Mathf.DegToRad(arcDegrees);
        var points = new Vector2[steps + 2];
        points[0] = at;
        for (int i = 0; i <= steps; i++) points[i + 1] = at + Vector2.FromAngle(angle - arc / 2 + arc * i / steps) * radius;
        DrawColoredPolygon(points, color);
    }
}
