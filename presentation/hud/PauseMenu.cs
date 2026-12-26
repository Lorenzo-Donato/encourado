using Godot;

namespace Encourado.Game;

public sealed partial class PauseMenu : CanvasLayer
{
    private readonly VBoxContainer _box = new();
    private Button _resume = null!;

    public required GameSettings Settings { get; init; }
    public required Action Restart { get; init; }

    public override void _Ready()
    {
        Layer = 5;
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        var shade = new ColorRect { Color = new Color(0.05f, 0.02f, 0.04f, 0.78f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        _box.Position = new Vector2(180, 34);
        _box.CustomMinimumSize = new Vector2(280, 0);
        _box.AddThemeConstantOverride("separation", 4);
        AddChild(_box);

        var title = new Label { Text = "PAUSED", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 20);
        _box.AddChild(title);
        _resume = AddButton("RESUME", Toggle);
        AddSlider("SET_SHAKE", Settings.Shake, v => Settings.Shake = v);
        AddSlider("SET_FLASH", Settings.Flash, v => Settings.Flash = v);
        AddSlider("SET_PARTICLES", Settings.Particles, v => Settings.Particles = v);
        AddSlider("SET_BLOOD", Settings.Blood, v => Settings.Blood = v);
        AddSlider("SET_SFX", Settings.Sfx, v => Settings.Sfx = v);
        AddSlider("SET_MUSIC", Settings.Music, v => Settings.Music = v);
        AddButton("SET_LANGUAGE", () =>
        {
            Settings.Language = Settings.Language == "pt_BR" ? "en" : "pt_BR";
            TranslationServer.SetLocale(Settings.Language);
        });
        AddButton("RESTART", () => { Toggle(); Restart(); });
        AddButton("QUIT", () => { Settings.Save(); GetTree().Quit(); });
    }

    public void Toggle()
    {
        Visible = !Visible;
        GetTree().Paused = Visible;
        if (Visible) _resume.GrabFocus();
        else Settings.Save();
    }

    private Button AddButton(string key, Action pressed)
    {
        var button = new Button { Text = key };
        button.AddThemeFontSizeOverride("font_size", 11);
        button.Pressed += pressed;
        _box.AddChild(button);
        return button;
    }

    private void AddSlider(string key, float value, Action<float> changed)
    {
        var row = new HBoxContainer();
        var label = new Label { Text = key, CustomMinimumSize = new Vector2(130, 0) };
        label.AddThemeFontSizeOverride("font_size", 11);
        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 1, Step = 0.1, Value = value,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        slider.ValueChanged += v => changed((float)v);
        row.AddChild(label);
        row.AddChild(slider);
        _box.AddChild(row);
    }
}
