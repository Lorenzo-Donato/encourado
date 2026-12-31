using Godot;

namespace Encourado.Game;

public sealed partial class PauseMenu : CanvasLayer
{
    private Button _resume = null!;
    private VBoxContainer _box = null!;

    public required GameSettings Settings { get; init; }
    public required Action Restart { get; init; }
    public required Action ToTitle { get; init; }
    public required Action NextSkin { get; init; }
    public string RestartKey { get; init; } = "RESTART";

    public Vector2 ResumeCenter => _resume.GetGlobalRect().GetCenter();

    public override void _Ready()
    {
        Layer = 5;
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        var shade = new ColorRect { Color = new Color(0.05f, 0.02f, 0.04f, 0.8f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        var box = new VBoxContainer { Position = new Vector2(180, 20), CustomMinimumSize = new Vector2(280, 0), Theme = MenuKit.BuildTheme() };
        box.AddThemeConstantOverride("separation", 3);
        AddChild(_box = box);

        var title = new Label { Text = "PAUSED", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 20);
        box.AddChild(title);
        _resume = MenuKit.Button(box, "RESUME", Toggle);
        MenuKit.Settings(box, Settings);
        // No celular não há F10: a comparação de visuais fica aqui.
        if (TouchInput.Enabled) MenuKit.Button(box, "SET_SKIN", () => { Toggle(); NextSkin(); });
        MenuKit.Button(box, RestartKey, () => { Toggle(); Restart(); });
        MenuKit.Button(box, "TO_TITLE", () => { Toggle(); ToTitle(); });
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible || !e.IsActionPressed("ui_cancel") && !e.IsActionPressed("pause")) return;
        GetViewport().SetInputAsHandled();
        Toggle();
    }

    public void Toggle()
    {
        Visible = !Visible;
        GetTree().Paused = Visible;
        if (Visible)
        {
            if (TouchInput.Enabled) _box.Position = ((GetViewport().GetVisibleRect().Size - _box.GetCombinedMinimumSize()) / 2).Round();
            _resume.GrabFocus();
        }
        else Settings.Save();
    }
}
