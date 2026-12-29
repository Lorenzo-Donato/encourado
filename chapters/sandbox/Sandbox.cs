using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Arena experimental da Milestone 1. Liga entrada, simulação e apresentação.
/// Argumentos após "--": --bot, --smoke=TICKS, --shots=PASTA, --seed=N, --wave=N, --skin=N, --input-check, --touch (controles na tela), --touch-check (ou =ARQUIVO, que salva a tela de pausa), --overview (mapa inteiro, para capturas).
/// </summary>
public sealed partial class Sandbox : Node2D
{
    private const string CombatPath = "res://content/combat/combat.json";
    private const string EncounterPath = "res://content/encounters/sandbox.json";
    private static readonly Color HitFlash = new(1, 0.95f, 0.85f), HurtFlash = new(1, 0.25f, 0.2f);
    private static readonly int[] ShotTicks = [90, 260, 420, 640, 900, 1300];

    /// <summary>Propostas visuais do protagonista, em avaliação pelos criadores.</summary>
    private static readonly string[] Skins = ["encourado_p1", "encourado_p2", "encourado_p3"];

    private readonly Dictionary<int, ActorView> _views = [];
    private readonly List<Sprite2D> _obstacles = [];
    private readonly HashSet<string> _met = [];
    private bool _dev;
    private readonly GameSettings _settings = GameSettings.Load();
    private readonly DesktopInput _desktop = new();
    private IPlayerInput _input = null!;
    private TouchInput? _touch;
    private CombatWorld _world = null!;
    private GroundView _ground = null!;
    private Node2D _actors = null!;
    private EffectsView _effects = null!;
    private TelegraphView _telegraphs = null!;
    private DebugView _debugView = null!;
    private CameraRig _camera = null!;
    private Hud _hud = null!;
    private PauseMenu _pause = null!;
    private AudioDirector _audio = null!;
    private int _skin, _slow = 1, _slowCounter, _deadTicks, _smokeTicks, _ticks;
    private bool _frozen, _stepOnce, _showStats;
    private double _worstStepMs;
    private string? _shots;

    public override void _Ready()
    {
        TranslationServer.SetLocale(_settings.Language);
        Dictionary<string, string> args = OS.GetCmdlineUserArgs().Select(a => a.TrimStart('-').Split('=', 2))
            .GroupBy(a => a[0]).ToDictionary(g => g.Key, g => g.Last().ElementAtOrDefault(1) ?? "");
        int seed = args.TryGetValue("seed", out string? s) ? s.ToInt() : (int)(GD.Randi() & 0x7fffffff);
        _smokeTicks = args.TryGetValue("smoke", out string? t) ? Math.Max(1, t.ToInt()) : 0;
        _shots = args.GetValueOrDefault("shots");
        _dev = OS.IsDebugBuild() || args.ContainsKey("dev");
        bool automated = _smokeTicks > 0 || _shots is not null;
        if (TouchInput.Enabled)
        {
            // No celular a luta ocupa a tela toda; na tela inicial a proporção é fixa.
            GetWindow().ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
            _touch = new TouchInput { Fallback = _desktop, Pause = () => _pause.Toggle() };
        }
        _input = automated || args.ContainsKey("bot") ? new BotInput(seed) : _touch ?? (IPlayerInput)_desktop;

        _world = new CombatWorld(LoadContent(), seed);
        if (args.TryGetValue("wave", out string? wave)) _world.RestartWave(wave.ToInt() - 1);
        if (args.TryGetValue("skin", out string? skin)) _skin = Math.Clamp(skin.ToInt() - 1, 0, Skins.Length - 1);
        BuildScene();
        if (args.ContainsKey("overview")) _camera.Zoom = Vector2.One * 0.55f;
        if (args.ContainsKey("input-check")) CheckInput();
        if (args.ContainsKey("touch-check")) CheckTouch();
    }

    private static CombatContent LoadContent() =>
        CombatContent.Parse(Godot.FileAccess.GetFileAsString(CombatPath), Godot.FileAccess.GetFileAsString(EncounterPath));

