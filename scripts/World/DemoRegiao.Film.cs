using Encourado.Core;
using Godot;
using Num = System.Numerics;

namespace Encourado.Game;

/// <summary>
/// Vídeo de apresentação: joga cenas curtas com teclas de verdade e escreve no console o quadro, a cena e a tecla,
/// para a legenda ser posta depois. Uso: --write-movie ARQUIVO.avi --fixed-fps 30 -- --demo-film
/// </summary>
public sealed partial class DemoRegiao
{
    private ulong _filmStart;

    private void Cue(string kind, string text) => GD.Print($"FILM|{Engine.GetProcessFrames() - _filmStart}|{kind}|{text}");

    private async Task Tap(Key key, string label, double after = 0.4, double hold = 0.07)
    {
        Cue("tecla", label);
        Send(K(key), true);
        await Seconds(hold);
        Send(K(key), false);
        await Seconds(after);
    }

    /// <summary>Anda com WASD até perto do ponto.</summary>
    private async Task Walk(Num.Vector2 to, float near = 8, double limit = 6)
    {
        (Key Key, Func<Num.Vector2, bool> On)[] keys = [(Key.A, d => d.X < -4), (Key.D, d => d.X > 4), (Key.W, d => d.Y < -4), (Key.S, d => d.Y > 4)];
        var down = new HashSet<Key>();
        for (int i = 0; i < limit * 60; i++)
        {
            Num.Vector2 d = to - World.Player.Position;
            if (d.Length() < near) break;
            foreach ((Key key, Func<Num.Vector2, bool> on) in keys)
                if (on(d) ? down.Add(key) : down.Remove(key)) Send(K(key), on(d));
            await Frames(1);
        }
        foreach (Key key in down) Send(K(key), false);
        await Frames(4);
    }

    private void Teleport(float x, float y)
    {
        World.Player.Arrive(new Num.Vector2(x, y), ArrivalKind.None, 1);
        _camera.Snap(new Vector2(x, y));
        _hud.ClearCaptions();
        _effects.Clear();
    }

    private void Face(Enemy e) => World.Player.Facing = Num.Vector2.Normalize(e.Position - World.Player.Position);

    /// <summary>Leva a um terreiro vazio da caatinga, sem os bandos por perto.</summary>
    private void Quiet()
    {
        World.DismissEnemies();
        Teleport(700, 735);
    }

    private Enemy Beast(string id, float dx, float dy, int cooldown = 100000)
    {
        Enemy e = World.SpawnEnemy(id, World.Player.Position + new Num.Vector2(dx, dy));
        e.Enter(ActorState.Free);
        e.Cooldown = cooldown;
        return e;
    }

    /// <summary>Espera o golpe do bicho chegar a poucos quadros do impacto.</summary>
    private async Task Incoming(Enemy e, int before, double limit = 5)
    {
        for (int i = 0; i < limit * 60; i++)
        {
            if (e.Phase == AttackPhase.Startup && e.Attack!.Startup - e.StateFrame <= before) return;
            await Frames(1);
        }
    }

