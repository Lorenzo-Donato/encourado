using Encourado.Core;
using Godot;

namespace Encourado.Game;

public sealed partial class Hud : CanvasLayer
{
    private readonly Label _wave, _kills, _combo, _banner, _hint, _help, _debug, _thirst, _intro;
    private readonly HealthBar _health = new();
    private readonly ColorRect _hurt = new() { Color = new Color(0.7f, 0.04f, 0.08f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Queue<string> _introductions = [];
    private float _introTime, _bannerTime, _comboPunch;
    private int _lastCombo;

    public Hud()
    {
        _wave = Text(10, HorizontalAlignment.Right);
        _kills = Text(10, HorizontalAlignment.Right);
        _combo = Text(18, HorizontalAlignment.Right);
        _banner = Text(26, HorizontalAlignment.Center);
        _hint = Text(11, HorizontalAlignment.Center);
        _help = Text(10, HorizontalAlignment.Center);
        _intro = Text(12, HorizontalAlignment.Center);
        _thirst = Text(8, HorizontalAlignment.Left);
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
        Place(_intro, 0, 262, 640, 32);
        Place(_help, 0, 296, 640, 56);
        Place(_thirst, 102, 30, 90, 12);
        Place(_debug, 14, 50, 400, 200);
    }

    /// <summary>Reposiciona tudo para telas mais largas ou altas que 640 x 360, longe dos controles de toque.</summary>
    public void Fit(Vector2 screen, float insetLeft, float insetRight)
    {
        float middle = (screen.X - 640) / 2, right = screen.X - insetRight - 250;
        _hurt.Size = screen;
        _health.Position = new Vector2(14 + insetLeft, 12);
        _thirst.Position = new Vector2(102 + insetLeft, 30);
        _debug.Position = new Vector2(14 + insetLeft, 50);
        _wave.Position = new Vector2(right, 8);
        _kills.Position = new Vector2(right, 22);
        _combo.Position = new Vector2(right, 42);
        _banner.Position = new Vector2(middle, 92);
        _hint.Position = new Vector2(middle, 132);
        _help.Position = new Vector2(middle, 40);
        _intro.Position = new Vector2(middle, screen.Y - 62);
    }

    public void Announce(string text) { _banner.Text = text; _bannerTime = 1.6f; }

    /// <summary>Apresenta uma criatura na primeira vez que ela aparece.</summary>
    public void Introduce(string id) => _introductions.Enqueue("ENEMY_" + id.ToUpperInvariant());

    public void Deny() => _health.Deny();

    public void HurtFlash(float amount) => _hurt.Color = new Color(_hurt.Color, amount);

    public void Sync(CombatWorld world, float delta, string debug)
    {
        _health.Show(world, delta);
        _thirst.Text = Tr("THIRST_" + world.Player.ThirstState.Id.ToUpperInvariant());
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
        _introTime -= delta;
        if (_introTime <= 0 && _introductions.TryDequeue(out string? next)) { _intro.Text = Tr(next); _introTime = 4; }
        _intro.Visible = _introTime > 0 && !dead;
        if (dead) _banner.Text = Tr("DEAD_TITLE");
        _banner.Visible = dead || _bannerTime > 0;
        _hint.Visible = dead;
        if (dead) _hint.Text = string.Format(Pattern(TouchInput.Enabled ? "DEAD_HINT_TOUCH" : "DEAD_HINT"), world.Director.WaveIndex + 1);
        _help.Visible = world.Director.WaveIndex == 0 && !dead;
        _help.Text = Tr(TouchInput.Enabled ? "HELP_TOUCH" : "HELP");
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

    /// <summary>
    /// Vida (vermelho), sangue reclamável (listrado, pulsando) e vida perdida de vez (escuro).
    /// Embaixo: fôlego (ocre) e sede (roxo, em gotas de cima para baixo na urgência).
    /// </summary>
    private sealed partial class HealthBar : Control
    {
        private static readonly Color Ink = new(0.09f, 0.04f, 0.06f);
        private float _health = 1, _reclaim, _stamina = 1, _thirst, _deny, _time;
        private bool _frenzy;

        public void Deny() => _deny = 1;

        public void Show(CombatWorld world, float delta)
        {
            Player p = world.Player;
            _health = p.Health / (float)p.MaxHealth;
            _reclaim = p.Reclaimable / p.MaxHealth;
            _stamina = p.Stamina / world.Content.Player.Stamina;
            _thirst = p.Thirst / 100;
            _frenzy = p.ThirstState.Id == "frenesi";
            _deny = Mathf.MoveToward(_deny, 0, delta * 3);
            _time += delta;
            QueueRedraw();
        }

        public override void _Draw()
        {
            const float w = 160;
            DrawRect(new Rect2(-2, -2, w + 4, 14), Ink);
            DrawRect(new Rect2(0, 0, w, 10), new Color(0.22f, 0.12f, 0.14f));
            float from = Mathf.Round(w * _health), size = Mathf.Round(w * _reclaim);
            if (size >= 1)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(_time * 9);
                DrawRect(new Rect2(from, 0, size, 10), new Color(0.98f, 0.62f, 0.5f) * new Color(pulse, pulse, pulse));
                for (float x = from + 1; x < from + size; x += 4) DrawRect(new Rect2(x, 0, 1, 10), new Color(0.62f, 0.12f, 0.16f));
            }
            DrawRect(new Rect2(0, 0, from, 10), new Color(0.73f, 0.11f, 0.16f));
            DrawRect(new Rect2(0, 0, from, 2), new Color(0.92f, 0.3f, 0.28f));

            var shake = new Vector2(_deny > 0 ? Mathf.Sin(_time * 70) * 2 * _deny : 0, 0);
            DrawRect(new Rect2(-2, 13, 124, 8), Ink.Lerp(new Color(1, 0.3f, 0.2f), _deny));
            DrawRect(new Rect2(shake.X, 15, 120 * _stamina, 4), _stamina < 0.2f ? new Color(0.75f, 0.42f, 0.24f) : new Color(0.93f, 0.72f, 0.36f));

            DrawRect(new Rect2(-2, 22, 84, 7), Ink);
            Color thirst = _frenzy ? new Color(1, 0.25f + 0.2f * Mathf.Sin(_time * 12), 0.3f) : new Color(0.6f, 0.3f, 0.55f);
            DrawRect(new Rect2(0, 24, 80 * _thirst, 3), thirst);
            foreach (float mark in new[] { 0.3f, 0.75f }) DrawRect(new Rect2(80 * mark, 23, 1, 5), new Color(0.96f, 0.9f, 0.8f, 0.7f));
        }
    }
}