    private void BuildScene()
    {
        _ground = new GroundView { Encounter = _world.Content.Encounter };
        AddChild(_ground);
        AddChild(_telegraphs = new TelegraphView { World = _world });
        AddChild(_actors = new Node2D { YSortEnabled = true });
        BuildObstacles();
        foreach (EnemyDef e in _world.Content.Enemies.Values) SpriteSheet.Get(e.Id);
        AddChild(_effects = new EffectsView { Settings = _settings, Ground = _ground, World = _world });
        AddChild(_debugView = new DebugView { World = _world });
        AddChild(_camera = new CameraRig { Settings = _settings });
        AddChild(_hud = new Hud());
        AddChild(_audio = new AudioDirector { Settings = _settings });
        AddChild(_pause = new PauseMenu { Settings = _settings, NextSkin = NextSkin, Restart = () => Restart(0), ToTitle = () => GetTree().ChangeSceneToFile("res://chapters/title/title.tscn") });
        if (_touch is not null) AddChild(_touch);
        _camera.Snap(_world.Player.Position.ToGodot());
    }

    private void BuildObstacles()
    {
        foreach (Sprite2D old in _obstacles) old.QueueFree();
        _obstacles.Clear();
        foreach (ObstacleDef o in _world.Content.Encounter.Obstacles)
        {
            var texture = GD.Load<Texture2D>($"res://assets/tiles/{o.Kind}.png");
            var sprite = new Sprite2D
            {
                Texture = texture, Position = new Vector2(o.X + o.W / 2, o.Y + o.H),
                Offset = new Vector2(0, -texture.GetHeight() / 2f + 3),
            };
            _obstacles.Add(sprite);
            _actors.AddChild(sprite);
        }
    }

    public override void _ExitTree() => SpriteSheet.Unload();

