using Encourado.Core;
using Godot;
using Num = System.Numerics;

namespace Encourado.Game;

/// <summary>Conferência automática da demo: teclas, controle e toque de verdade, conversa, balcão, relógio e capturas.</summary>
public sealed partial class DemoRegiao
{
    private int _failures;

    private void Expect(string name, bool ok)
    {
        GD.Print($"{(ok ? "ok   " : "FALHA")} {name}");
        if (!ok) _failures++;
    }

    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    private async Task Seconds(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    private static InputEvent K(Key k) => new InputEventKey { PhysicalKeycode = k, Keycode = k };
    private static InputEvent P(JoyButton b) => new InputEventJoypadButton { ButtonIndex = b };

    private static void Send(InputEvent e, bool down)
    {
        if (e is InputEventKey k) k.Pressed = down;
        else if (e is InputEventMouseButton m) m.Pressed = down;
        else if (e is InputEventJoypadButton j) j.Pressed = down;
        Input.ParseInputEvent((InputEvent)e.Duplicate());
    }

    private async Task Press(InputEvent e, int frames = 4)
    {
        Send(e, true);
        await Frames(frames);
        Send(e, false);
        await Frames(4);
    }

    /// <summary>Lu inteiro, no meio do terreiro, sem nada em andamento.</summary>
    private async Task Place(float x = 640, float y = 480)
    {
        World.Player.Arrive(new Num.Vector2(x, y), ArrivalKind.None, 1);
        (_session.Satchel.Goles, _session.Satchel.Garrafas, _session.Satchel.Cachimbo, _session.Satchel.Pembas) = (2, 2, 2, 1);
        await Frames(4);
    }

    private async void Check(bool touch)
    {
        await Seconds(1.6);
        Expect("Lu remontado no Ponto Riscado", World.Player.State == ActorState.Free && World.InSafeZone(World.Player.Position));
        if (touch) await CheckTouch(); else await CheckKeys();
        await CheckTalk(touch);
        await CheckWorld();
        await CheckMusic();
        GD.Print(_failures == 0 ? "DEMO CHECK OK" : $"DEMO CHECK: {_failures} falha(s)");
        GetTree().Quit(_failures);
    }

    private async Task CheckKeys()
    {
        InputEvent M(MouseButton b) => new InputEventMouseButton { ButtonIndex = b, Position = new Vector2(900, 360) };
        (string, InputEvent, Func<Player, bool>)[] cases =
        [
            ("D anda", K(Key.D), p => p.Velocity.X > 50),
            ("J peixeira", K(Key.J), p => p.Attack?.Id == "peixeira_1"), ("mouse esquerdo peixeira", M(MouseButton.Left), p => p.Attack?.Id == "peixeira_1"),
            ("K facão", K(Key.K), p => p.Attack?.Id == "facao"), ("mouse direito facão", M(MouseButton.Right), p => p.Attack?.Id == "facao"),
            ("L chicote", K(Key.L), p => p.Attack?.Id == "chicote"), ("Q apara", K(Key.Q), p => p.State == ActorState.Parrying), ("Shift apara", K(Key.Shift), p => p.State == ActorState.Parrying),
            ("Espaço esquiva", K(Key.Space), p => p.State == ActorState.Dodging), ("Espaço segurado investe", K(Key.Space), p => p.State == ActorState.Dashing),
            ("2 garrafa", K(Key.Key2), p => p.State == ActorState.UsingItem && p.ItemSlot == 1), ("3 segurado canaliza escudo", K(Key.Key3), p => p.Shield > 8),
            ("controle X", P(JoyButton.X), p => p.Attack?.Id == "peixeira_1"), ("controle B chicote", P(JoyButton.B), p => p.Attack?.Id == "chicote"),
            ("controle RB apara", P(JoyButton.RightShoulder), p => p.State == ActorState.Parrying), ("direcional do controle usa item", P(JoyButton.DpadRight), p => p.State == ActorState.UsingItem),
        ];
        foreach ((string name, InputEvent e, Func<Player, bool> expected) in cases)
        {
            await Place();
            Send(e, true);
            bool ok = false;
            for (int i = 0; i < 45; i++) { await Frames(1); ok |= expected(World.Player); }
            Send(e, false);
            await Frames(6);
            Expect(name, ok);
        }
        await Place();
        World.Player.Health = 40;
        await Press(K(Key.Key1));
        await Frames(40);
        Expect("1 cachaça cura", World.Player.Health == 80);
        Send(K(Key.Alt), true);
        Send(K(Key.A), true);
        await Frames(12);
        Expect("Alt pisa leve", World.Player.Walking);
        Send(K(Key.Alt), false);
        Send(K(Key.A), false);
        foreach ((string name, InputEvent e, bool open) in new[] { ("Esc pausa", K(Key.Escape), true), ("controle B retoma", P(JoyButton.B), false) })
        {
            Send(e, true);
            await Seconds(0.08);
            Send(e, false);
            await Seconds(0.08);
            Expect(name, GetTree().Paused == open);
        }
    }

    private async Task CheckTouch()
    {
        TouchInput t = _touch!;
        Vector2 Pixels(Vector2 at) => GetViewport().GetScreenTransform() * at;
        void Touch(int finger, Vector2 at, bool down) => Input.ParseInputEvent(new InputEventScreenTouch { Index = finger, Position = Pixels(at), Pressed = down });
        async Task Hold(string name, ActionKind kind, int frames, Func<Player, bool> expected, bool keep = false)
        {
            if (!keep) await Place();
            Vector2 at = t.CenterOf(kind);
            Touch(1, at, true);
            bool ok = false;
            for (int i = 0; i < frames; i++) { await Frames(1); ok |= expected(World.Player); }
            Touch(1, at, false);
            await Frames(6);
            Expect(name, ok);
        }
        await Hold("toque Peixeira", ActionKind.Light, 10, p => p.Attack?.Id == "peixeira_1");
        await Hold("toque Facão", ActionKind.Heavy, 10, p => p.Attack?.Id == "facao");
        await Hold("toque Chicote", ActionKind.Whip, 10, p => p.Attack?.Id == "chicote");
        await Hold("toque Aparar", ActionKind.Parry, 10, p => p.State == ActorState.Parrying);
        await Hold("toque rápido em Esquiva não corre", ActionKind.Dodge, 5, p => p.State == ActorState.Dodging);
        await Hold("Esquiva segurada investe", ActionKind.Dodge, 45, p => p.State == ActorState.Dashing);
        await Hold("fumo segurado canaliza", ActionKind.Item3, 60, p => p.Shield > 12);
        await Hold("toque na garrafa", ActionKind.Item2, 10, p => p.State == ActorState.UsingItem);
        await Place();
        Expect("botão contextual escondido longe de tudo", t.Context is null);
        Vector2 stick = new(90, t.Screen.Y - 80);
        Touch(0, stick, true);
        Input.ParseInputEvent(new InputEventScreenDrag { Index = 0, Position = Pixels(stick + new Vector2(-60, 0)) });
        await Frames(10);
        Expect("alavanca anda", World.Player.Velocity.X < -50 && !World.Player.Walking);
        Input.ParseInputEvent(new InputEventScreenDrag { Index = 0, Position = Pixels(stick + new Vector2(-18, 0)) });
        await Frames(10);
        Expect("alavanca pouco inclinada pisa leve", World.Player.Walking);
        await Hold("golpe com a alavanca segurada", ActionKind.Light, 8, p => p.Attack is not null, true);
        Touch(0, stick, false);
        Vector2[] centers = [.. Enum.GetValues<ActionKind>().Where(k => k is ActionKind.Light or ActionKind.Heavy or ActionKind.Whip or ActionKind.Dodge or ActionKind.Parry or ActionKind.Devour).Select(t.CenterOf)];
        Expect("botões não se encostam", centers.All(a => centers.All(b => a == b || a.DistanceTo(b) > 46)));
    }

    private async Task CheckTalk(bool touch)
    {
        Num.Vector2 fulo = _session.Data.Region.Fulo.Vector;
        await Place(fulo.X - 10, fulo.Y + 30);
        await Seconds(0.1);
        Expect("perto do Fulô aparece Conversar", _hud.Prompt == "PROMPT_TALK");
        if (touch)
        {
            Vector2 at = GetViewport().GetScreenTransform() * _touch!.CenterOf(ActionKind.Devour);
            foreach (bool down in new[] { true, false }) { Input.ParseInputEvent(new InputEventScreenTouch { Index = 1, Position = at, Pressed = down }); await Seconds(0.1); }
        }
        else await Press(K(Key.E));
        Expect("conversa abre e o jogo para", _dialogue.IsOpen && GetTree().Paused && _dialogue.SceneId == "intro");
        for (int i = 0; i < 12 && _dialogue.IsOpen; i++)
        {
            if (touch)
            {
                foreach (bool down in new[] { true, false }) { Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = new Vector2(600, 300), Pressed = down }); await Seconds(0.06); }
            }
            else foreach (bool down in new[] { true, false }) { Send(K(Key.Enter), down); await Seconds(0.06); }
        }
        await Frames(10);
        Expect("conversa termina e começa o treino", !GetTree().Paused && _session.Stage == DemoStage.Training && World.Player.Attack is null);
        await Seconds(0.1);
        Expect("a lição aparece na legenda", _hud.CaptionText != "");
    }

    private async Task CheckWorld()
    {
        _session.DebugSkip();
        foreach (SimEvent e in World.Events.ToArray()) React(e);
        Expect("porteira abre", _session.GateOpen);
        await Place(_session.Data.Region.Balcao.X, _session.Data.Region.Balcao.Y);
        _session.DebugCoins(20);
        Converse("balcao");
        await Seconds(0.1);
        Expect("balcão abre", _shop.IsOpen && GetTree().Paused);
        Send(K(Key.Enter), true);
        await Seconds(0.06);
        Send(K(Key.Enter), false);
        await Seconds(0.06);
        Expect("comprar no balcão", _session.LevelsOwned == 1 && _session.Coins == 5);
        _shop.Close();
        await Frames(10);
        Expect("fechar o balcão retoma", !GetTree().Paused);

        float health = World.Player.Health;
        Expect("F8 recarrega sem reiniciar", Reload() && World.Player.Health == health && _session.LevelsOwned == 1);
        foreach ((int hour, string palette, bool zombies) in new[] { (18, "entardecer", false), (21, "noite", false), (0, "noite", true), (3, "noite", true), (6, "dia", false) })
        {
            _session.DebugJump(Mathf.PosMod(hour + 0.1f - _session.HourOfDay, 24));
            await Frames(2);
            Expect($"{hour:00}h paleta {palette}{(zombies ? ", zumbis" : "")}", _session.Hour.Palette == palette && World.Enemies.Where(e => !e.Def.Immortal).All(e => e.Zombie == zombies));
        }
        int frames = _impact.Shown;
        _impact.Play("parry_perfeito");
        Expect("quadro de impacto aparece", _impact.Visible && _impact.Shown == frames + 1);
        await Seconds(0.4);
        Expect("e some", !_impact.Visible);

        await Place();
        _session.DebugCoins(16);
        float clock = _session.Clock;
        int coins = _session.Coins;
        World.Player.Position = new Num.Vector2(496, 760);
        World.GodMode = true;
        await Press(K(Key.Key4));
        for (int i = 0; i < 200 && World.Player.Arrival == ArrivalKind.None; i++) await Frames(1);
        Expect("pemba e fumo levam ao terreiro com tudo", World.Player.Arrival == ArrivalKind.Smoke && _session.Coins == coins && _session.Clock - clock is > 3 and < 3.2f);
        World.GodMode = false;
    }

    private async Task CheckMusic()
    {
        World.GodMode = true;
        _session.DebugJump(Mathf.PosMod(9 - _session.HourOfDay, 24));
        await Place();
        await Seconds(2.2);
        Expect("Bodega toca só a base", _music.HubPlaying && !_music.CaatingaPlaying && _music.ZoneMix == 0);
        await Place(496, 760);
        await Seconds(0.6);
        Expect("porteira cruza as duas músicas", _music.HubPlaying && _music.CaatingaPlaying && _music.ZoneMix is > 0.1f and < 0.9f);
        await Seconds(1.6);
        Expect("caatinga de dia, sem a camada da noite", !_music.HubPlaying && _music.ZoneMix == 1 && _music.NightMix == 0);
        _session.DebugJump(12.5f);
        await Seconds(0.5);
        Expect("21h segue com a música do dia", _session.Hour.Hour == 21 && _music.NightMix == 0);
        _session.DebugJump(3);
        await Seconds(3.4);
        Expect("0h abre a camada da noite", _music.NightMix == 1);
        Converse("caca");
        await Seconds(0.3);
        Expect("conversa baixa a música em 4 dB", GetTree().Paused && Mathf.Abs(_music.DuckDb + 4) < 0.2f);
        _dialogue.Close(null);
        await Seconds(0.8);
        Expect("e o volume volta", _music.DuckDb > -0.3f);
        _impact.Play("parry_perfeito");
        await Seconds(0.06);
        Expect("quadro de impacto baixa a música", _music.DuckDb is < -0.8f and > -2.1f);
        _session.DebugJump(6);
        await Seconds(3.4);
        Expect("6h fecha a camada", _music.NightMix == 0);
        _music.SetProcess(false);
        _music.Frenzy = true;
        for (int i = 0; i < 30; i++) _music._Process(1 / 60.0);
        Expect("Frenesi abre a camada em meio segundo", _music.NightMix == 1);
        _music.SetProcess(true);
        World.GodMode = false;
    }

    // ---- Capturas

    private async void Tour(string folder)
    {
        DirAccess.MakeDirRecursiveAbsolute(folder);
        World.GodMode = true;
        await Seconds(0.8);
        await Shot("01_remontando");
        await Seconds(1.2);
        await Shot("02_terreiro_dia");
        Num.Vector2 fulo = _session.Data.Region.Fulo.Vector;
        await Place(fulo.X - 40, fulo.Y + 26);
        await Seconds(0.6);
        await Shot("03_fulo");
        Converse("intro");
        await Seconds(0.8);
        _dialogue.Advance();
        await Shot("04_dialogo_fulo");
        _dialogue.Advance();
        await Seconds(0.8);
        await Shot("05_dialogo_lu");
        _dialogue.Close(null);
        Enemy dummy = World.Enemies.First(e => e.Def.Immortal);
        await Place(dummy.Position.X - 30, dummy.Position.Y);
        await Seconds(0.3);
        World.Player.Facing = Num.Vector2.UnitX;
        foreach (Key k in new[] { Key.J, Key.J, Key.J }) await Press(K(k), 12);
        await Shot("06_treino");
        Send(K(Key.K), true);
        for (int i = 0; i < 90 && !_impact.Visible; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await Shot("07_quadro_de_impacto");
        Send(K(Key.K), false);
        _session.DebugSkip();
        _region.SetGate(true);
        _session.DebugCoins(120);
        OpenShop();
        await Seconds(0.3);
        await Shot("08_balcao");
        _shop.Close();
        await Place(496, 780);
        await Seconds(0.9);
        await Shot("09_caatinga_dia");
        World.SpawnEnemy("boi", World.Player.Position + new Num.Vector2(70, 10));
        Send(K(Key.Key3), true);
        await Seconds(1.6);
        await Shot("10_escudo");
        Send(K(Key.Key3), false);
        await Press(K(Key.Key2), 6);
        await Seconds(1.1);
        await Shot("11_fogo");
        _session.DebugJump(18.2f - _session.HourOfDay);
        await Place(496, 380);
        await Seconds(3);
        await Shot("12_terreiro_entardecer");
        _session.DebugJump(3);
        await Seconds(3);
        await Shot("13_terreiro_noite");
        _session.DebugJump(3);
        await Place(1080, 900);
        await Seconds(2.2);
        await Shot("14_caatinga_zumbis");
        await Place(1400, 830);
        await Seconds(1);
        await Shot("15_boi_zumbi");
        World.GodMode = false;
        World.Player.Health = 1;
        for (int i = 0; i < 900 && World.Player.Alive; i++) await Frames(1);
        await Seconds(0.5);
        await Shot("16_morte");
        await Seconds(2);
        await Shot("17_remontando_noite");
        _pause.Toggle();
        await Seconds(0.2);
        await Shot("18_pausa");
        _camera.Zoom = Vector2.One * 0.36f;
        _pause.Toggle();
        _session.DebugJump(Mathf.PosMod(9 - _session.HourOfDay, 24));
        await Seconds(3.2);
        await Shot("19_mapa");
        GetTree().Quit();

        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GD.Print($"{name}: {GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png")}");
        }
    }
}
