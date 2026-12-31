using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Toca efeitos com um conjunto fixo de vozes e abre ou fecha a percussão conforme a luta.</summary>
public sealed partial class AudioDirector : Node
{
    private const int Voices = 14;
    private const int ReleaseMixes = 3, MaxReleaseMs = 1000;
    private readonly Dictionary<string, AudioStream> _streams = [];
    private readonly Dictionary<string, ulong> _lastPlayed = [];
    private readonly AudioStreamPlayer[] _voices = new AudioStreamPlayer[Voices];
    private readonly AudioStreamPlayer _music = new();
    private int _next;
    private float _intensity;

    public required GameSettings Settings { get; init; }
    /// <summary>Percussão provisória da arena. A demo desliga: lá a trilha é do MusicDirector.</summary>
    public bool Percussion { get; init; } = true;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        for (int i = 0; i < Voices; i++) AddChild(_voices[i] = new AudioStreamPlayer());
        if (!Percussion) return;
        var loop = GD.Load<AudioStreamWav>("res://assets/audio/combat_loop.wav");
        loop.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        loop.LoopEnd = (int)(loop.GetLength() * loop.MixRate);
        _music.Stream = loop;
        _music.VolumeDb = -60;
        AddChild(_music);
        _music.Play();
    }

    public override void _ExitTree()
    {
        _music.Stop();
        if (!Percussion) _music.Free();
        foreach (AudioStreamPlayer voice in _voices) voice.Stop();
        WaitForRelease();
    }

    /// <summary>
    /// Parar um som só o marca: quem o solta é a próxima mixagem, em outra thread.
    /// Fechar o jogo antes disso vaza os sons, então espera algumas mixagens, com teto caso o áudio esteja travado.
    /// </summary>
    public static void WaitForRelease()
    {
        ulong deadline = Time.GetTicksMsec() + MaxReleaseMs;
        double last = AudioServer.GetTimeSinceLastMix();
        for (int mixes = 0; mixes < ReleaseMixes && Time.GetTicksMsec() < deadline;)
        {
            OS.DelayMsec(1);
            double since = AudioServer.GetTimeSinceLastMix();
            // O relógio volta para trás quando uma mixagem termina.
            if (since < last) mixes++;
            last = since;
        }
    }

    public void UpdateMusic(bool fighting, float delta)
    {
        _intensity = Mathf.MoveToward(_intensity, fighting ? 1 : 0.3f, delta * 0.8f);
        _music.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0005f, Settings.Music * _intensity * 0.7f));
    }

    public void React(in SimEvent e)
    {
        switch (e.Kind)
        {
            case SimEventKind.Swing: Play(e.Attack!.Startup >= 9 ? "swing_heavy" : "swing", 0.6f); break;
            case SimEventKind.Hit: Play(e.Attack is { Hitstop: >= 6 } ? "hit_heavy" : "hit", 0.9f); break;
            case SimEventKind.Kill: Play("kill", 0.8f); break;
            case SimEventKind.PlayerHurt: Play("hurt", 1); break;
            case SimEventKind.PlayerDied: Play("death", 1); break;
            case SimEventKind.Dodge: Play("dodge", 0.7f); break;
            case SimEventKind.Dash: Play("dash", 0.8f); break;
            case SimEventKind.WallSlam: Play("slam", 0.9f); break;
            case SimEventKind.Denied: Play("denied", 0.5f); break;
            case SimEventKind.Blocked: Play("block", 0.8f); break;
            case SimEventKind.GuardBroken: Play("slam", 1); break;
            case SimEventKind.ShotFired: Play("spit", 0.7f); break;
            case SimEventKind.ShotBroken: Play("block", 0.35f); break;
            case SimEventKind.DevourStarted: Play("devour", 0.9f); break;
            case SimEventKind.WaveStarted: Play("wave", 0.7f); break;
        }
    }

    private void Play(string name, float volume)
    {
        // Dez acertos no mesmo quadro são um som só, não dez somados.
        ulong now = Time.GetTicksMsec();
        if (_lastPlayed.TryGetValue(name, out ulong last) && now - last < 35) return;
        _lastPlayed[name] = now;
        if (Settings.Sfx <= 0) return;
        if (!_streams.TryGetValue(name, out AudioStream? stream))
            _streams[name] = stream = GD.Load<AudioStream>($"res://assets/audio/{name}.wav");
        AudioStreamPlayer voice = _voices[_next = (_next + 1) % Voices];
        voice.Stream = stream;
        voice.VolumeDb = Mathf.LinearToDb(volume * Settings.Sfx);
        voice.PitchScale = (float)GD.RandRange(0.92, 1.08);
        voice.Play();
    }
}
