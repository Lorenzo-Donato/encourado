using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Arena experimental da Milestone 1. Liga entrada, simulação e apresentação.
/// Argumentos após "--": --bot, --smoke=TICKS, --shots=PASTA, --seed=N, --wave=N, --input-check.
/// </summary>
public sealed partial class Sandbox : Node2D
{
    private const string CombatPath = "res://content/combat/combat.json";
    private const string EncounterPath = "res://content/encounters/sandbox.json";
    private static readonly Color HitFlash = new(1, 0.95f, 0.85f), HurtFlash = new(1, 0.25f, 0.2f);
    private static readonly int[] ShotTicks = [90, 260, 420, 640, 900, 1300];

    private readonly Dictionary<int, ActorView> _views = [];
    private readonly GameSettings _settings = GameSettings.Load();
    private readonly DesktopInput _desktop = new();
    private IPlayerInput _input = null!;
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
    private int _slow = 1, _slowCounter, _deadTicks, _smokeTicks, _ticks;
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
        bool automated = _smokeTicks > 0 || _shots is not null;
        _input = automated || args.ContainsKey("bot") ? new BotInput(seed) : _desktop;

        _world = new CombatWorld(LoadContent(), seed);
        if (args.TryGetValue("wave", out string? wave)) _world.RestartWave(wave.ToInt() - 1);
        BuildScene();
        if (args.ContainsKey("input-check")) CheckInput();
    }

    private static CombatContent LoadContent() =>
        CombatContent.Parse(Godot.FileAccess.GetFileAsString(CombatPath), Godot.FileAccess.GetFileAsString(EncounterPath));

    private void BuildScene()
    {
        _ground = new GroundView { Encounter = _world.Content.Encounter };
        AddChild(_ground);
        AddChild(_telegraphs = new TelegraphView { World = _world });
        AddChild(_actors = new Node2D { YSortEnabled = true });
        foreach (ObstacleDef o in _world.Content.Encounter.Obstacles)
        {
            var texture = GD.Load<Texture2D>($"res://assets/tiles/{o.Kind}.png");
            _actors.AddChild(new Sprite2D
            {
                Texture = texture, Position = new Vector2(o.X + o.W / 2, o.Y + o.H),
                Offset = new Vector2(0, -texture.GetHeight() / 2f + 3),
            });
        }
        AddChild(_effects = new EffectsView { Settings = _settings, Ground = _ground });
        AddChild(_debugView = new DebugView { World = _world });
        AddChild(_camera = new CameraRig { Settings = _settings });
        AddChild(_hud = new Hud());
        AddChild(_audio = new AudioDirector { Settings = _settings });
        AddChild(_pause = new PauseMenu { Settings = _settings, Restart = () => Restart(0) });
        _camera.Snap(_world.Player.Position.ToGodot());
    }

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
        foreach (SimEvent e in _world.Events) React(e);
        SyncViews();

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
        foreach (ActorView v in _views.Values) v.Sync(alpha, dt);
        _effects.Advance(_frozen ? 0 : dt / _slow);
        _telegraphs.QueueRedraw();
        if (_debugView.Visible) _debugView.QueueRedraw();

        Player player = _world.Player;
        Vector2 at = player.PreviousPosition.ToGodot().Lerp(player.Position.ToGodot(), alpha);
        Vector2 look = _input == _desktop && _desktop.MouseAim ? (GetGlobalMousePosition() - at) / 160 : player.Velocity.ToGodot() / 150;
        _camera.Follow(at, look, new Rect2(0, 0, _world.Arena.W, _world.Arena.H), dt);
        _hud.Sync(_world, dt, DebugText());
        _audio.UpdateMusic(_world.Director.Fighting && player.Alive, dt);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        _desktop.Observe(e);
        if (e.IsActionPressed("pause")) { _pause.Toggle(); return; }
        if (e.IsActionPressed("restart")) { Restart(null); return; }
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        switch (key.Keycode)
        {
            case Key.F1: _debugView.Visible = !_debugView.Visible; break;
            case Key.F2: _showStats = !_showStats; break;
            case Key.F3: _slow = _slow == 1 ? 4 : 1; break;
            case Key.F4: if (_frozen) _stepOnce = true; else _frozen = true; break;
            case Key.F5: if (_frozen) _frozen = false; else _world.GodMode = !_world.GodMode; break;
            case Key.F6: _world.SpawnEnemy("esfomeado"); break;
            case Key.F7: _world.SpawnEnemy("ossada"); break;
            case Key.F8: ReloadContent(); break;
            case Key.F9: _world.KillAllEnemies(); break;
        }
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
        if (!_views.ContainsKey(0)) AddView(_world.Player, "encourado");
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
                if (e.Attack!.Id is "dash_heavy" or "ossada_slam")
                {
                    _effects.AddRing(at, e.Attack.Range + 8, new Color(0.95f, 0.76f, 0.5f));
                    _camera.Kick(0.25f);
                }
                break;
            case SimEventKind.Hit:
                view?.Flash(_settings.Flash, HitFlash);
                _effects.AddBlood(at, dir, 5 + e.Value / 4, 90 + e.Value * 4);
                _effects.AddNumber(at, e.Value, e.Value >= 20);
                _camera.Kick(e.Attack?.Shake ?? 0.06f);
                break;
            case SimEventKind.Kill:
                _effects.AddBlood(at, dir, 18, 210);
                if (_settings.Blood > 0) _ground.Stain(at, 6, new Color(0.36f, 0.06f, 0.1f, 0.55f * _settings.Blood));
                break;
            case SimEventKind.PlayerHurt or SimEventKind.PlayerDied:
                view?.Flash(_settings.Flash, HurtFlash);
                _hud.HurtFlash(0.32f * _settings.Flash);
                _effects.AddBlood(at, dir, 12, 130);
                _effects.AddNumber(at, e.Value, true, true);
                _camera.Kick(e.Attack?.Shake ?? 0.4f);
                break;
            case SimEventKind.Evaded: _effects.AddRing(at, 26, new Color(0.6f, 0.85f, 0.9f)); break;
            case SimEventKind.Dodge: _effects.AddDust(at, -dir, 7); break;
            case SimEventKind.Dash: _effects.AddDust(at, -dir, 14); break;
            case SimEventKind.Spawn: _effects.AddDust(at, Vector2.Up, 10); break;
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
            $"combo máx {_world.BestCombo}  dano recebido {_world.DamageTaken}\nF1 caixas  F3 lento  F4 quadro  F5 invencível  F6/F7 inimigos  F8 recarrega JSON  F9 mata todos";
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
        ];
        int failures = 0;
        foreach ((string name, InputEvent e, Func<Player, bool> expected) in cases)
        {
            Restart(null);
            Send(e, true);
            bool ok = false;
            for (int i = 0; i < 12; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); ok |= expected(_world.Player); }
            Send(e, false);
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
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
