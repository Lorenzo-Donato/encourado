using Godot;

namespace Encourado.Game;

/// <summary>Aparência e peças comuns aos menus: tinta, osso e carmesim.</summary>
public static class MenuKit
{
    public static readonly Color Bone = new(0.95f, 0.87f, 0.72f), Ink = new(0.09f, 0.03f, 0.05f), Blood = new(0.62f, 0.07f, 0.12f);

    public static Theme BuildTheme()
    {
        var theme = new Theme { DefaultFontSize = 11 };
        StyleBoxFlat Box(Color fill, int left)
        {
            var box = new StyleBoxFlat { BgColor = fill, BorderColor = Bone, BorderWidthLeft = left };
            // No celular as linhas são mais altas, para caber o dedo.
            float tall = TouchInput.Enabled ? 5 : 3;
            (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (10, 10, tall, tall);
            return box;
        }
        theme.SetStylebox("normal", "Button", Box(new Color(Ink, 0.72f), 0));
        theme.SetStylebox("hover", "Button", Box(Blood, 3));
        theme.SetStylebox("pressed", "Button", Box(Blood.Darkened(0.3f), 3));
        // Foco e mouse têm o mesmo visual: controle e teclado sempre mostram onde estão.
        theme.SetStylebox("focus", "Button", Box(new Color(Blood, 0.85f), 3));
        foreach (string state in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" })
            theme.SetColor(state, "Button", Bone);
        theme.SetColor("font_color", "Label", Bone);
        return theme;
    }

    public static Button Button(Container parent, string key, Action pressed, int size = 11)
    {
        var button = new Button { Text = key, Alignment = HorizontalAlignment.Left };
        button.AddThemeFontSizeOverride("font_size", size);
        button.Pressed += pressed;
        button.MouseEntered += () => button.GrabFocus();
        parent.AddChild(button);
        return button;
    }

    /// <summary>Controles de preferências, iguais na tela inicial e na pausa. Devolve o primeiro para receber o foco.</summary>
    public static Control Settings(Container parent, GameSettings s)
    {
        HSlider first = Slider(parent, "SET_SHAKE", s.Shake, v => s.Shake = v);
        Slider(parent, "SET_FLASH", s.Flash, v => s.Flash = v);
        Slider(parent, "SET_PARTICLES", s.Particles, v => s.Particles = v);
        Slider(parent, "SET_BLOOD", s.Blood, v => s.Blood = v);
        Slider(parent, "SET_SFX", s.Sfx, v => s.Sfx = v);
        Slider(parent, "SET_MUSIC", s.Music, v => s.Music = v);
        if (!TouchInput.Enabled) Button(parent, "SET_FULLSCREEN", () => { s.Fullscreen = !s.Fullscreen; s.ApplyWindow(); });
        Button(parent, "SET_LANGUAGE", () =>
        {
            s.Language = s.Language == "pt_BR" ? "en" : "pt_BR";
            TranslationServer.SetLocale(s.Language);
        });
        return first;
    }

    private static HSlider Slider(Container parent, string key, float value, Action<float> changed)
    {
        var row = new HBoxContainer();
        var label = new Label { Text = key, CustomMinimumSize = new Vector2(130, 0) };
        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 1, Step = 0.1, Value = value,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(0, TouchInput.Enabled ? 24 : 0),
        };
        slider.ValueChanged += v => changed((float)v);
        slider.FocusEntered += () => label.AddThemeColorOverride("font_color", new Color(1, 0.6f, 0.4f));
        slider.FocusExited += () => label.RemoveThemeColorOverride("font_color");
        row.AddChild(label);
        row.AddChild(slider);
        parent.AddChild(row);
        return slider;
    }
}
