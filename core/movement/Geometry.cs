using System.Numerics;

namespace Encourado.Core;

public readonly record struct Box(float X, float Y, float W, float H)
{
    public Vector2 Center => new(X + W / 2, Y + H / 2);
}

public static class Geometry
{
    public static Vector2 SafeNormalize(Vector2 v, Vector2 fallback)
    {
        float len = v.Length();
        return len > 0.0001f ? v / len : fallback;
    }

    public static Vector2 MoveToward(Vector2 from, Vector2 to, float step)
    {
        Vector2 d = to - from;
        float len = d.Length();
        return len <= step ? to : from + d / len * step;
    }

    public static float AngleBetween(Vector2 a, Vector2 b)
    {
        float cross = a.X * b.Y - a.Y * b.X;
        return MathF.Abs(MathF.Atan2(cross, Vector2.Dot(a, b)));
    }

    /// <summary>Setor circular contra círculo. Considera a largura angular do alvo, não só o centro.</summary>
    public static bool ArcHitsCircle(Vector2 origin, Vector2 facing, float range, float arcDegrees, Vector2 center, float radius)
    {
        Vector2 to = center - origin;
        float dist = to.Length();
        if (dist > range + radius) return false;
        if (dist <= radius || arcDegrees >= 360) return true;
        float slack = MathF.Asin(MathF.Min(1, radius / dist));
        return AngleBetween(facing, to) <= arcDegrees * MathF.PI / 360f + slack;
    }

    /// <summary>Empurra o círculo para fora da caixa. Retorna a normal, ou zero se não houve contato.</summary>
    public static Vector2 ResolveCircleBox(ref Vector2 center, float radius, in Box box)
    {
        var closest = new Vector2(Math.Clamp(center.X, box.X, box.X + box.W), Math.Clamp(center.Y, box.Y, box.Y + box.H));
        Vector2 d = center - closest;
        float len = d.Length();
        if (len >= radius) return Vector2.Zero;
        if (len > 0.0001f)
        {
            Vector2 n = d / len;
            center = closest + n * radius;
            return n;
        }
        // Centro dentro da caixa: sai pela face mais próxima.
        float left = center.X - box.X, right = box.X + box.W - center.X;
        float top = center.Y - box.Y, bottom = box.Y + box.H - center.Y;
        float min = MathF.Min(MathF.Min(left, right), MathF.Min(top, bottom));
        if (min == left) { center.X = box.X - radius; return -Vector2.UnitX; }
        if (min == right) { center.X = box.X + box.W + radius; return Vector2.UnitX; }
        if (min == top) { center.Y = box.Y - radius; return -Vector2.UnitY; }
        center.Y = box.Y + box.H + radius;
        return Vector2.UnitY;
    }

    /// <summary>O segmento cruza a caixa expandida por margin?</summary>
    public static bool SegmentHitsBox(Vector2 a, Vector2 b, in Box box, float margin = 0)
    {
        float t0 = 0, t1 = 1;
        Vector2 d = b - a;
        return Clip(-d.X, a.X - (box.X - margin)) && Clip(d.X, box.X + box.W + margin - a.X)
            && Clip(-d.Y, a.Y - (box.Y - margin)) && Clip(d.Y, box.Y + box.H + margin - a.Y);

        bool Clip(float p, float q)
        {
            if (MathF.Abs(p) < 1e-6f) return q >= 0;
            float r = q / p;
            if (p < 0) { if (r > t1) return false; if (r > t0) t0 = r; }
            else { if (r < t0) return false; if (r < t1) t1 = r; }
            return true;
        }
    }

    /// <summary>Mantém o círculo dentro da arena. Retorna a normal da parede tocada.</summary>
    public static Vector2 ClampInside(ref Vector2 center, float radius, in Box arena)
    {
        Vector2 before = center;
        center.X = Math.Clamp(center.X, arena.X + radius, arena.X + arena.W - radius);
        center.Y = Math.Clamp(center.Y, arena.Y + radius, arena.Y + arena.H - radius);
        return before == center ? Vector2.Zero : SafeNormalize(center - before, Vector2.Zero);
    }
}
