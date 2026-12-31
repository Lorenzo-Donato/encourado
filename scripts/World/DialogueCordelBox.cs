using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Caixa de diálogo com o busto na HORIZONTAL: folha de cordel em cima do mundo parado.
/// A fala sai no idioma escolhido e, menor, no outro. Busto vertical é enquadrado sem esticar; arte já horizontal entra inteira.
/// </summary>
public sealed partial class DialogueCordelBox : CanvasLayer
{
    private const float BustW = 240, BustH = 150, LettersPerSecond = 55;

    private readonly TextureRect _bust = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, TextureFilter = CanvasItem.TextureFilterEnum.Linear };
    private readonly Label _name = new(), _main = new(), _other = new(), _more = new() { Text = "▼" };
    private readonly VBoxContainer _choices = new();
    private readonly Control _root = new();
    private readonly Dictionary<string, Texture2D> _busts = [];
    private DialogueFile _file = null!;
    private SceneDef _scene = null!;
    private Action<string?> _done = null!;
    private int _line;
    private float _shown, _time;

    public bool IsOpen => Visible;
    public string SceneId { get; private set; } = "";

    public override void _Ready()
    {
        Layer = 4;
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        var shade = new ColorRect { Color = new Color(HudDesktopMobile.Ink, 0.45f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        AddChild(_root);
        _root.Theme = MenuKit.BuildTheme();
        _root.Size = new Vector2(616, 170);
        var paper = new Panel { Size = _root.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = HudDesktopMobile.Paper, BorderColor = HudDesktopMobile.Ink, BorderWidthLeft = 4, BorderWidthRight = 4, BorderWidthTop = 4, BorderWidthBottom = 4 });
        _root.AddChild(paper);
        var frame = new ColorRect { Color = HudDesktopMobile.Ink, Position = new Vector2(8, 8), Size = new Vector2(BustW + 4, BustH + 4), ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(frame);
        frame.AddChild(new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(BustW, BustH), ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore });
        frame.GetChild(0).AddChild(_bust);
        _bust.MouseFilter = Control.MouseFilterEnum.Ignore;
        Put(_name, 264, 10, 300, 18, 13, HudDesktopMobile.DarkRed);
        Put(_main, 264, 30, 340, 74, 13, HudDesktopMobile.Ink);
        Put(_other, 264, 118, 322, 40, 9, HudDesktopMobile.Shade);
        Put(_more, 588, 146, 16, 16, 11, HudDesktopMobile.Red);
        _main.AutowrapMode = _other.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _choices.Position = new Vector2(264, 84);
        _choices.CustomMinimumSize = new Vector2(336, 0);
        _choices.AddThemeConstantOverride("separation", 3);
        _root.AddChild(_choices);
    }

    private void Put(Label l, float x, float y, float w, float h, int size, Color color)
    {
        (l.Position, l.Size, l.MouseFilter) = (new Vector2(x, y), new Vector2(w, h), Control.MouseFilterEnum.Ignore);
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        _root.AddChild(l);
    }

    /// <summary>Abre uma cena. "done" recebe a ação da escolha feita, ou nulo se a cena só acabou.</summary>
    public void Open(DialogueFile file, string id, Action<string?> done)
    {
        (_file, _scene, _done, _line, SceneId) = (file, file.Scenes[id], done, 0, id);
        Vector2 screen = GetViewport().GetVisibleRect().Size;
        _root.Position = new Vector2((screen.X - _root.Size.X) / 2, screen.Y - _root.Size.Y - 10).Round();
        Visible = true;
        GetTree().Paused = true;
        ShowLine();
    }

    private void ShowLine()
    {
        LineDef line = _scene.Lines[_line];
        bool english = TranslationServer.GetLocale().StartsWith("en");
        _name.Text = line.Portrait.StartsWith("lu_") ? "Lu" : "Compadre Fulô";
        _main.Text = english ? line.En : line.Pt;
        _other.Text = english ? line.Pt : line.En;
        _bust.Texture = Bust(line.Portrait);
        _shown = 0;
        foreach (Node n in _choices.GetChildren()) { _choices.RemoveChild(n); n.QueueFree(); }
    }

    private Texture2D Bust(string id)
    {
        if (_busts.TryGetValue(id, out Texture2D? ready)) return ready;
        var art = GD.Load<Texture2D>($"res://assets/portraits/{id}.png");
        float w = art.GetWidth(), h = art.GetHeight(), crop = w * BustH / BustW;
        if (w > h) return _busts[id] = art;
        // Vertical: recorta uma janela horizontal na altura do rosto (portraitTop, em fração da altura).
        float top = Mathf.Min(_file.PortraitTop.GetValueOrDefault(id) * h, h - crop);
        return _busts[id] = new AtlasTexture { Atlas = art, Region = new Rect2(0, top, w, crop) };
    }

    private bool LastLine => _line == _scene.Lines.Count - 1;

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _time += (float)delta;
        _shown += (float)delta * LettersPerSecond;
        _main.VisibleCharacters = (int)_shown;
        bool full = _shown >= _main.Text.Length;
        _more.Visible = full && _time % 0.8f < 0.5f && _choices.GetChildCount() == 0;
        // Busto vivo sem quadro novo: respira e se mexe um pouco enquanto fala.
        float talk = full ? 0 : 1;
        _bust.Size = new Vector2(BustW + 8, BustH + 4.5f);
        _bust.Position = new Vector2(-4 + Mathf.Sin(_time * 0.9f) * 1.5f, -2 + Mathf.Sin(_time * 1.7f) * 1.2f + talk * Mathf.Abs(Mathf.Sin(_time * 14)) * 1.2f);
        if (full && LastLine && _scene.Choices.Count > 0 && _choices.GetChildCount() == 0) ShowChoices();
    }

    private void ShowChoices()
    {
        _other.Text = "";
        bool english = TranslationServer.GetLocale().StartsWith("en");
        foreach (ChoiceDef c in _scene.Choices) MenuKit.Button(_choices, english ? c.En : c.Pt, () => Close(c.Action), 12);
        _choices.GetChild<Button>(0).GrabFocus();
    }

    /// <summary>Completa a fala; se já está inteira, passa para a próxima.</summary>
    public void Advance()
    {
        if (!Visible || _choices.GetChildCount() > 0) return;
        if (_shown < _main.Text.Length) { _shown = _main.Text.Length; return; }
        if (!LastLine) { _line++; ShowLine(); }
        else if (_scene.Choices.Count == 0) Close(null);
    }

    public void Close(string? action)
    {
        if (!Visible) return;
        Visible = false;
        GetTree().Paused = false;
        _done(action);
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed("pause") || e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Close(_scene.Choices.Count > 0 ? "voltar" : null);
            return;
        }
        if (_choices.GetChildCount() > 0) return;
        bool tap = e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left };
        if (!tap && !e.IsActionPressed("ui_accept") && !e.IsActionPressed("devour") && !e.IsActionPressed("light")) return;
        GetViewport().SetInputAsHandled();
        Advance();
    }
}
