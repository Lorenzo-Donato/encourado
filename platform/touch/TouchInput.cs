using Encourado.Core;
using Godot;
using Num = System.Numerics;

namespace Encourado.Game;

/// <summary>
/// Controles na tela: alavanca flutuante na metade esquerda e botões na direita.
/// Sem dedo na tela, repassa a leitura para teclado ou controle físico.
/// </summary>
public sealed partial class TouchInput : CanvasLayer, IPlayerInput
{
    private const float StickRadius = 42, DeadZone = 0.2f, HitPadding = 7, AimRange = 110;
    private const int NoFinger = -1;

    /// <summary>Celular de verdade, ou --touch no computador para testar.</summary>
    public static bool Enabled { get; } = OS.HasFeature("mobile") || OS.GetCmdlineUserArgs().Any(a => a.TrimStart('-').Split('=')[0] is "touch" or "touch-check" or "demo-touch-check");

    private sealed record Pad(ActionKind Kind, string Key, Vector2 FromCorner, float Radius)
    {
        public int Finger = NoFinger;
        /// <summary>Item da barra: a interface desenha, aqui só se toca.</summary>
        public int Slot { get; init; } = -1;
    }

    /// <summary>Demo v1: cinco botões fixos, um que só aparece quando serve e os quatro itens da barra.</summary>
    private static Pad[] DemoPads() =>
    [
        new(ActionKind.Light, "PAD_PEIXEIRA", new Vector2(-50, -50), 31),
        new(ActionKind.Heavy, "PAD_FACAO", new Vector2(-117, -36), 26),
        new(ActionKind.Whip, "PAD_CHICOTE", new Vector2(-104, -98), 25),
        new(ActionKind.Dodge, "PAD_DODGE", new Vector2(-42, -118), 26),
        new(ActionKind.Parry, "PAD_APARAR", new Vector2(-100, -156), 23),
        new(ActionKind.Devour, "PAD_DEVOUR", new Vector2(-42, -178), 27),
        .. Enumerable.Range(0, 4).Select(i => new Pad(ActionKind.Item1 + i, "", Vector2.Zero, 13) { Slot = i }),
    ];

    /// <summary>Posições a partir do canto inferior direito. Perto de 1 cm de diâmetro num celular comum.</summary>
    private Pad[] _pads =
    [
        new(ActionKind.Light, "PAD_LIGHT", new Vector2(-50, -50), 31),
        new(ActionKind.Heavy, "PAD_HEAVY", new Vector2(-118, -38), 26),
        new(ActionKind.Dodge, "PAD_DODGE", new Vector2(-104, -101), 26),
        new(ActionKind.Dash, "PAD_DASH", new Vector2(-40, -121), 24),
        new(ActionKind.Devour, "PAD_DEVOUR", new Vector2(-169, -84), 24),
    ];

    private readonly Queue<ActionKind> _presses = [];
    private readonly Surface _surface;
    private int _stickFinger = NoFinger;
    private Vector2 _stickOrigin, _stickAt;
    private bool _prey, _dead;

    public required IPlayerInput Fallback { get; init; }
    public required Action Pause { get; init; }
    /// <summary>Troca para os botões da demo.</summary>
    public bool Demo { init { if (value) _pads = DemoPads(); _demo = value; } }
    /// <summary>Chave do texto do botão contextual da demo (conversar, executar), ou nulo para escondê-lo.</summary>
    public string? Context { get; set; }
    private readonly bool _demo;

    /// <summary>Tela visível e faixas a evitar por causa do recorte da câmera, em unidades do jogo.</summary>
    public Vector2 Screen { get; private set; } = new(640, 360);
    public float InsetLeft { get; private set; }
    public float InsetRight { get; private set; }

    public Vector2 PauseCenter => new(Screen.X - InsetRight - 26, 26);

    public TouchInput() => _surface = new Surface { Owner_ = this };

