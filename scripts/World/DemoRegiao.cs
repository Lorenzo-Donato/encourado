using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Demo v1: Bodega, terreiro e caatinga numa cena só. Liga entrada, DemoSession (core/demo) e apresentação.
/// Argumentos após "--": --demo, --demo-check, --demo-touch-check, --demo-smoke=TICKS, --demo-tour=PASTA, --touch, --seed=N, --hour=H.
/// </summary>
public sealed partial class DemoRegiao : Node2D
{
    private const string SavePath = "user://demo_v1.json";
    private static readonly string[] Skins = ["encourado_p1", "encourado_p2", "encourado_p3"];
    private static readonly Dictionary<string, string> Scenes = new()
    {
        ["caititu"] = "enemies/Caititu", ["peba"] = "enemies/TatuPeba", ["carcara"] = "enemies/Carcara",
        ["xiquexique"] = "enemies/XiqueXique", ["boi"] = "enemies/BoiDaSeca", [DemoSession.DummyId] = "BonecoTreino",
    };

    private readonly Dictionary<int, ActorView> _views = [];
    private readonly Dictionary<string, PackedScene> _packed = [];
    private readonly HashSet<string> _met = [];
    private readonly GameSettings _settings = GameSettings.Load();
    private readonly DesktopInput _desktop = new(true);
    private IPlayerInput _input = null!;
    private TouchInput? _touch;
    private DemoSession _session = null!;
    private RegionView _region = null!;
    private RegionGround _ground = null!;
    private PickupsView _pickups = null!;
    private Node2D _actors = null!;
    private CompadreFuloNPC _fulo = null!;
    private EffectsView _effects = null!;
    private TelegraphView _telegraphs = null!;
    private DebugView _debugView = null!;
    private CameraRig _camera = null!;
    private CombatFeedback _feedback = null!;
    private DayNightCycle _sky = null!;
    private ImpactFrameOverlay _impact = null!;
    private HudDesktopMobile _hud = null!;
    private DialogueCordelBox _dialogue = null!;
    private BodegaUpgradeShopUI _shop = null!;
    private PauseMenu _pause = null!;
    private AudioDirector _audio = null!;
    private MusicDirector _music = null!;
    private readonly List<Vector3> _lights = [];
    private int _skin, _slow = 1, _slowCounter, _smoke, _ticks, _holdInput;
    private bool _frozen, _stepOnce, _showStats, _dev, _saves = true;
    private double _worstStepMs;

    private CombatWorld World => _session.World;

    public override void _Ready()
    {
        TranslationServer.SetLocale(_settings.Language);
        Dictionary<string, string> args = OS.GetCmdlineUserArgs().Select(a => a.TrimStart('-').Split('=', 2))
            .GroupBy(a => a[0]).ToDictionary(g => g.Key, g => g.Last().ElementAtOrDefault(1) ?? "");
        int seed = args.TryGetValue("seed", out string? s) ? s.ToInt() : (int)(GD.Randi() & 0x7fffffff);
        _smoke = args.TryGetValue("demo-smoke", out string? t) ? Math.Max(1, t.ToInt()) : 0;
        _dev = OS.IsDebugBuild() || args.ContainsKey("dev");
        // Teste automático nunca lê nem grava o progresso de quem joga.
        _saves = !args.Keys.Any(a => a is "demo-check" or "demo-touch-check" or "demo-smoke" or "demo-tour" or "demo-film");
        if (TouchInput.Enabled)
        {
            GetWindow().ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
            _touch = new TouchInput { Fallback = _desktop, Pause = () => _pause.Toggle(), Demo = true };
        }
        _input = _smoke > 0 ? new BotInput(seed) : _touch ?? (IPlayerInput)_desktop;

        _session = new DemoSession(LoadContent(), seed);
        if (_saves && Godot.FileAccess.FileExists(SavePath) && DemoSave.FromJson(Godot.FileAccess.GetFileAsString(SavePath)) is { } save) _session.Import(save);
        BuildScene();
        if (args.TryGetValue("hour", out string? hour)) _session.DebugJump(Mathf.PosMod(hour.ToInt() - _session.HourOfDay, 24));
        _sky.Show(_session.Hour.Palette, true);
        if (_smoke > 0)
        {
            _session.DebugSkip();
            _session.FreeUpgrades = true;
        }
        if (args.ContainsKey("demo-check") || args.ContainsKey("demo-touch-check")) Check(args.ContainsKey("demo-touch-check"));
        if (args.TryGetValue("demo-tour", out string? folder)) Tour(folder);
        if (args.ContainsKey("demo-film")) Film();
    }

