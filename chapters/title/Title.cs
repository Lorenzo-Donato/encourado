using Godot;

namespace Encourado.Game;

/// <summary>
/// Tela inicial. Jogar abre a demo; a arena antiga continua em "Arena de teste". Argumentos --demo* pulam para a demo. Argumentos de automação (--bot, --smoke, --shots, --wave, --input-check, --touch-check) pulam direto para a arena;
/// --menu-check navega o menu com eventos de controle e teclado; --title-shot=ARQUIVO salva uma captura desta tela e das opções.
/// </summary>
public sealed partial class Title : Node2D
{
    private const string Arena = "res://chapters/sandbox/sandbox.tscn", Demo = "res://scenes/world/DemoRegiao.tscn";
    private const float Scale_ = 2.5f; // O fundo tem 256 x 144 e a tela, 640 x 360.
    private static readonly string[] ArenaArgs = ["bot", "smoke", "shots", "wave", "input-check", "touch-check"];
    private static readonly string[] DemoArgs = ["demo", "demo-check", "demo-touch-check", "demo-smoke", "demo-tour", "demo-film"];

    private readonly GameSettings _settings = GameSettings.Load();
    private readonly List<VBoxContainer> _pages = [];
    // Criados só ao montar a tela: quando a automação pula para a arena, nós fora da árvore vazariam.
    private Sprite2D _hero = null!, _bird = null!;
    private ColorRect _fade = null!;
    private SpriteSheet _birdSheet = null!;
    private AudioDirector _audio = null!;
    private Sprite2D _logo = null!;
    private Control _firstPlay = null!, _firstOption = null!, _firstHelp = null!;
    private float _time;
    private bool _leaving;

    public override void _Ready()
    {
        TranslationServer.SetLocale(_settings.Language);
        string[] args = [.. OS.GetCmdlineUserArgs().Select(a => a.TrimStart('-'))];
        if (args.Any(a => DemoArgs.Contains(a.Split('=')[0])))
        {
            Callable.From(() => GetTree().ChangeSceneToFile(Demo)).CallDeferred();
            return;
        }
        if (args.Any(a => ArenaArgs.Contains(a.Split('=')[0])))
        {
            Callable.From(() => GetTree().ChangeSceneToFile(Arena)).CallDeferred();
            return;
        }
        DesktopInput.BindMenus();
        if (TouchInput.Enabled) GetWindow().ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
        _settings.ApplyWindow();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        BuildBackdrop();
        AddChild(_audio = new AudioDirector { Settings = _settings });
        BuildMenu();
        if (args.Contains("menu-check")) CheckMenu();
        if (args.FirstOrDefault(a => a.StartsWith("title-shot=")) is { } shot) Capture(shot.Split('=', 2)[1]);
    }

    public override void _ExitTree() => SpriteSheet.Unload();

    private void BuildBackdrop()
    {
        AddChild(new Sprite2D { Texture = Load("title_bg"), Centered = false, Scale = Vector2.One * Scale_ });

        // Um carcará cruza o sol de tempos em tempos.
        _birdSheet = SpriteSheet.Get("carcara");
        _bird = new Sprite2D();
        (_bird.Texture, _bird.Hframes, _bird.Vframes) = (_birdSheet.Texture, _birdSheet.Columns, SpriteSheet.Directions);
        _bird.Modulate = new Color(0.13f, 0.04f, 0.07f);
        _bird.Scale = Vector2.One * 0.6f;
        AddChild(_bird);

        SpriteSheet hero = SpriteSheet.Get("encourado_p1");
        AddChild(new Shadow { Position = new Vector2(398, 325) });
        _hero = new Sprite2D();
        (_hero.Texture, _hero.Hframes, _hero.Vframes) = (hero.Texture, hero.Columns, SpriteSheet.Directions);
        _hero.Offset = new Vector2(0, hero.Data.Cell / 2f - hero.Data.Feet);
        _hero.Position = new Vector2(398, 325);
        _hero.Modulate = new Color(0.86f, 0.62f, 0.56f);
        AddChild(_hero);

        AddChild(new CpuParticles2D
        {
            Position = new Vector2(320, 370), Amount = (int)(46 * _settings.Particles) + 1, Lifetime = 7, Preprocess = 7,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle, EmissionRectExtents = new Vector2(340, 8),
            Direction = new Vector2(0.35f, -1), Spread = 18, Gravity = new Vector2(3, -4),
            InitialVelocityMin = 18, InitialVelocityMax = 52, ScaleAmountMin = 1, ScaleAmountMax = 2.4f,
            Color = new Color(1, 0.55f, 0.22f, 0.75f),
        });
        AddChild(_logo = new Sprite2D { Texture = Load("logo"), Scale = Vector2.One * Scale_, Position = new Vector2(322, 62) });
        AddChild(new Sprite2D { Texture = Load("logo_sub"), Position = new Vector2(322, 124) });

        static Texture2D Load(string name) => GD.Load<Texture2D>($"res://assets/ui/{name}.png");
    }

    private void BuildMenu()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        VBoxContainer play = Page(layer, 54, 192, 150);
        _firstPlay = MenuKit.Button(play, "PLAY", () => Play(Demo), 14);
        MenuKit.Button(play, "HOW_TO", () => Open(1, _firstHelp), 14);
        MenuKit.Button(play, "OPTIONS", () => Open(2, _firstOption), 14);
        MenuKit.Button(play, "PLAY_ARENA", () => Play(Arena), 14);
        MenuKit.Button(play, "QUIT", () => { _settings.Save(); GetTree().Quit(); }, 14);