    private async void Film()
    {
        _filmStart = Engine.GetProcessFrames();
        _settings.Shake = 0.6f;
        Cue("cena", "1. Chegada: Lu se remonta no Ponto Riscado");
        await Seconds(2.6);

        Cue("cena", "2. Conversa com o Compadre Fulô, busto na horizontal");
        Num.Vector2 fulo = _session.Data.Region.Fulo.Vector;
        Cue("tecla", "WASD anda");
        await Walk(fulo + new Num.Vector2(-34, 30));
        await Seconds(0.5);
        await Tap(Key.E, "E conversa", 1.9);
        for (int i = 0; i < 8 && _dialogue.IsOpen; i++) await Tap(Key.Enter, "Enter avança", i % 2 == 0 ? 0.15 : 1.7);
        while (_dialogue.IsOpen) await Tap(Key.Enter, "Enter avança", 0.2);

        Cue("cena", "3. Treino no boneco: sete lições");
        Enemy dummy = World.Enemies.First(e => e.Def.Immortal);
        // Chega pela direita e bate para a esquerda, que é o lado de onde vem.
        Num.Vector2 side = new(32, 0);
        Cue("tecla", "WASD anda");
        await Walk(dummy.Position + side, 6, 3);
        for (int i = 0; i < 5 && _session.Lesson == Lesson.Peixeira; i++) { Face(dummy); await Tap(Key.J, "J peixeira: três cortes abrem o Talho", 0.38); }
        await Seconds(0.3);
        for (int i = 0; i < 3 && _session.Lesson == Lesson.Facao; i++) { Face(dummy); await Tap(Key.K, "K facão: detona o Talho", 1.4); }
        Cue("tecla", "WASD anda");
        await Walk(dummy.Position + side * 3, 6, 3);
        for (int i = 0; i < 3 && _session.Lesson == Lesson.Chicote; i++) { Face(dummy); await Tap(Key.L, "L chicote: puxa o Lu até o que é pesado", 1.2); }
        Send(K(Key.D), true);
        await Tap(Key.Space, "D + Espaço (toque): esquiva", 0.6);
        await Tap(Key.Space, "D + Espaço (segurado): investida", 0.2, 0.9);
        Send(K(Key.D), false);
        await Seconds(0.3);
        Cue("tecla", "WASD anda");
        await Walk(dummy.Position + side, 6, 4);
        for (int i = 0; i < 4 && _session.Lesson == Lesson.Aparar; i++)
        {
            await Incoming(dummy, 7);
            Face(dummy);
            await Tap(Key.Q, "Q apara no tempo certo", 1.1);
        }
        await Walk(dummy.Position + side, 6, 2);
        for (int i = 0; i < 8 && World.FindDevourable() is null; i++) { Face(dummy); await Tap(Key.K, "K facão enfraquece", 0.75); }
        await Tap(Key.E, "E executa quem tem até 35% de vida", 1.8);
        GD.Print($"lição ao fim do treino: {_session.Lesson}");

        Cue("cena", "4. Missão, balcão e melhorias");
        Cue("tecla", "WASD anda");
        await Walk(fulo + new Num.Vector2(-34, 30));
        await Tap(Key.E, "E conversa", 1.4);
        while (_dialogue.IsOpen) await Tap(Key.Enter, "Enter avança", 0.45);
        _session.DebugCoins(150);
        await Seconds(0.3);
        Cue("tecla", "Moedas dadas para a gravação");
        OpenShop();
        await Seconds(1.6);
        await Tap(Key.Enter, "Enter compra: Terceiro Talho", 0.8);
        await Tap(Key.Down, "Setas escolhem", 0.3);
        await Tap(Key.Down, "Setas escolhem", 0.6);
        await Tap(Key.Enter, "Enter compra: Ceifa", 1);
        await Tap(Key.Enter, "Enter compra: Ceifa nível 2", 1.2);
        await Tap(Key.Escape, "Esc sai", 0.4);

        Cue("cena", "5. Porteira aberta e caatinga: luta jogada por robô");
        Teleport(496, 575);
        Cue("tecla", "WASD anda");
        await Walk(new Num.Vector2(496, 715), 10, 3);
        Teleport(700, 1120);
        Cue("tecla", "Robô de teste");
        IPlayerInput keys = _input;
        _input = new BotInput(4);
        await Seconds(15);
        _input = keys;

        Cue("cena", "6. Combos: Ceifa 360° e chicote");
        Quiet();
        foreach ((float x, float y) in new[] { (28f, 4f), (-27f, 10f), (2f, 28f), (4f, -28f) }) Beast("caititu", x, y);
        World.Player.Facing = Num.Vector2.UnitX;
        await Seconds(0.12);
        await Tap(Key.J, "J, J, K: Ceifa 360°", 0.08);
        await Tap(Key.J, "J, J, K: Ceifa 360°", 0.08);
        await Tap(Key.K, "J, J, K: Ceifa 360°", 1.6);
        Quiet();
        Beast("caititu", 105, 0);
        World.Player.Facing = Num.Vector2.UnitX;
        await Seconds(0.5);
        await Tap(Key.L, "L chicote: leve vem até o Lu", 0.45);
        await Tap(Key.K, "K facão", 1.3);

        Cue("cena", "7. Itens: fogo, escudo de fumaça e cachaça");
        Quiet();
        Beast("xiquexique", 100, 0, 60);
        World.Player.Facing = Num.Vector2.UnitX;
        await Seconds(1.2);
        await Tap(Key.Key2, "2 garrafa de fogo: 3x no xique-xique", 2.4);
        Quiet();
        await Seconds(0.4);
        Cue("tecla", "3 segurado canaliza o escudo");
        Send(K(Key.Key3), true);
        await Seconds(2.3);
        Send(K(Key.Key3), false);
        Enemy ox = Beast("boi", 46, 0, 5);
        Cue("tecla", "Boi da Seca bate no escudo");
        await Seconds(2.6);
        Cue("tecla", "Q apara o boi");
        ox.Cooldown = 5;
        float health = World.Player.Health;
        await Incoming(ox, 7, 4);
        Face(ox);
        await Tap(Key.Q, "Q apara o boi", 1.2);
        ox.Cooldown = 100000;
        GD.Print($"aparou o boi: vida {health} -> {World.Player.Health}, escudo {World.Player.Shield}");
        World.Player.Health = 45;
        await Tap(Key.Key1, "1 cachaça: cura 40", 1.2);

        Cue("cena", "8. Relógio: 18h, 21h e 0h com bichos zumbificados");
        Cue("tecla", "Horas adiantadas para a gravação");
        Teleport(560, 400);
        _session.DebugJump(18.1f - _session.HourOfDay);
        await Seconds(3.6);
        _session.DebugJump(3);
        await Seconds(3.6);
        World.GodMode = true;
        _session.DebugJump(3);
        _session.DebugRefill();
        await Seconds(1.2);
        Teleport(1000, 1020);
        await Seconds(0.6);
        Cue("tecla", "Robô de teste");
        _input = new BotInput(9);
        await Seconds(8);
        _input = keys;
        World.GodMode = false;

        Cue("cena", "9. Morte: metade das moedas e 3 horas");
        Cue("tecla", "Vida baixada para a gravação");
        World.Player.Health = 1;
        for (int i = 0; i < 480 && World.Player.Alive; i++) await Frames(1);
        Cue("tecla", "");
        await Seconds(5);

        Cue("cena", "10. Pemba e fumo: volta com todas as moedas");
        Quiet();
        _session.Satchel.Pembas = Math.Max(1, _session.Satchel.Pembas);
        await Seconds(0.5);
        await Tap(Key.Key4, "4 risca a pemba e fuma", 4.6);
        GD.Print($"FILM|{Engine.GetProcessFrames() - _filmStart}|fim|");
        GetTree().Quit();
    }
}
