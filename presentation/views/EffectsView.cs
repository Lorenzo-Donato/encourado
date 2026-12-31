using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Efeitos passageiros sobre os atores: rastro de corte, gotas, poeira e números de dano.</summary>
public sealed partial class EffectsView : Node2D
{
    private const int MaxParticles = 500;
    private struct Particle { public Vector2 At, Velocity; public float Height, Rise, Life, Size; public Color Color; public bool Stains; }
    private struct Slash { public Vector2 At; public float Angle, Arc, Range, Age, Duration; public Color Color; public int Side; }
    private struct Number { public Vector2 At; public float Age; public string Text; public Color Color; public int Size; }
    private struct Ring { public Vector2 At; public float Age, Radius; public Color Color; }

    private readonly List<Particle> _particles = [];
    private readonly List<Slash> _slashes = [];
    private readonly List<Number> _numbers = [];
    private readonly List<Ring> _rings = [];
    private int _slashSide = 1;
    private Texture2D? _items;
    private Vector2 _whipFrom, _whipTo;
    private float _whipAge = 1;

    public required GameSettings Settings { get; init; }
    public CombatWorld World = null!;
    public required IStainable Ground { get; init; }

    public override void _Ready() => ZIndex = 10;

    public void AddSlash(Vector2 at, Vector2 facing, AttackDef attack, bool player)
    {
        _slashSide = -_slashSide;
        float heavy = attack.Commit ? 1 : 0;
        _slashes.Add(new Slash
        {
            At = at + new Vector2(0, -8), Angle = facing.Angle(), Arc = Mathf.DegToRad(attack.Arc), Range = attack.Range + 4,
            Duration = 0.13f + heavy * 0.06f + attack.Active * 0.012f, Side = _slashSide,
            Color = player ? attack.Commit ? new Color(1, 0.55f, 0.38f) : new Color(1, 0.97f, 0.88f) : new Color(0.95f, 0.35f, 0.2f),
        });
    }

    public void AddBlood(Vector2 at, Vector2 dir, int amount, float power, bool sap = false)
    {
        if (Settings.Blood <= 0) return;
        Emit(at, dir, (int)(amount * Settings.Blood), power, 0.75f, sap ? new Color(0.42f, 0.56f, 0.26f) : new Color(0.62f, 0.07f, 0.12f), true);
    }

    /// <summary>Sangue que volta para o Encourado: o oposto visual de se ferir.</summary>
    public void AddReclaim(Vector2 at, int amount) =>
        _numbers.Add(new Number { At = at + new Vector2(0, -44), Text = "+" + amount, Size = 11, Color = new Color(1, 0.55f, 0.5f) });

    public void AddSpark(Vector2 at, Vector2 dir) => Emit(at, dir, 8, 150, 0.9f, new Color(1, 0.88f, 0.55f), false);

    public void AddDust(Vector2 at, Vector2 dir, int amount) => Emit(at, dir, amount, 60, 1.1f, new Color(0.78f, 0.62f, 0.44f, 0.8f), false);

    public void AddNumber(Vector2 at, int value, bool strong, bool onPlayer = false) => _numbers.Add(new Number
    {
        At = at + new Vector2((float)GD.RandRange(-6.0, 6.0), -34), Text = value.ToString(), Size = strong ? 14 : 10,
        Color = onPlayer ? new Color(1, 0.38f, 0.3f) : strong ? new Color(1, 0.84f, 0.42f) : new Color(0.96f, 0.92f, 0.84f),
    });

    public void AddRing(Vector2 at, float radius, Color color) => _rings.Add(new Ring { At = at, Radius = radius, Color = color });

    /// <summary>Correia esticada por um instante entre o Lu e o que ela pegou.</summary>
    public void AddWhip(Vector2 from, Vector2 to) => (_whipFrom, _whipTo, _whipAge) = (from, to, 0);