        VBoxContainer help = Page(layer, 54, 146, 380, true);
        help.AddChild(new Label { Text = TouchInput.Enabled ? "HELP_DEMO_TOUCH" : "HELP_DEMO" });
        help.AddChild(new Label { Text = "HELP_DEMO_TIPS" });
        _firstHelp = MenuKit.Button(help, "BACK", Home);

        VBoxContainer options = Page(layer, 54, TouchInput.Enabled ? 44 : 146, 300, true);
        _firstOption = MenuKit.Settings(options, _settings);
        MenuKit.Button(options, "BACK", Home);

        var credit = new Label { Text = "Stray Byte", Position = new Vector2(560, 340) };
        credit.AddThemeFontSizeOverride("font_size", 9);
        credit.AddThemeColorOverride("font_color", new Color(MenuKit.Bone, 0.7f));
        layer.AddChild(credit);
        layer.AddChild(_fade = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(640, 360) });
        Open(0, _firstPlay);
    }

    private VBoxContainer Page(CanvasLayer layer, float x, float y, float width, bool framed = false)
    {
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0), Theme = MenuKit.BuildTheme() };
        box.AddThemeConstantOverride("separation", 3);
        var frame = new PanelContainer { Position = new Vector2(x, y) };
        var style = new StyleBoxFlat { BgColor = new Color(MenuKit.Ink, framed ? 0.88f : 0) };
        style.SetContentMarginAll(framed ? 10 : 0);
        frame.AddThemeStyleboxOverride("panel", style);
        frame.AddChild(box);
        layer.AddChild(frame);
        _pages.Add(box);
        return box;
    }

    private void Open(int page, Control focus)
    {
        for (int i = 0; i < _pages.Count; i++) _pages[i].GetParent<Control>().Visible = i == page;
        focus.GrabFocus();
    }

    private void Home() { _settings.Save(); Open(0, _firstPlay); }

    private void Play(string scene)
    {
        if (_leaving) return;
        _leaving = true;
        _settings.Save();
        CreateTween().TweenProperty(_fade, "color:a", 1, 0.45);
        GetTree().CreateTimer(0.5).Timeout += () => GetTree().ChangeSceneToFile(scene);
    }

    public override void _Notification(int what)
    {
        if (what != NotificationWMGoBackRequest || _pages.Count == 0 || _leaving) return;
        if (_pages[0].IsVisibleInTree()) { _settings.Save(); GetTree().Quit(); }
        else Home();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel") && _pages.Count > 0 && !_pages[0].IsVisibleInTree()) Home();
    }

    public override void _Process(double delta)
    {
        if (_audio is null) return;
        _time += (float)delta;
        if (!_leaving) _fade.Color = new Color(_fade.Color, Mathf.MoveToward(_fade.Color.A, 0, (float)delta * 1.4f));
        _audio.UpdateMusic(false, (float)delta);
        _logo.Position = new Vector2(322, 62 + Mathf.Sin(_time * 0.8f) * 1.5f);
        // Respiração lenta, só no tronco: os pés ficam no chão.
        _hero.Scale = new Vector2(1, 1 + Mathf.Sin(_time * 1.7f) * 0.012f) * Scale_;

        float t = _time % 16 / 9;
        _bird.Visible = t < 1;
        _bird.Position = new Vector2(700 - 780 * t, 176 - 40 * Mathf.Sin(t * Mathf.Pi) + 4 * Mathf.Sin(_time * 3));
        SheetAnim walk = _birdSheet.Find("walk")!;
        _bird.Frame = SpriteSheet.Row(Vector2.Left) * _birdSheet.Columns + walk.Start + (int)(_time * 11) % walk.Count;
    }

    private async void Capture(string path)
    {
        string stem = path.TrimSuffix(".png");
        await ToSignal(GetTree().CreateTimer(4), SceneTreeTimer.SignalName.Timeout);
        Save($"{stem}.png");
        Open(1, _firstHelp);
        await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
        Save($"{stem}_ajuda.png");
        Open(2, _firstOption);
        await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
        Save($"{stem}_opcoes.png");
        GetTree().Quit();

        void Save(string file) => GD.Print($"{file}: {GetViewport().GetTexture().GetImage().SavePng(file)}");
    }

    /// <summary>Abre e fecha as opções, depois começa o jogo, só com o controle.</summary>
    private async void CheckMenu()
    {
        SceneTree tree = GetTree();
        int failures = 0;
        await Wait(0.5);
        await Press(JoyButton.DpadDown);
        await Press(JoyButton.DpadDown);
        await Press(JoyButton.A);
        Expect("controle abre opções", _pages[2].IsVisibleInTree());
        await Press(JoyButton.B);
        Expect("controle volta", _pages[0].IsVisibleInTree());
        await Press(JoyButton.A);
        await Wait(1.2);
        Expect("Jogar abre a demo", tree.CurrentScene is DemoRegiao);
        tree.Quit(failures);

        void Expect(string name, bool ok) { GD.Print($"{(ok ? "ok   " : "FALHA")} {name}"); if (!ok) failures++; }
        async Task Wait(double s) => await tree.ToSignal(tree.CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        async Task Press(JoyButton b)
        {
            foreach (bool down in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = down });
                await Wait(0.08);
            }
        }
    }

    private sealed partial class Shadow : Node2D
    {
        public override void _Draw()
        {
            DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.28f));
            DrawCircle(Vector2.Zero, 46, new Color(0.08f, 0.02f, 0.05f, 0.6f));
        }
    }
}