    private static DemoContent LoadContent()
    {
        static string Read(string path) => Godot.FileAccess.GetFileAsString("res://data/" + path);
        return DemoContent.Parse(Read("tuning/demo_combat_tuning.json"), Read("world/demo_regiao.json"),
            Read("tuning/demo_upgrades_economy.json"), Read("tuning/dialogue_tutorial_pt_en.json"));
    }

    private void BuildScene()
    {
        _ground = GetNode<RegionGround>("Chao");
        _pickups = GetNode<PickupsView>("Achados");
        _actors = GetNode<Node2D>("Atores");
        _fulo = GetNode<CompadreFuloNPC>("Atores/Fulo");
        _sky = GetNode<DayNightCycle>("Relogio");
        _impact = GetNode<ImpactFrameOverlay>("QuadroDeImpacto");
        _hud = GetNode<HudDesktopMobile>("Interface");
        _dialogue = GetNode<DialogueCordelBox>("Dialogo");
        _shop = GetNode<BodegaUpgradeShopUI>("Balcao");

        _pickups.World = World;
        _hud.Session = _session;
        _impact.Settings = _fulo.Settings = _settings;
        _impact.MinGapMs = World.Rules!.ImpactFrames.MinGapMs;
        AddChild(_telegraphs = new TelegraphView { World = World });
        AddChild(_effects = new EffectsView { Settings = _settings, Ground = _ground, World = World });
        AddChild(_debugView = new DebugView { World = World });
        AddChild(_camera = new CameraRig { Settings = _settings });
        AddChild(_audio = new AudioDirector { Settings = _settings, Percussion = false });
        AddChild(_music = new MusicDirector
        {
            Settings = _settings, Guitar = _fulo.Guitar, InHub = World.InSafeZone(World.Player.Position),
            Talking = () => _dialogue.IsOpen, Impact = () => _impact.Visible,
        });
        AddChild(_pause = new PauseMenu
        {
            Settings = _settings, NextSkin = NextSkin, RestartKey = "RESTART_DEMO", Restart = Erase,
            ToTitle = () => { Save(); GetTree().ChangeSceneToFile("res://chapters/title/title.tscn"); },
        });
        if (_touch is not null) AddChild(_touch);
        _feedback = new CombatFeedback(_settings, _effects, _ground, _camera, World);
        foreach (string id in Scenes.Keys.Where(k => k != DemoSession.DummyId)) SpriteSheet.Get(id);
        BuildRegion();
        SyncViews();
        _camera.Snap(World.Player.Position.ToGodot());
    }

    private void BuildRegion()
    {
        RegionDef region = _session.Data.Region;
        _region?.Clear();
        _ground.Bind(region);
        _region = new RegionView(_actors, region);
        _region.SetGate(_session.GateOpen);
        _fulo.Position = region.Fulo.Vector.ToGodot();
    }

    public override void _ExitTree()
    {
        SpriteSheet.Unload();
        StripSheet.Unload();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_frozen && !_stepOnce) return;
        if (!_stepOnce && ++_slowCounter < _slow) return;
        _slowCounter = 0;
        _stepOnce = false;

        InputFrame input = _input.Read(World, GetGlobalMousePosition());
        // O toque que fechou a conversa não vira golpe.
        if (_holdInput > 0) { _holdInput--; input = InputFrame.Empty; }
        if (input.Pressed == ActionKind.Devour && _session.Talk() is { } scene) { Converse(scene); return; }

