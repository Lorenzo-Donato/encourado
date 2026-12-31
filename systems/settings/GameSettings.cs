using Godot;

namespace Encourado.Game;

/// <summary>Preferências do jogador, salvas em user://settings.cfg com número de versão.</summary>
public sealed class GameSettings
{
    private const string Path = "user://settings.cfg";
    private const int Version = 1;

    public float Shake = 1, Flash = 1, Particles = 1, Blood = 1, Sfx = 0.8f, Music = 0.5f;
    public string Language = "pt_BR";
    public bool Fullscreen;

    public void ApplyWindow()
    {
        // No celular a janela já ocupa a tela; mudar o modo traria as barras do sistema de volta.
        if (OS.HasFeature("mobile")) return;
        DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    public static GameSettings Load()
    {
        var s = new GameSettings();
        var file = new ConfigFile();
        if (file.Load(Path) != Error.Ok) return s;
        // Versão desconhecida (arquivo de um jogo mais novo): usa os padrões em vez de interpretar errado.
        if ((int)file.GetValue("meta", "version", 0) != Version) return s;
        float Read(string key, float fallback) => Mathf.Clamp((float)file.GetValue("options", key, fallback), 0, 1);
        s.Shake = Read("shake", s.Shake);
        s.Flash = Read("flash", s.Flash);
        s.Particles = Read("particles", s.Particles);
        s.Blood = Read("blood", s.Blood);
        s.Sfx = Read("sfx", s.Sfx);
        s.Music = Read("music", s.Music);
        s.Language = (string)file.GetValue("options", "language", s.Language);
        s.Fullscreen = (bool)file.GetValue("options", "fullscreen", false);
        return s;
    }

    public void Save()
    {
        var file = new ConfigFile();
        file.SetValue("meta", "version", Version);
        file.SetValue("options", "shake", Shake);
        file.SetValue("options", "flash", Flash);
        file.SetValue("options", "particles", Particles);
        file.SetValue("options", "blood", Blood);
        file.SetValue("options", "sfx", Sfx);
        file.SetValue("options", "music", Music);
        file.SetValue("options", "language", Language);
        file.SetValue("options", "fullscreen", Fullscreen);
        Error error = file.Save(Path);
        if (error != Error.Ok) GD.PushWarning($"Não foi possível salvar as preferências: {error}");
    }
}
