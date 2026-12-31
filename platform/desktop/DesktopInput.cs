using Encourado.Core;
using Godot;
using Num = System.Numerics;

namespace Encourado.Game;

/// <summary>Teclado, mouse e controle. A mira segue o último dispositivo usado.</summary>
public sealed class DesktopInput : IPlayerInput
{
    private static readonly (string Action, ActionKind Kind)[] Buttons =
    [
        ("dodge", ActionKind.Dodge), ("dash", ActionKind.Dash), ("devour", ActionKind.Devour), ("heavy", ActionKind.Heavy), ("light", ActionKind.Light),
    ];

    private static readonly (string Action, ActionKind Kind)[] DemoButtons =
    [
        ("dodge", ActionKind.Dodge), ("parry", ActionKind.Parry), ("devour", ActionKind.Devour), ("heavy", ActionKind.Heavy), ("light", ActionKind.Light),
        ("whip", ActionKind.Whip), ("item_1", ActionKind.Item1), ("item_2", ActionKind.Item2), ("item_3", ActionKind.Item3), ("item_4", ActionKind.Item4),
    ];
    private readonly bool _demo;

    /// <summary>O Godot não liga A e B do controle a confirmar e voltar por padrão.</summary>
    public static void BindMenus()
    {
        foreach ((string action, JoyButton b) in new[] { ("ui_accept", JoyButton.A), ("ui_cancel", JoyButton.B) })
        {
            var e = new InputEventJoypadButton { ButtonIndex = b, Device = -1 };
            if (!InputMap.ActionHasEvent(action, e)) InputMap.ActionAddEvent(action, e);
        }
    }

    public DesktopInput(bool demo = false)
    {
        _demo = demo;
        BindMenus();
        Bind("move_left", [Key.A, Key.Left], Pad(JoyButton.DpadLeft), (JoyAxis.LeftX, -1));
        Bind("move_right", [Key.D, Key.Right], Pad(JoyButton.DpadRight), (JoyAxis.LeftX, 1));
        Bind("move_up", [Key.W, Key.Up], Pad(JoyButton.DpadUp), (JoyAxis.LeftY, -1));
        Bind("move_down", [Key.S, Key.Down], Pad(JoyButton.DpadDown), (JoyAxis.LeftY, 1));
        Bind("aim_left", [], [], (JoyAxis.RightX, -1));
        Bind("aim_right", [], [], (JoyAxis.RightX, 1));
        Bind("aim_up", [], [], (JoyAxis.RightY, -1));
        Bind("aim_down", [], [], (JoyAxis.RightY, 1));
        Bind("light", [Key.J], [JoyButton.X], null, MouseButton.Left);
        Bind("heavy", [Key.K], [JoyButton.Y], null, MouseButton.Right);
        Bind("dodge", [Key.Space], [JoyButton.A], null);
        if (demo)
        {
            // Na demo a investida é a esquiva segurada, então Shift e RB aparam; o direcional usa os itens.
            Bind("whip", [Key.L], [JoyButton.B], null, MouseButton.Middle);
            Bind("parry", [Key.Q, Key.Shift], [JoyButton.RightShoulder], null);
            Bind("walk", [Key.Alt, Key.Ctrl], [], null);
            Bind("item_1", [Key.Key1], [JoyButton.DpadUp], null);
            Bind("item_2", [Key.Key2], [JoyButton.DpadRight], null);
            Bind("item_3", [Key.Key3], [JoyButton.DpadDown], null);
            Bind("item_4", [Key.Key4], [JoyButton.DpadLeft], null);
        }
        else Bind("dash", [Key.Shift], [JoyButton.B, JoyButton.RightShoulder], null);
        Bind("devour", demo ? [Key.E, Key.F] : [Key.E], [JoyButton.LeftShoulder], null);
        Bind("restart", [Key.R], [], null);
        Bind("pause", [Key.Escape], [JoyButton.Start], null);

        JoyButton[] Pad(JoyButton b) => demo ? [] : [b];
    }

    /// <summary>Falso quando o último golpe veio do teclado ou do controle: aí a mira é a do movimento.</summary>
    public bool MouseAim { get; private set; }

    public void Observe(InputEvent e)
    {
        if (e.Device == InputEvent.DeviceIdEmulation) return; // Toque virando clique não é mira de mouse.
        if (e is InputEventMouseButton { Pressed: true }) MouseAim = true;
        else if (e is InputEventJoypadButton || e.IsActionPressed("light") || e.IsActionPressed("heavy") || _demo && e.IsActionPressed("whip")) MouseAim = false;
    }

    public InputFrame Read(CombatWorld world, Vector2 mouseWorld)
    {
        Vector2 move = Input.GetVector("move_left", "move_right", "move_up", "move_down", 0.25f);
        Vector2 aim = Input.GetVector("aim_left", "aim_right", "aim_up", "aim_down", 0.4f);
        if (aim == Vector2.Zero && MouseAim) aim = mouseWorld - new Vector2(world.Player.Position.X, world.Player.Position.Y);

        ActionKind pressed = ActionKind.None;
        foreach ((string action, ActionKind kind) in _demo ? DemoButtons : Buttons)
            if (Input.IsActionJustPressed(action)) { pressed = kind; break; }
        var frame = new InputFrame(new Num.Vector2(move.X, move.Y), new Num.Vector2(aim.X, aim.Y), pressed);
        return !_demo ? frame : frame with
        {
            EvadeHeld = Input.IsActionPressed("dodge"), LightHeld = Input.IsActionPressed("light"),
            SmokeHeld = Input.IsActionPressed("item_3"), Walk = Input.IsActionPressed("walk"),
        };
    }

    private static void Bind(string action, Key[] keys, JoyButton[] pads, (JoyAxis Axis, float Sign)? axis, MouseButton mouse = MouseButton.None)
    {
        // A arena e a demo dividem nomes de ação com botões diferentes: vale sempre a última cena aberta.
        if (InputMap.HasAction(action)) InputMap.ActionEraseEvents(action);
        else InputMap.AddAction(action, 0.25f);
        // Posição física: WASD continua no lugar em teclados ABNT2, AZERTY etc.
        foreach (Key k in keys) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = k });
        foreach (JoyButton b in pads) InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = b, Device = -1 });
        if (axis is { } a) InputMap.ActionAddEvent(action, new InputEventJoypadMotion { Axis = a.Axis, AxisValue = a.Sign, Device = -1 });
        if (mouse != MouseButton.None) InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = mouse, Device = -1 });
    }
}
