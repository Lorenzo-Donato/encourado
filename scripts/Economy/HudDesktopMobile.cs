using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Interface da demo no PC e no celular: vida, estamina, sede, moedas, relógio, melhorias e os quatro itens.
/// Fica acima da troca de paleta, sempre nas cores do dia.
/// </summary>
public sealed partial class HudDesktopMobile : CanvasLayer
{
    public static readonly Color Paper = Color.Color8(244, 234, 210), Ink = Color.Color8(22, 18, 21), Red = Color.Color8(194, 39, 45),
        DarkRed = Color.Color8(120, 31, 38), Lamp = Color.Color8(252, 225, 154), Ember = Color.Color8(232, 90, 52), Sand = Color.Color8(196, 168, 120),
        Shade = Color.Color8(75, 62, 59), Steel = Color.Color8(88, 114, 133);

    private readonly Panel_ _panel = new();
    private readonly Label _banner = Text(26), _caption = Text(12), _prompt = Text(11), _debug = Text(8);
    private readonly ColorRect _hurt = new() { Color = new Color(0.7f, 0.04f, 0.08f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Queue<string> _captions = [];
    private float _captionTime, _bannerTime;

    public DemoSession Session { get; set; } = null!;
    public Vector2 Screen { get; private set; } = new(640, 360);
    public float InsetLeft { get; private set; }
    public float InsetRight { get; private set; }
    /// <summary>Texto do botão contextual (conversar, executar), ou nulo.</summary>
    public string? Prompt { get; set; }
    public string CaptionText => _captionTime > 0 ? _caption.Text : "";

    /// <summary>Centro de cada item, igual para o desenho e para o toque.</summary>
    public static Vector2 ItemCenter(int slot, Vector2 screen) => new(screen.X / 2 + (slot - 1.5f) * 40, screen.Y - 24);

    public override void _Ready()
    {
        Layer = 3;
        _panel.Hud = this;
        AddChild(_hurt);
        AddChild(_panel);
        foreach (Label l in new[] { _banner, _caption, _prompt, _debug }) AddChild(l);
        _debug.HorizontalAlignment = HorizontalAlignment.Left;
        _caption.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Fit(Screen, 0, 0);
    }

    public void Fit(Vector2 screen, float left, float right)
    {
        (Screen, InsetLeft, InsetRight) = (screen, left, right);
        _hurt.Size = screen;
        (_banner.Position, _banner.Size) = (new Vector2(0, 104), new Vector2(screen.X, 40));
        float width = Mathf.Min(420, screen.X - 200);
        (_caption.Position, _caption.Size) = (new Vector2((screen.X - width) / 2, 66), new Vector2(width, 40));
        (_prompt.Position, _prompt.Size) = (new Vector2(0, screen.Y - 66), new Vector2(screen.X, 18));
        _debug.Position = new Vector2(14 + left, 76);
    }

    public void Say(string text, bool urgent = false)
    {
        if (urgent) { _captions.Clear(); _captionTime = 0; }
        _captions.Enqueue(text);
    }

    public void Announce(string text) { _banner.Text = text; _bannerTime = 1.8f; }
    public void HurtFlash(float amount) => _hurt.Color = new Color(_hurt.Color, amount);
    public void Deny() => _panel.Deny = 1;
    public void ClearCaptions() { _captions.Clear(); _captionTime = 0; _caption.Visible = false; }

    public void Sync(float delta, string debug)
    {
        bool dead = !Session.World.Player.Alive;
        _hurt.Color = new Color(_hurt.Color, Mathf.MoveToward(_hurt.Color.A, 0, delta * 1.4f));
        _captionTime -= delta;
        // Com fila, cada fala fica um pouco menos; a última espera mais, para dar tempo de ler.
        if (_captionTime <= 0 && _captions.TryDequeue(out string? next)) (_caption.Text, _captionTime) = (next, 2.5f + next.Length * 0.05f);
        _caption.Visible = _captionTime > 0 && !dead;
        _bannerTime -= delta;
        if (dead) _banner.Text = Tr("DEAD_TITLE");
        _banner.Visible = dead || _bannerTime > 0;
        _prompt.Visible = Prompt is not null && !TouchInput.Enabled && !dead;
        if (Prompt is not null) _prompt.Text = "[E]  " + Tr(Prompt);
        _debug.Text = debug;
        _panel.Advance(delta);
    }

    public static Label Text(int size)
    {
        var label = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", Paper);
        label.AddThemeColorOverride("font_outline_color", Ink);
        label.AddThemeConstantOverride("outline_size", 5);
        return label;
    }

    private sealed partial class Panel_ : Control
    {
        private readonly Texture2D _icons = GD.Load<Texture2D>("res://assets/items/items_e_vfx_hud.png");
        private float _time, _coinPunch;
        private int _lastCoins;
        public float Deny;
        public HudDesktopMobile Hud = null!;

        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public void Advance(float delta)
        {
            _time += delta;
            Deny = Mathf.MoveToward(Deny, 0, delta * 3);
            _coinPunch = Mathf.MoveToward(_coinPunch, 0, delta * 5);
            if (Hud.Session.Coins > _lastCoins) _coinPunch = 1;
            _lastCoins = Hud.Session.Coins;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Bars(new Vector2(14 + Hud.InsetLeft, 12));
            Status(new Vector2(Hud.Screen.X - Hud.InsetRight - (TouchInput.Enabled ? 54 : 14), 10));
            for (int i = 0; i < 4; i++) Slot(i);
        }

        private void Bars(Vector2 at)
        {
            Player p = Hud.Session.World.Player;
            const float w = 160;
            Rect(at, -2, -2, w + 4, 14, Ink);
            Rect(at, 0, 0, w, 10, Shade);
            float full = Mathf.Round(w * p.Health / p.MaxHealth), back = Mathf.Round(w * p.Reclaimable / p.MaxHealth);
            Rect(at, full, 0, back, 10, Ember);
            for (float x = full + 1; x < full + back; x += 4) Rect(at, x, 0, 1, 10, DarkRed);
            Rect(at, 0, 0, full, 10, Red);
            if (p.Shield > 0)
            {
                // Escudo de fumaça: faixa clara por cima da vida, na mesma escala.
                Rect(at, 0, 0, Mathf.Min(w, w * p.Shield / p.MaxHealth), 4, Paper);
            }
            var shake = new Vector2(Deny > 0 ? Mathf.Sin(_time * 70) * 2 * Deny : 0, 0);
            float stamina = 120 * p.MaxStamina / 100;
            Rect(at, -2, 14, stamina + 4, 8, Ink.Lerp(Red, Deny));
            Rect(at + shake, 0, 16, stamina * p.Stamina / p.MaxStamina, 4, p.Stamina < p.MaxStamina * 0.2f ? Ember : Lamp);
            Rect(at, -2, 24, 124, 8, Ink);
            Color thirst = p.Frenzy ? Red.Lerp(Ember, 0.5f + 0.5f * Mathf.Sin(_time * 12)) : Color.Color8(105, 54, 84);
            Rect(at, 0, 26, 120 * p.Thirst / 100, 4, thirst);
            Write(at + new Vector2(126, 32), Tr(p.Frenzy ? "THIRST_FRENESI" : "HUD_THIRST"), 8, p.Frenzy ? Ember : Paper);
            if (Hud.Session.LevelsOwned > 0) Wear(at + new Vector2(0, 38));
        }

        /// <summary>Mortes até o equipamento gastar.</summary>
        private void Wear(Vector2 at)
        {
            DemoSession s = Hud.Session;
            int total = s.Data.Economy.WearDeaths;
            for (int i = 0; i < total; i++)
            {
                Rect(at, i * 11, 0, 9, 6, Ink);
                if (i < total - s.Wear) Rect(at, i * 11 + 1, 1, 7, 4, Sand);
            }
            if (s.Worn) Write(at + new Vector2(total * 11 + 4, 7), Tr("HUD_WORN"), 8, _time % 1 < 0.6f ? Ember : Paper);
        }

        private void Status(Vector2 right)
        {
            DemoSession s = Hud.Session;
            Icon(5, right + new Vector2(-11, 10), 22 + 6 * _coinPunch);
            WriteRight(right + new Vector2(-26, 15), s.Coins.ToString(), 14, _coinPunch > 0 ? Lamp : Paper);
            string clock = $"{(int)s.HourOfDay:00}h{(int)(s.HourOfDay % 1 * 60) / 10 * 10:00}";
            WriteRight(right + new Vector2(-26, 33), clock, 11, Paper);
            Vector2 sky = right + new Vector2(-11, 29);
            bool night = s.Hour.Palette == "noite";
            DrawCircle(sky, 7, Ink);
            DrawCircle(sky, 5, night ? Steel : s.Hour.Palette == "entardecer" ? Ember : Lamp);
            if (night) DrawCircle(sky + new Vector2(2.5f, -1.5f), 4, Ink);
            if (s.Hour.Zombies) WriteRight(right + new Vector2(0, 48), Tr("HUD_ZOMBIES"), 8, Ember);
            string goal = s.Stage switch
            {
                DemoStage.Intro => Tr("GOAL_TALK"),
                DemoStage.Training => $"{Tr("GOAL_TRAIN")} {(int)s.Lesson + 1}/{(int)Lesson.Done}",
                DemoStage.Mission => Tr("GOAL_TALK"),
                DemoStage.Hunt => $"{Tr("GOAL_HUNT")} {s.LevelsOwned}/{s.LevelsTotal}",
                _ => Tr("GOAL_DONE"),
            };
            WriteRight(right + new Vector2(0, s.Hour.Zombies ? 60 : 48), goal, 9, Paper);
        }

        private void Slot(int i)
        {
            DemoSession s = Hud.Session;
            Vector2 c = ItemCenter(i, Hud.Screen);
            var box = new Rect2(c - new Vector2(17, 17), new Vector2(34, 34));
            int count = s.Satchel.Count(i);
            bool ready = i == 3 ? s.Satchel.Pembas > 0 && s.Satchel.HasSmoke : count > 0;
            bool active = s.World.Player.State == ActorState.UsingItem && s.World.Player.ItemSlot == i;
            DrawRect(box, new Color(Ink, 0.75f));
            DrawRect(box, active ? Lamp : ready ? Sand : Shade, false, 2);
            int cell = i switch { 0 => 0, 1 => 1, 2 => s.Satchel.Cachimbo > 0 || s.Satchel.Charutos == 0 ? 2 : 3, _ => 4 };
            Icon(cell, c, 28, ready ? 1 : 0.35f);
            Write(c + new Vector2(8, 16), count.ToString(), 10, count > 0 ? Paper : Ember);
            if (!TouchInput.Enabled) Write(c + new Vector2(-15, -7), (i + 1).ToString(), 8, Lamp);
        }

        private void Rect(Vector2 at, float x, float y, float w, float h, Color c) { if (w > 0) DrawRect(new Rect2(at + new Vector2(x, y), new Vector2(w, h)), c); }
        private void Icon(int cell, Vector2 center, float size, float alpha = 1) =>
            DrawTextureRectRegion(_icons, new Rect2(center - Vector2.One * size / 2, Vector2.One * size), new Rect2(cell * 32, 0, 32, 32), new Color(1, 1, 1, alpha));
        private void Write(Vector2 at, string text, int size, Color color)
        {
            Font font = ThemeDB.FallbackFont;
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 4, Ink);
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
        }
        private void WriteRight(Vector2 at, string text, int size, Color color) =>
            Write(at - new Vector2(ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1, size).X, 0), text, size, color);
    }
}