    public override void _PhysicsProcess(double delta)
    {
        if (_frozen && !_stepOnce) return;
        if (!_stepOnce && ++_slowCounter < _slow) return;
        _slowCounter = 0;
        _stepOnce = false;

        InputFrame input = _input.Read(_world, GetGlobalMousePosition());
        ulong started = Time.GetTicksUsec();
        _world.Step(input);
        _worstStepMs = Math.Max(_worstStepMs * 0.99, (Time.GetTicksUsec() - started) / 1000.0);
        SyncViews();
        foreach (SimEvent e in _world.Events) React(e);

        _deadTicks = _world.Player.Alive ? 0 : _deadTicks + 1;
        bool wantsRetry = _input is BotInput || input.Pressed is ActionKind.Light or ActionKind.Heavy;
        // Meio segundo de espera: o golpe que o jogador já estava apertando não pula a tela de morte.
        if (_deadTicks > 30 && wantsRetry) Restart(null);
        Automate();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        bool realtime = _slow == 1 && !_frozen;
        float alpha = realtime ? (float)Engine.GetPhysicsInterpolationFraction() : 1;
        Enemy? prey = _world.FindDevourable();
        foreach (ActorView v in _views.Values)
        {
            v.Devourable = v.Actor == prey;
            v.Covering = v.Actor is Enemy { Alive: true } && Hides(v.Position, v.Height, 20 + v.Actor.Radius);
            v.Sync(alpha, dt);
        }
        foreach (Sprite2D o in _obstacles)
            o.Modulate = new Color(1, 1, 1, Mathf.MoveToward(o.Modulate.A, Hides(o.Position, o.Texture.GetHeight(), o.Texture.GetWidth() / 2f) ? 0.5f : 1, dt * 5));
        _effects.Advance(_frozen ? 0 : dt / _slow);
        _telegraphs.QueueRedraw();
        if (_debugView.Visible) _debugView.QueueRedraw();

        Player player = _world.Player;
        Vector2 at = player.PreviousPosition.ToGodot().Lerp(player.Position.ToGodot(), alpha);
        Vector2 look = _input == _desktop && _desktop.MouseAim ? (GetGlobalMousePosition() - at) / 160 : player.Velocity.ToGodot() / 150;
        _camera.Follow(at, look, new Rect2(0, 0, _world.Arena.W, _world.Arena.H), dt);
        if (_touch is not null) _hud.Fit(_touch.Screen, _touch.InsetLeft, _touch.InsetRight);
        _hud.Sync(_world, dt, DebugText());
        _audio.UpdateMusic(_world.Director.Fighting && player.Alive, dt);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        _desktop.Observe(e);
        if (e.IsActionPressed("pause")) { _pause.Toggle(); return; }
        if (e.IsActionPressed("restart")) { Restart(null); return; }
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.F10)
        {
            // Fica fora do modo dev: é a comparação de propostas do Encourado para os criadores.
            NextSkin();
            return;
        }
        if (!_dev) return;
        switch (key.Keycode)
        {
            case Key.F1: _debugView.Visible = !_debugView.Visible; break;
            case Key.F2: _showStats = !_showStats; break;
            case Key.F3: _slow = _slow == 1 ? 4 : 1; break;
            case Key.F4: if (_frozen) _stepOnce = true; else _frozen = true; break;
            case Key.F5: if (_frozen) _frozen = false; else _world.GodMode = !_world.GodMode; break;
            case Key.F6: _world.SpawnEnemy("caititu"); break;
            case Key.F7: _world.SpawnEnemy("boi"); break;
            case Key.F8: ReloadContent(); break;
            case Key.F11: _world.SpawnEnemy("xiquexique"); break;
            case Key.Insert: _world.SpawnEnemy("carcara"); break;
            case Key.F12: _world.SpawnEnemy("peba"); break;
            case Key.F9: _world.KillAllEnemies(); break;
        }
    }

    private void NextSkin()
    {
        _skin = (_skin + 1) % Skins.Length;
        _views[0].Wear(SpriteSheet.Get(Skins[_skin]));
        _hud.Announce(Tr("SKIN_" + (_skin + 1)));
    }

    public override void _Notification(int what)
    {
        // Voltar do Android pausa ou retoma; trocar de aplicativo só pausa.
        if (what != NotificationWMGoBackRequest && what != NotificationApplicationPaused || !IsNodeReady()) return;
        if (what == NotificationWMGoBackRequest || !_pause.Visible) _pause.Toggle();
    }

    /// <summary>Algo nesta posição, com esta altura e meia largura, tampa o Encourado?</summary>
    private bool Hides(Vector2 at, float height, float halfWidth)
    {
        Vector2 d = at - _world.Player.Position.ToGodot();
        return d.Y > 1 && d.Y < height * 0.85f && Mathf.Abs(d.X) < halfWidth;
    }

    private void Restart(int? wave)
    {
        _world.RestartWave(wave);
        _deadTicks = 0;
        foreach (ActorView v in _views.Values) v.QueueFree();
        _views.Clear();
        _effects.Clear();
        if (wave == 0) _ground.Clear();
        SyncViews();
        _camera.Snap(_world.Player.Position.ToGodot());
    }

    private void ReloadContent()
    {
        try
        {
            _world.ReplaceContent(LoadContent());
            BuildObstacles();
            _ground.Encounter = _world.Content.Encounter;
            _ground.QueueRedraw();
            Restart(null);
            _hud.Announce("JSON OK");
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or System.IO.InvalidDataException or ArgumentException)
        {
            GD.PushError(ex.Message);
            _hud.Announce("JSON: erro, veja o console");
        }
    }

    private void SyncViews()
    {
        if (!_views.ContainsKey(0)) AddView(_world.Player, Skins[_skin]);
        foreach (Enemy e in _world.Enemies)
            if (!_views.ContainsKey(e.Id)) AddView(e, e.Def.Id);
        if (_views.Count == _world.Enemies.Count + 1) return;
        HashSet<int> present = _world.Enemies.Select(e => e.Id).Append(0).ToHashSet();
        foreach (int id in _views.Keys.Where(id => !present.Contains(id)).ToList())
        {
            _views[id].QueueFree();
            _views.Remove(id);
        }
    }

    /// <summary>Planta solta seiva, não sangue.</summary>
    private static bool IsPlant(ActorView? view) => view?.Actor is Enemy { Def.Id: "xiquexique" };

    private void AddView(Actor actor, string sheet)
    {
        var view = new ActorView(actor, sheet);
        _views[actor.Id] = view;
        _actors.AddChild(view);
        view.Sync(1, 0);
    }

    private void React(in SimEvent e)
    {
        _audio.React(e);
        Vector2 at = e.Position.ToGodot(), dir = e.Direction.ToGodot();
        ActorView? view = _views.GetValueOrDefault(e.ActorId);
        switch (e.Kind)
        {
            case SimEventKind.Swing:
                _effects.AddSlash(at, dir, e.Attack!, e.ActorId == 0);
                if (e.Attack!.Id is "dash_heavy" or "boi_marrada" or "heavy")
                {
                    _effects.AddRing(at, e.Attack.Range + 8, new Color(0.95f, 0.76f, 0.5f));
                    _camera.Kick(0.25f);
                }
                break;
            case SimEventKind.Hit:
                view?.Flash(_settings.Flash, HitFlash);
                _effects.AddBlood(at, dir, 5 + e.Value / 4, 90 + e.Value * 4, IsPlant(view));
                _effects.AddNumber(at, e.Value, e.Value >= 20);
                _camera.Kick(e.Attack?.Shake ?? 0.06f);
                break;
            case SimEventKind.Kill:
                _effects.AddBlood(at, dir, 18, 210, IsPlant(view));
                if (_settings.Blood > 0 && !IsPlant(view)) _ground.Stain(at, 6, new Color(0.36f, 0.06f, 0.1f, 0.55f * _settings.Blood));
                break;
            case SimEventKind.PlayerHurt or SimEventKind.PlayerDied:
                view?.Flash(_settings.Flash, HurtFlash);
                _hud.HurtFlash(0.32f * _settings.Flash);
                _effects.AddBlood(at, dir, 12, 130);
                _effects.AddNumber(at, e.Value, true, true);
                _camera.Kick(e.Attack?.Shake ?? 0.4f);
                break;
            case SimEventKind.Evaded: _effects.AddRing(at, 26, new Color(0.6f, 0.85f, 0.9f)); break;
            case SimEventKind.Denied: _hud.Deny(); break;
            case SimEventKind.Blocked:
                _effects.AddSpark(at + new Vector2(0, -10), dir);
                _effects.AddRing(at, 16, new Color(1, 0.88f, 0.55f));
                break;
            case SimEventKind.GuardBroken:
                _effects.AddSpark(at + new Vector2(0, -10), dir);
                _effects.AddRing(at, 34, new Color(1, 0.7f, 0.35f));
                _camera.Kick(0.35f);
                break;
            case SimEventKind.Reclaimed: _effects.AddReclaim(at, e.Value); break;
            case SimEventKind.DevourStarted: _effects.AddBlood(at, -dir, 10, 60); break;
            case SimEventKind.Devoured:
                _effects.AddBlood(at, -dir, 24, 120);
                _effects.AddReclaim(_world.Player.Position.ToGodot(), e.Value);
                _effects.AddRing(_world.Player.Position.ToGodot(), 30, new Color(0.9f, 0.15f, 0.2f));
                _camera.Kick(0.3f);
                break;
            case SimEventKind.ShotBroken: _effects.AddSpark(at + new Vector2(0, -8), dir); break;
            case SimEventKind.Dodge: _effects.AddDust(at, -dir, 7); break;
            case SimEventKind.Dash: _effects.AddDust(at, -dir, 14); break;
            case SimEventKind.Spawn:
                _effects.AddDust(at, Vector2.Up, 10);
                if (view?.Actor is Enemy newcomer && _met.Add(newcomer.Def.Id)) _hud.Introduce(newcomer.Def.Id);
                break;
            case SimEventKind.WallSlam:
                _effects.AddRing(at, 24, new Color(0.95f, 0.8f, 0.6f));
                _effects.AddDust(at, dir, 14);
                _camera.Kick(0.3f);
                break;
            case SimEventKind.WaveStarted: _hud.Announce(Tr("WAVE").Replace("%d", e.Value.ToString())); break;
            case SimEventKind.WaveCleared: _hud.Announce(Tr("WAVE_CLEARED")); break;
        }
    }

    private string DebugText()
    {
        if (!_showStats && !_frozen && _slow == 1 && !_world.GodMode) return "";
        Player p = _world.Player;
        string flags = $"{(_frozen ? "[F4 quadro a quadro, F5 sai] " : "")}{(_slow > 1 ? "[câmera lenta] " : "")}{(_world.GodMode ? "[invencível]" : "")}\n";
        return !_showStats ? flags : flags +
            $"FPS {Engine.GetFramesPerSecond()}  sim pior {_worstStepMs:F2} ms  inimigos {_world.AliveEnemies} (+{_world.Director.Remaining})\n" +
            $"{p.State} {p.StateFrame} {p.Attack?.Id} {p.Phase}  buffer {p.Buffered}\n" +
            $"fôlego {p.Stamina:F0}  sede {p.Thirst:F0} ({p.ThirstState.Id})  reclamável {p.Reclaimable:F0}  recuperado {_world.Reclaimed}  devorados {_world.Devours}  tiros {_world.Projectiles.Count}\n" +
            $"combo máx {_world.BestCombo}  dano recebido {_world.DamageTaken}\nF1 caixas  F3 lento  F4 quadro  F5 invencível  F6/F7 inimigos  F11/F12 mais inimigos  F8 recarrega JSON  F9 mata todos  F10 visual";
    }

    /// <summary>Injeta teclas e cliques reais e confere se cada um vira a ação certa na simulação.</summary>
    private async void CheckInput()
    {
        _world.SpawningEnabled = false;
        InputEvent K(Key k) => new InputEventKey { PhysicalKeycode = k, Keycode = k };
        InputEvent M(MouseButton b) => new InputEventMouseButton { ButtonIndex = b, Position = new Vector2(900, 360) };
        InputEvent P(JoyButton b) => new InputEventJoypadButton { ButtonIndex = b };
        (string Name, InputEvent Event, Func<Player, bool> Expected)[] cases =
        [
            ("D", K(Key.D), p => p.Velocity.X > 50), ("W", K(Key.W), p => p.Velocity.Y < -50),
            ("J", K(Key.J), p => p.Attack?.Id == "light_1"), ("K", K(Key.K), p => p.Attack?.Id == "heavy"),
            ("mouse esquerdo", M(MouseButton.Left), p => p.Attack?.Id == "light_1"),
            ("mouse direito", M(MouseButton.Right), p => p.Attack?.Id == "heavy"),
            ("espaço", K(Key.Space), p => p.State == ActorState.Dodging), ("shift", K(Key.Shift), p => p.State == ActorState.Dashing),
            ("controle X", P(JoyButton.X), p => p.Attack?.Id == "light_1"), ("controle A", P(JoyButton.A), p => p.State == ActorState.Dodging),
            ("E", K(Key.E), p => p.State == ActorState.Devouring), ("controle LB", P(JoyButton.LeftShoulder), p => p.State == ActorState.Devouring),
        ];
        int failures = 0;
        foreach ((string name, InputEvent e, Func<Player, bool> expected) in cases)
        {
            Restart(null);
            if (name is "E" or "controle LB")
            {
                Enemy prey = _world.SpawnEnemy("caititu", _world.Player.Position + new System.Numerics.Vector2(26, 0));
                for (int i = 0; i < EnemyBrain.SpawnFrames + 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                prey.Health = 5;
            }
            Send(e, true);
            bool ok = false;
            for (int i = 0; i < 12; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); ok |= expected(_world.Player); }
            Send(e, false);
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            GD.Print($"{(ok ? "ok   " : "FALHA")} {name}");
            if (!ok) failures++;
        }
        foreach ((string name, InputEvent e, bool open) in new[]
            { ("Start pausa", P(JoyButton.Start), true), ("Start retoma", P(JoyButton.Start), false), ("Esc pausa", K(Key.Escape), true), ("controle B retoma", P(JoyButton.B), false) })
        {
            Send(e, true);
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Send(e, false);
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            bool ok = GetTree().Paused == open && _pause.Visible == open;
            GD.Print($"{(ok ? "ok   " : "FALHA")} {name}");
            if (!ok) failures++;
        }
        GetTree().Quit(failures);

        static void Send(InputEvent e, bool down)
        {
            if (e is InputEventKey k) k.Pressed = down;
            else if (e is InputEventMouseButton m) m.Pressed = down;
            else if (e is InputEventJoypadButton j) j.Pressed = down;
            Input.ParseInputEvent((InputEvent)e.Duplicate());
        }
    }

    /// <summary>Injeta toques reais e confere alavanca, botões, dois dedos ao mesmo tempo, pausa e retorno.</summary>
    private async void CheckTouch()
    {
        _world.SpawningEnabled = false;
        TouchInput touch = _touch!;
        await Frames(3);
        int failures = 0;
        Vector2 stick = new(90, touch.Screen.Y - 80);
        Vector2 Corner(float x, float y) => touch.Screen + new Vector2(x, y);

        Touch(0, stick, true);
        Drag(0, stick + new Vector2(60, 0));
        await Frames(10);
        Expect("alavanca anda", _world.Player.Velocity.X > 50 && _world.Player.Attack is null);
        await Tap("leve com a alavanca segurada", Corner(-50, -50), p => p.Attack?.Id == "light_1");
        await Frames(40);
        Expect("alavanca segue depois do golpe", _world.Player.Velocity.X > 50);
        Touch(0, stick, false);
        await Frames(20);
        Expect("soltar para", _world.Player.Velocity.Length() < 1);

        await Tap("pesado", Corner(-118, -38), p => p.Attack?.Id == "heavy");
        await Tap("esquiva", Corner(-104, -101), p => p.State == ActorState.Dodging);
        await Tap("investida", Corner(-40, -121), p => p.State == ActorState.Dashing);
        await Tap("tocar no vazio não golpeia", new Vector2(touch.Screen.X * 0.6f, 90), p => p.Attack is null && p.State == ActorState.Free);

        Restart(null);
        Enemy prey = _world.SpawnEnemy("caititu", _world.Player.Position + new System.Numerics.Vector2(-26, 0));
        await Frames(EnemyBrain.SpawnFrames + 2);
        prey.Health = 5;
        Touch(1, Corner(-169, -84), true);
        bool ate = false;
        for (int i = 0; i < 12; i++) { await Frames(1); ate |= _world.Player.State == ActorState.Devouring; }
        Touch(1, Corner(-169, -84), false);
        Expect("devorar", ate);

        Restart(null);
        _world.SpawnEnemy("caititu", _world.Player.Position + new System.Numerics.Vector2(-40, 0));
        await Frames(EnemyBrain.SpawnFrames + 2);
        Touch(1, Corner(-50, -50), true);
        bool turned = false;
        for (int i = 0; i < 12; i++) { await Frames(1); turned |= _world.Player.Attack is not null && _world.Player.Facing.X < -0.5f; }
        Touch(1, Corner(-50, -50), false);
        Expect("parado, o golpe vira para o inimigo", turned);

        Restart(null);
        await Click(touch.PauseCenter);
        Expect("botão pausa", GetTree().Paused && _pause.Visible);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.Contains("touch-check=")) is { } arg)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(arg.Split('=', 2)[1]);
        }
        await Click(_pause.ResumeCenter);
        Expect("tocar em Continuar retoma", !GetTree().Paused && !_pause.Visible);
        await Frames(20);
        Expect("retomar não dispara golpe", _world.Player.Attack is null);
        GetTree().Root.PropagateNotification((int)NotificationWMGoBackRequest);
        Expect("voltar do Android pausa", GetTree().Paused);
        GetTree().Root.PropagateNotification((int)NotificationWMGoBackRequest);
        Expect("voltar do Android retoma", !GetTree().Paused);
        GetTree().Quit(failures);

        void Expect(string name, bool ok) { GD.Print($"{(ok ? "ok   " : "FALHA")} {name}"); if (!ok) failures++; }
        async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
        // Eventos chegam em pixels da janela, como no aparelho.
        Vector2 Pixels(Vector2 at) => GetViewport().GetScreenTransform() * at;
        void Touch(int finger, Vector2 at, bool down) => Input.ParseInputEvent(new InputEventScreenTouch { Index = finger, Position = Pixels(at), Pressed = down });
        void Drag(int finger, Vector2 at) => Input.ParseInputEvent(new InputEventScreenDrag { Index = finger, Position = Pixels(at) });
        async Task Click(Vector2 at)
        {
            Touch(0, at, true);
            await Frames(6);
            Touch(0, at, false);
            await Frames(6);
        }
        async Task Tap(string name, Vector2 at, Func<Player, bool> expected)
        {
            if (!name.Contains("alavanca")) Restart(null);
            Touch(1, at, true);
            bool ok = false;
            for (int i = 0; i < 12; i++) { await Frames(1); ok |= expected(_world.Player); }
            Touch(1, at, false);
            await Frames(4);
            Expect(name, ok);
        }
    }

    private void Automate()
    {
        _ticks++;
        if (_shots is not null && ShotTicks.Contains(_ticks)) TakeShot($"{_shots}/shot_{_ticks:D4}.png", _ticks == ShotTicks[^1]);
        if (_smokeTicks == 0 || _ticks < _smokeTicks) return;
        GD.Print($"SMOKE OK ticks={_ticks} abates={_world.Kills} onda={_world.Director.WaveIndex + 1} dano={_world.DamageTaken} pior_step={_worstStepMs:F2}ms");
        GetTree().Quit(_world.Kills > 0 ? 0 : 1);
    }

    private async void TakeShot(string path, bool last)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Error error = GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"{path}: {error}, FPS {Engine.GetFramesPerSecond()}");
        if (last) GetTree().Quit();
    }
}