        ulong started = Time.GetTicksUsec();
        _session.Step(input);
        _worstStepMs = Math.Max(_worstStepMs * 0.99, (Time.GetTicksUsec() - started) / 1000.0);
        SyncViews();
        foreach (SimEvent e in World.Events) React(e);
        if (_smoke > 0) Smoke();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        float alpha = _slow == 1 && !_frozen ? (float)Engine.GetPhysicsInterpolationFraction() : 1;
        Player player = World.Player;
        Enemy? prey = World.FindDevourable();
        foreach (ActorView v in _views.Values)
        {
            v.Devourable = v.Actor == prey;
            v.Covering = v.Actor is Enemy { Alive: true, Def.Immortal: false } && Hides(v);
            v.Sync(alpha, dt);
        }
        Vector2 at = player.PreviousPosition.ToGodot().Lerp(player.Position.ToGodot(), alpha);
        _region.Fade(at, dt);
        _effects.Advance(_frozen ? 0 : dt / _slow);
        _telegraphs.QueueRedraw();
        _pickups.QueueRedraw();
        if (_debugView.Visible) _debugView.QueueRedraw();

        Vector2 look = _input == _desktop && _desktop.MouseAim ? (GetGlobalMousePosition() - at) / 160 : player.Velocity.ToGodot() / 150;
        _camera.Follow(at, look, new Rect2(0, 0, World.Arena.W, World.Arena.H), dt);
        Light(at, dt);