    public void Clear() { _particles.Clear(); _slashes.Clear(); _numbers.Clear(); _rings.Clear(); }

    private void Emit(Vector2 at, Vector2 dir, int amount, float power, float spread, Color color, bool stains)
    {
        amount = (int)(amount * Settings.Particles);
        for (int i = 0; i < amount && _particles.Count < MaxParticles; i++)
            _particles.Add(new Particle
            {
                At = at, Velocity = dir.Rotated((float)GD.RandRange(-spread, spread)) * power * (float)GD.RandRange(0.25, 1.0),
                Height = 12, Rise = (float)GD.RandRange(20.0, 110.0), Life = 0.9f, Size = GD.RandRange(1, stains ? 3 : 2),
                Color = color.Darkened((float)GD.RandRange(0.0, 0.3)), Stains = stains,
            });
    }

    public void Advance(float delta)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.At += p.Velocity * delta;
            p.Velocity *= Mathf.Exp(-2.5f * delta);
            p.Rise -= 420 * delta;
            p.Height += p.Rise * delta;
            p.Life -= delta;
            if (p.Height <= 0 || p.Life <= 0)
            {
                if (p.Stains && p.Size >= 2) Ground.Stain(p.At, p.Size, new Color(p.Color, 0.6f));
                _particles[i] = _particles[^1];
                _particles.RemoveAt(_particles.Count - 1);
                continue;
            }
            _particles[i] = p;
        }
        for (int i = _slashes.Count - 1; i >= 0; i--)
        {
            Slash s = _slashes[i]; s.Age += delta; _slashes[i] = s;
            if (s.Age >= s.Duration) _slashes.RemoveAt(i);
        }
        for (int i = _numbers.Count - 1; i >= 0; i--)
        {
            Number n = _numbers[i]; n.Age += delta; _numbers[i] = n;
            if (n.Age > 0.6f) _numbers.RemoveAt(i);
        }
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            Ring r = _rings[i]; r.Age += delta; _rings[i] = r;
            if (r.Age > 0.25f) _rings.RemoveAt(i);
        }
        _whipAge += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_whipAge < 0.16f)
        {
            Vector2 a = _whipFrom + new Vector2(0, -14), b = _whipTo + new Vector2(0, -10), sag = (b - a).Orthogonal() * 0.12f * Mathf.Sin(_whipAge * 60);
            var line = new Vector2[13];
            for (int i = 0; i <= 12; i++) line[i] = a.Lerp(b, i / 12f) + sag * Mathf.Sin(i / 12f * Mathf.Pi);
            DrawPolyline(line, new Color(0.09f, 0.055f, 0.07f), 4);
            DrawPolyline(line, new Color(0.52f, 0.29f, 0.18f), 2);
        }
        foreach (Projectile p in World.Projectiles)
        {
            float a = (float)Engine.GetPhysicsInterpolationFraction(), size = p.Attack.ProjectileRadius;
            Vector2 at = p.PreviousPosition.ToGodot().Lerp(p.Position.ToGodot(), a);
            DrawCircle(at + new Vector2(0, 2), size * 0.8f, new Color(0.08f, 0.03f, 0.05f, 0.4f));
            if (p.Kind != ShotKind.Thorn) { DrawThrown(p, at); continue; }
            at += new Vector2(0, -9);
            // Feixe de espinhos: o halo quente mantém o perigo legível sobre a terra clara.
            Vector2 way = p.Velocity.ToGodot().Normalized(), side = way.Orthogonal();
            DrawCircle(at, size + 3, new Color(1, 0.45f, 0.15f, 0.35f));
            foreach (float o in new[] { -3f, 3f, 0f })
            {
                Vector2 tip = at + way * (o == 0 ? 11 : 6) + side * o, tail = at - way * 9 + side * o * 0.6f;
                DrawLine(tail, tip, new Color(0.13f, 0.05f, 0.05f), 4);
                DrawLine(tail, tip - way, new Color(0.98f, 0.93f, 0.74f), 2);
            }
        }
        foreach (Particle p in _particles)
            DrawRect(new Rect2((p.At - new Vector2(0, p.Height)).Round(), Vector2.One * p.Size), p.Color);
        foreach (Ring r in _rings)
        {
            float t = r.Age / 0.25f;
            DrawArc(r.At, r.Radius * (0.35f + 0.65f * Mathf.Sqrt(t)), 0, Mathf.Tau, 28, new Color(r.Color, 1 - t), 3 * (1 - t) + 1);
        }
        foreach (Slash s in _slashes) DrawSlash(s);
        Font font = ThemeDB.FallbackFont;
        foreach (Number n in _numbers)
        {
            Vector2 at = n.At - new Vector2(12, 26 * Mathf.Sqrt(n.Age));
            float fade = Mathf.Clamp((0.6f - n.Age) * 5, 0, 1);
            DrawStringOutline(font, at, n.Text, HorizontalAlignment.Center, 24, n.Size, 4, new Color(0.08f, 0.03f, 0.05f, fade));
            DrawString(font, at, n.Text, HorizontalAlignment.Center, 24, n.Size, new Color(n.Color, fade));
        }
    }

    /// <summary>Peixeira girando e garrafa em arco, com o pavio aceso.</summary>
    private void DrawThrown(Projectile p, Vector2 at)
    {
        float spin = Time.GetTicksMsec() / 45f;
        if (p.Kind == ShotKind.Blade)
        {
            Vector2 way = Vector2.FromAngle(spin) * 9;
            at += new Vector2(0, -12);
            DrawLine(at - way, at + way, new Color(0.09f, 0.055f, 0.07f), 5);
            DrawLine(at, at + way, new Color(0.96f, 0.92f, 0.82f), 2.5f);
            DrawLine(at - way, at, new Color(0.52f, 0.29f, 0.18f), 2.5f);
            return;
        }
        int flight = World.Rules!.Items.FireBottle.FlightTicks;
        float t = 1 - p.Life / (float)flight;
        at += new Vector2(0, -14 - 34 * Mathf.Sin(t * Mathf.Pi));
        DrawSetTransform(at, spin * 0.35f);
        _items ??= GD.Load<Texture2D>("res://assets/items/items_e_vfx_hud.png");
        DrawTextureRectRegion(_items, new Rect2(-10, -10, 20, 20), new Rect2(32, 0, 32, 32));
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Meia-lua que varre o arco real do golpe e afina até sumir.</summary>
    private void DrawSlash(in Slash s)
    {
        const int steps = 16;
        float t = s.Age / s.Duration;
        float head = Mathf.Min(1, t * 2.4f), tail = Mathf.Max(0, (t - 0.35f) / 0.65f);
        float start = s.Angle - s.Side * s.Arc / 2;
        var outer = new Vector2[steps + 1];
        var inner = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float k = Mathf.Lerp(tail, head, i / (float)steps);
            Vector2 dir = Vector2.FromAngle(start + s.Side * s.Arc * k);
            float thickness = s.Range * 0.62f * Mathf.Sin(Mathf.Pi * i / steps) * (1 - t * 0.6f);
            outer[i] = s.At + dir * s.Range;
            inner[i] = s.At + dir * (s.Range - thickness);
        }
        for (int i = 0; i < steps; i++)
        {
            // Pontas têm espessura zero; triângulos degenerados são evitados desenhando quadriláteros só no miolo.
            var c = new Color(s.Color, (1 - t) * 0.9f);
            DrawLine(outer[i], outer[i + 1], c, 2);
            if (i == 0 || i == steps - 1) continue;
            DrawPrimitive([outer[i], outer[i + 1], inner[i + 1]], [c, c, c], []);
            DrawPrimitive([outer[i], inner[i + 1], inner[i]], [c, c, c], []);
        }
    }
}
