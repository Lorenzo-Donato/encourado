using Godot;

namespace Encourado.Game;

/// <summary>Relógio das animações. Ao gravar vídeo, cada quadro vale o tempo do quadro, por mais que demore a desenhar.</summary>
public static class GameClock
{
    private static readonly bool Recording = OS.HasFeature("movie");

    public static ulong Msec => Recording ? (ulong)(Engine.GetProcessFrames() * 1000.0 / Math.Max(1, FilmFps)) : Time.GetTicksMsec();

    /// <summary>Quadros por segundo da gravação (--fixed-fps).</summary>
    public const int FilmFps = 30;
}
