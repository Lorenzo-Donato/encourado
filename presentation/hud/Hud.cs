using Encourado.Core;
using Godot;

namespace Encourado.Game;

public sealed partial class Hud : CanvasLayer
{
    private readonly Label _wave, _kills, _combo, _banner, _hint, _help, _debug;
    private readonly HealthBar _health = new();
    private readonly ColorRect _hurt = new() { Color = new Color(0.7f, 0.04f, 0.08f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
    private float _bannerTime, _comboPunch;
    private int _lastCombo;

    public Hud()
    {
        _wave = Text(10, HorizontalAlignment.Right);
        _kills = Text(10, HorizontalAlignment.Right);
        _combo = Text(18, HorizontalAlignment.Right);
        _banner = Text(26, HorizontalAlignment.Center);
        _hint = Text(11, HorizontalAlignment.Center);
        _help = Text(10, HorizontalAlignment.Center);
        _debug = Text(8, HorizontalAlignment.Left);
    }

    public override void _Ready()
    {
        Place(_hurt, 0, 0, 640, 360);
        _health.Position = new Vector2(14, 12);
        AddChild(_health);
        Place(_wave, 426, 8, 200, 16);
        Place(_kills, 426, 22, 200, 16);
        Place(_combo, 426, 42, 200, 28);
        Place(_banner, 0, 92, 640, 40);
        Place(_hint, 0, 132, 640, 20);
        Place(_help, 0, 296, 640, 56);
        Place(_debug, 14, 40, 400, 200);
    }

    public void Announce(string text) { _banner.Text = text; _bannerTime = 1.6f; }

    public void HurtFlash(float amount) => _hurt.Color = new Color(_hurt.Color, amount);

    public void Sync(CombatWorld world, float delta, string debug)
    {
        _health.Show(world.Player.Health / (float)world.Player.MaxHealth, world.Player.DashCooldown / (float)world.Content.Player.DashCooldown, delta);
        _wave.Text = string.Format(Pattern("WAVE"), world.Director.WaveIndex + 1);
        _kills.Text = string.Format(Pattern("KILLS"), world.Kills);
        _combo.Text = world.Combo >= 3 ? string.Format(Pattern("COMBO"), world.Combo) : "";
        if (world.Combo > _lastCombo) _comboPunch = 1;
        _lastCombo = world.Combo;
        _comboPunch = Mathf.MoveToward(_comboPunch, 0, delta * 6);
        _combo.AddThemeColorOverride("font_color", new Color(0.96f, 0.9f, 0.8f).Lerp(new Color(1, 0.42f, 0.26f), _comboPunch));
        _hurt.Color = new Color(_hurt.Color, Mathf.MoveToward(_hurt.Color.A, 0, delta * 1.4f));

        bool dead = !world.Player.Alive;
        _bannerTime -= delta;
        if (dead) _banner.Text = Tr("DEAD_TITLE");
        _banner.Visible = dead || _bannerTime > 0;
        _hint.Visible = dead;
        if (dead) _hint.Text = string.Format(Pattern("DEAD_HINT"), world.Director.WaveIndex + 1);
        _help.Visible = world.Director.WaveIndex == 0 && !dead;
        _help.Text = Tr("HELP");
        _debug.Text = debug;
    }

    /// <summary>As traduções usam %d, legível para tradutores.</summary>
    private string Pattern(string key) => Tr(key).Replace("%d", "{0}");

    private static Label Text(int size, HorizontalAlignment align)
    {
        var label = new Label { HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(0.96f, 0.9f, 0.8f));
        label.AddThemeColorOverride("font_outline_color", new Color(0.09f, 0.04f, 0.06f));
        label.AddThemeConstantOverride("outline_size", 5);
        return label;
    }

    private void Place(Control c, float x, float y, float w, float h)
    {
        c.Position = new Vector2(x, y);
        c.Size = new Vector2(w, h);
        AddChild(c);
    }

    private sealed partial class HealthBar : Control
    {
        private float _value = 1, _ghost = 1, _dash;

        public void Show(float value, float dash, float delta)
        {
            _value = value;
            _dash = dash;
            _ghost = _ghost < value ? value : Mathf.MoveToward(_ghost, value, delta * 0.45f);
            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(-2, -2, 164, 13), new Color(0.09f, 0.04f, 0.06f));
            DrawRect(new Rect2(0, 0, 160, 9), new Color(0.25f, 0.13f, 0.14f));
            DrawRect(new Rect2(0, 0, 160 * _ghost, 9), new Color(0.9f, 0.72f, 0.5f));
            DrawRect(new Rect2(0, 0, 160 * _value, 9), new Color(0.73f, 0.11f, 0.16f));
            DrawRect(new Rect2(0, 0, 160 * _value, 2), new Color(0.92f, 0.3f, 0.28f));
            DrawRect(new Rect2(-2, 13, 54, 5), new Color(0.09f, 0.04f, 0.06f));
            DrawRect(new Rect2(-1, 14, 52 * (1 - _dash), 3), _dash > 0 ? new Color(0.5f, 0.36f, 0.27f) : new Color(0.9f, 0.68f, 0.36f));
        }
    }
}