        string? scene = _session.Talk();
        string? context = prey is not null ? "PROMPT_EXECUTE" : scene is null ? null : _session.NearFulo ? "PROMPT_TALK" : "PROMPT_COUNTER";
        if (_touch is not null)
        {
            _touch.Context = context;
            _hud.Fit(_touch.Screen, _touch.InsetLeft, _touch.InsetRight);
        }
        _hud.Prompt = context;
        _hud.Sync(dt, DebugText());
        _fulo.Calling = _session.Stage is DemoStage.Intro or DemoStage.Mission || _session.MissionReady || _session.CanAffordSomething && _session.Stage == DemoStage.Hunt;
        // A camada pesada segue os bichos: entra à 0h e sai às 6h, ou enquanto durar o Frenesi.
        (_music.InHub, _music.Midnight, _music.Frenzy) = (World.InSafeZone(player.Position), _session.Hour.Zombies, player.Frenzy);
    }

    private void Light(Vector2 lu, float dt)
    {
        _sky.Show(_session.Hour.Palette, false);
        _lights.Clear();
        _lights.AddRange(_region.Lamps);
        foreach (FireZone f in World.Fires) _lights.Add(new Vector3(f.Position.X, f.Position.Y - 6, f.Radius * 1.9f));
        // Brasa do cigarro: um palmo de luz para não perder o Lu no breu.
        _lights.Add(new Vector3(lu.X, lu.Y - 18, 40));
        Vector2 size = GetViewportRect().Size;
        _sky.Advance(dt, _camera.GetScreenCenterPosition() - size / 2, size, _lights);
    }

    private bool Hides(ActorView v)
    {
        Vector2 d = v.Position - World.Player.Position.ToGodot();
        return d.Y > 1 && d.Y < v.Height * 0.85f && Mathf.Abs(d.X) < 20 + v.Actor.Radius;
    }

    // ---- Conversa, balcão e progresso

    private void Converse(string scene)
    {
        // A mercadoria vem antes da conversa fiada: só o balcão pula direto para a loja.
        if (scene == "balcao") { _session.Finish(scene); OpenShop(); return; }
        _hud.ClearCaptions();
        _dialogue.Open(_session.Data.Dialogue, scene, action =>
        {
            _holdInput = 6;
            int seen = World.Events.Count;
            bool shop = _session.Finish(scene, action);
            foreach (SimEvent e in World.Events.Skip(seen).ToArray()) React(e);
            if (shop) OpenShop();
            Save();
        });
    }

    private void OpenShop() => _shop.Open(_session, () =>
    {
        _holdInput = 6;
        Save();
        // Comprou a última melhoria: o Compadre Fulô encerra a missão na hora.
        if (_session.MissionReady) Converse("missao_fim");
    });

    private void Save()
    {
        if (!_saves) return;
        using Godot.FileAccess? file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Write);
        if (file is null) GD.PushWarning($"Não foi possível salvar o progresso: {Godot.FileAccess.GetOpenError()}");
        else file.StoreString(_session.Export().ToJson());
    }

    private void Erase()
    {
        if (_saves && Godot.FileAccess.FileExists(SavePath)) DirAccess.RemoveAbsolute(SavePath);
        GetTree().ReloadCurrentScene();
    }

    // ---- Atores e eventos

    private void SyncViews()
    {
        if (!_views.ContainsKey(0)) AddView(World.Player, "LuPlayer");
        foreach (Enemy e in World.Enemies)
            if (!_views.ContainsKey(e.Id)) AddView(e, Scenes[e.Def.Id]);
        if (_views.Count == World.Enemies.Count + 1) return;
        HashSet<int> present = World.Enemies.Select(e => e.Id).Append(0).ToHashSet();
        foreach (int id in _views.Keys.Where(id => !present.Contains(id)).ToList())
        {
            _views[id].QueueFree();
            _views.Remove(id);
        }
    }

    private void AddView(Actor actor, string scene)
    {
        if (!_packed.TryGetValue(scene, out PackedScene? packed)) _packed[scene] = packed = GD.Load<PackedScene>($"res://scenes/entities/{scene}.tscn");
        ActorView view = packed.Instantiate<ActorView>().Bind(actor);
        _views[actor.Id] = view;
        _actors.AddChild(view);
        view.Sync(1, 0);
    }

    private void React(in SimEvent e)
    {
        // Bando que nasce longe não precisa de poeira nem de som.
        bool far = e.ActorId != 0 && e.Position.ToGodot().DistanceTo(World.Player.Position.ToGodot()) > 460;
        if (!far)
        {
            _audio.React(e);
            _feedback.React(e, _views.GetValueOrDefault(e.ActorId));
            _impact.React(e);
        }
        switch (e.Kind)
        {
            case SimEventKind.PlayerHurt or SimEventKind.PlayerDied: _hud.HurtFlash(0.32f * _settings.Flash); break;
            case SimEventKind.Denied or SimEventKind.ItemRefused: _hud.Deny(); break;
            case SimEventKind.Telegraph when _views.GetValueOrDefault(e.ActorId)?.Actor is Enemy { Def.Immortal: false } beast && _met.Add(beast.Def.Id):
                _hud.Say(Tr("ENEMY_" + beast.Def.Id.ToUpperInvariant()));
                break;
            case SimEventKind.Caption: Caption(e.Tag!); break;
            case SimEventKind.GateOpened: _hud.ClearCaptions(); _region.SetGate(true); break;
            case SimEventKind.HourChanged: _hud.Announce($"{e.Value:00}h"); break;
            case SimEventKind.FrenzyStarted: _hud.Announce(Tr("THIRST_FRENESI")); break;
            case SimEventKind.Teleported or SimEventKind.Respawned:
                _effects.Clear();
                _camera.Snap(World.Player.Position.ToGodot());
                Save();
                break;
        }
    }

    private void Caption(string id)
    {
        CaptionDef c = _session.Data.Dialogue.Captions[id];
        bool english = _settings.Language == "en";
        string text = english ? c.En : c.Pt;
        if (TouchInput.Enabled) text = (english ? c.EnTouch : c.PtTouch) ?? text;
        _hud.Say(text, id.StartsWith("licao") || id.StartsWith("sem_"));
    }

    // ---- Teclas, pausa e modo dev

    public override void _UnhandledInput(InputEvent e)
    {
        _desktop.Observe(e);
        if (e.IsActionPressed("pause")) { _pause.Toggle(); return; }
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.F8 && _dev) { Reload(); return; }
        if (!_dev) return;
        switch (key.Keycode)
        {
            case Key.F1: _debugView.Visible = !_debugView.Visible; break;
            case Key.F2: _showStats = !_showStats; break;
            case Key.F3: _slow = _slow == 1 ? 4 : 1; break;
            case Key.F4: if (_frozen) _stepOnce = true; else _frozen = true; break;
            case Key.F5: if (_frozen) _frozen = false; else World.GodMode = !World.GodMode; break;
            case Key.F6: _session.DebugJump(3); break;
            case Key.F7: _session.DebugCoins(50); break;
            case Key.F9: _session.DebugKill(); break;
            case Key.F10: NextSkin(); break;
            case Key.F11: _session.DebugSkip(); _region.SetGate(true); break;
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
        if (!IsNodeReady()) return;
        if (what is (int)NotificationApplicationPaused or (int)NotificationWMCloseRequest) Save();
        if (what != NotificationWMGoBackRequest && what != NotificationApplicationPaused) return;
        // Voltar do Android fecha a conversa ou o balcão antes de pausar.
        if (_dialogue.IsOpen || _shop.IsOpen)
        {
            if (what != NotificationWMGoBackRequest) return;
            if (_shop.IsOpen) _shop.Close(); else _dialogue.Close("voltar");
            return;
        }
        if (what == NotificationWMGoBackRequest || !_pause.Visible) _pause.Toggle();
    }

    /// <summary>F8: relê os JSON de data/ sem tirar o jogador da luta. Arquivo com erro não troca nada.</summary>
    private bool Reload()
    {
        try
        {
            MusicTuning music = MusicTuning.Load();
            _session.Reload(LoadContent());
            _music.Tuning = music;
            BuildRegion();
            _impact.MinGapMs = World.Rules!.ImpactFrames.MinGapMs;
            _hud.Announce("JSON OK");
            return true;
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidDataException or ArgumentException)
        {
            GD.PushError(ex.Message);
            _hud.Announce("JSON: erro, veja o console");
            return false;
        }
    }

    private string DebugText()
    {
        if (!_showStats && !_frozen && _slow == 1 && !World.GodMode) return "";
        Player p = World.Player;
        string flags = $"{(_frozen ? "[F4 quadro a quadro, F5 sai] " : "")}{(_slow > 1 ? "[câmera lenta] " : "")}{(World.GodMode ? "[invencível]" : "")}\n";
        return !_showStats ? flags : flags +
            $"FPS {Engine.GetFramesPerSecond()}  sim pior {_worstStepMs:F2} ms  bichos {World.AliveEnemies}\n" +
            $"{p.State} {p.StateFrame} {p.Attack?.Id} {p.Phase}  buffer {p.Buffered}  leves seguidos {p.LightStreak}\n" +
            $"estamina {p.Stamina:F0}  sede {p.Thirst:F0}  escudo {p.Shield:F0}  mortes {_session.Wear}\n" +
            "F1 caixas  F3 lento  F4 quadro  F5 invencível  F6 +3h  F7 +50 moedas  F8 recarrega JSON  F9 mata todos  F10 visual  F11 pula treino";
    }

    /// <summary>Um robô anda de bando em bando, morre e volta. Falha se nada acontecer.</summary>
    private void Smoke()
    {
        _ticks++;
        if (_ticks % 600 == 120 && World.Player.Alive)
        {
            CampDef c = _session.Data.Region.Camps[_ticks / 600 % _session.Data.Region.Camps.Count];
            World.Player.Position = World.Player.PreviousPosition = new System.Numerics.Vector2(c.X, c.Y);
        }
        if (_ticks % 700 == 0) foreach (UpgradeDef u in _session.Data.Economy.Upgrades) _session.Buy(u);
        if (_ticks < _smoke) return;
        GD.Print($"DEMO SMOKE OK ticks={_ticks} abates={World.Kills} moedas={_session.Coins} hora={_session.HourOfDay:F1} mortes={_session.Wear} quadros={_impact.Shown} pior_step={_worstStepMs:F2}ms nos={GetTree().GetNodeCount()}");
        GetTree().Quit(World.Kills > 5 && _session.Coins > 0 ? 0 : 1);
    }
}