    public override void _Ready()
    {
        Layer = 4;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_surface);
        Measure();
    }

    public override void _ExitTree() => Input.EmulateMouseFromTouch = true;

    public override void _Process(double delta)
    {
        // Os menus precisam do toque virando clique; na luta, esse clique seria um golpe leve indesejado.
        Input.EmulateMouseFromTouch = GetTree().Paused;
        Visible = !GetTree().Paused;
        if (GetTree().Paused) Release();
        Measure();
        _surface.QueueRedraw();
    }

    private void Measure()
    {
        Screen = GetViewport().GetVisibleRect().Size;
        if (!OS.HasFeature("mobile")) return;
        Vector2I window = DisplayServer.WindowGetSize();
        Rect2I safe = DisplayServer.GetDisplaySafeArea();
        if (window.X <= 0 || safe.Size.X <= 0) return;
        float scale = Screen.X / window.X;
        InsetLeft = Mathf.Clamp(safe.Position.X * scale, 0, 60);
        InsetRight = Mathf.Clamp((window.X - safe.End.X) * scale, 0, 60);
    }

    public override void _Input(InputEvent e)
    {
        if (GetTree().Paused) return;
        if (e is InputEventScreenDrag drag && drag.Index == _stickFinger) _stickAt = drag.Position;
        if (e is not InputEventScreenTouch touch) return;
        if (touch.Pressed && !touch.Canceled) Press(touch.Index, touch.Position);
        else Lift(touch.Index);
    }

    private void Press(int finger, Vector2 at)
    {
        // Um dedo que "ficou" preso por perda de foco não pode segurar a alavanca.
        Lift(finger);
        if (at.DistanceTo(PauseCenter) < 28) { Pause(); return; }
        if (_dead) { if (!_demo) _presses.Enqueue(ActionKind.Light); return; }
        Pad? pad = _pads.Where(p => (!_demo || p.Kind != ActionKind.Devour || Context is not null) && at.DistanceTo(Center(p)) < p.Radius + HitPadding).MinBy(p => at.DistanceTo(Center(p)) - p.Radius);
        if (pad is not null)
        {
            pad.Finger = finger;
            _presses.Enqueue(pad.Kind);
        }
        else if (at.X < Screen.X * 0.5f && _stickFinger == NoFinger)
        {
            _stickFinger = finger;
            _stickOrigin = _stickAt = at;
        }
    }

    private void Lift(int finger)
    {
        if (_stickFinger == finger) _stickFinger = NoFinger;
        foreach (Pad p in _pads)
            if (p.Finger == finger) p.Finger = NoFinger;
    }

    private void Release()
    {
        _stickFinger = NoFinger;
        foreach (Pad p in _pads) p.Finger = NoFinger;
        _presses.Clear();
    }

    /// <summary>Centro de um botão, para os testes tocarem no lugar certo.</summary>
    public Vector2 CenterOf(ActionKind kind) => Center(_pads.First(p => p.Kind == kind));

    private bool Held(ActionKind kind) => _pads.Any(p => p.Kind == kind && p.Finger != NoFinger);

    private Vector2 Center(Pad p) => p.Slot >= 0 ? HudDesktopMobile.ItemCenter(p.Slot, Screen) : Screen + p.FromCorner - new Vector2(InsetRight, 0);

    private Vector2 Stick()
    {
        if (_stickFinger == NoFinger) return Vector2.Zero;
        Vector2 push = ((_stickAt - _stickOrigin) / StickRadius).LimitLength(1);
        return push.Length() < DeadZone ? Vector2.Zero : push;
    }

    public InputFrame Read(CombatWorld world, Vector2 mouseWorld)
    {
        _dead = !world.Player.Alive;
        _prey = world.FindDevourable() is not null;
        Vector2 stick = Stick();
        bool pressed = _presses.TryDequeue(out ActionKind action);
        bool holding = _demo && _pads.Any(p => p.Finger != NoFinger);
        if (stick == Vector2.Zero && !pressed && !holding) return Fallback.Read(world, mouseWorld);

        // Parado, o golpe vira para o inimigo mais perto. Andando, vale a direção da alavanca.
        Num.Vector2 aim = stick == Vector2.Zero ? NearestEnemy(world) : Num.Vector2.Zero;
        var frame = new InputFrame(new Num.Vector2(stick.X, stick.Y), aim, action);
        return !_demo ? frame : frame with { EvadeHeld = Held(ActionKind.Dodge), LightHeld = Held(ActionKind.Light), SmokeHeld = Held(ActionKind.Item3) };
    }

    private static Num.Vector2 NearestEnemy(CombatWorld world)
    {
        Num.Vector2 best = Num.Vector2.Zero;
        float closest = AimRange;
        foreach (Enemy e in world.Enemies)
        {
            if (!e.Alive || e.State == ActorState.Spawning) continue;
            Num.Vector2 to = e.Position - world.Player.Position;
            float distance = to.Length() - e.Radius;
            if (distance < closest) (closest, best) = (distance, to);
        }
        return best;
    }

    /// <summary>Só desenha; nunca intercepta o toque dos menus.</summary>
    private sealed partial class Surface : Node2D
    {
        private static readonly Color Bone = MenuKit.Bone, Ink = MenuKit.Ink, Blood = MenuKit.Blood;

        public required TouchInput Owner_ { get; init; }

        public override void _Draw()
        {
            TouchInput t = Owner_;
            Vector2 pause = t.PauseCenter;
            Disc(pause, 15, Ink, 0.5f);
            DrawRect(new Rect2(pause + new Vector2(-5, -6), new Vector2(3, 12)), Bone);
            DrawRect(new Rect2(pause + new Vector2(2, -6), new Vector2(3, 12)), Bone);
            if (t._dead) return;

            bool held = t._stickFinger != NoFinger;
            Vector2 origin = held ? t._stickOrigin : new Vector2(t.InsetLeft + 76, t.Screen.Y - 72);
            Disc(origin, StickRadius, Ink, held ? 0.45f : 0.28f);
            Vector2 knob = held ? (t._stickAt - t._stickOrigin).LimitLength(StickRadius) : Vector2.Zero;
            DrawCircle(origin + knob, 18, new Color(Bone, held ? 0.7f : 0.35f));

            foreach (Pad p in t._pads)
            {
                if (p.Slot >= 0 || t._demo && p.Kind == ActionKind.Devour && t.Context is null) continue;
                bool lure = p.Kind == ActionKind.Devour && (t._demo || t._prey);
                bool down = p.Finger != NoFinger, idle = p.Kind == ActionKind.Devour && !lure;
                Vector2 at = t.Center(p);
                Disc(at, p.Radius, down || lure ? Blood : Ink, idle ? 0.22f : down ? 0.85f : 0.5f);
                Font font = ThemeDB.FallbackFont;
                string text = Tr(t._demo && p.Kind == ActionKind.Devour ? t.Context! : p.Key);
                float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X;
                DrawString(font, at + new Vector2(-width / 2, 4), text, HorizontalAlignment.Left, -1, 10, new Color(Bone, idle ? 0.35f : 0.95f));
            }
        }

        private void Disc(Vector2 at, float radius, Color fill, float alpha)
        {
            DrawCircle(at, radius, new Color(fill, alpha));
            DrawArc(at, radius, 0, Mathf.Tau, 40, new Color(Bone, alpha * 0.9f), 1.5f, true);
        }
    }
}
