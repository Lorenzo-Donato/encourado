using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace Encourado.Game;

/// <summary>Números da trilha, em data/tuning/music.json.</summary>
public sealed record MusicTuning
{
    public float HubDb { get; init; } = -4;
    public float HubWithGuitarDb { get; init; } = -4;
    public float DayDb { get; init; }
    public float DayUnderNightDb { get; init; } = -2;
    public float NightDb { get; init; } = -3;
    public float DialogueDuckDb { get; init; } = -4;
    public float ImpactDuckDb { get; init; } = -2;
    public float GateFade { get; init; } = 1.8f;
    public float MidnightFade { get; init; } = 3;
    public float FrenzyFade { get; init; } = 0.35f;
    public float FrenzyRelease { get; init; } = 2;
    public float DuckAttack { get; init; } = 0.05f;
    public float DuckRelease { get; init; } = 0.35f;

    public static MusicTuning Load() =>
        JsonSerializer.Deserialize(Godot.FileAccess.GetFileAsString("res://data/tuning/music.json"), MusicJson.Default.MusicTuning) ?? new();
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)]
[JsonSerializable(typeof(MusicTuning))]
internal sealed partial class MusicJson : JsonSerializerContext;

/// <summary>
/// Trilha da demo. A Bodega tem faixa própria; na caatinga, dia e noite são duas camadas do mesmo AudioStreamSynchronized,
/// tocando sempre juntas: a noite só abre e fecha o volume, então nunca sai do compasso.
/// </summary>
public sealed partial class MusicDirector : Node
{
    private const string Folder = "res://assets/audio/";
    private const float Silent = 0.001f;
    private const int Day = 0, Night = 1;

    private readonly AudioStreamPlayer _hub = new(), _caatinga = new();
    private readonly AudioStreamSynchronized _layers = new() { StreamCount = 2 };
    private float _zone, _night, _duck = 1;
    private bool _started, _byFrenzy;

    public required GameSettings Settings { get; init; }
    public MusicTuning Tuning { get; set; } = MusicTuning.Load();

    /// <summary>Lu está dentro da cerca da Bodega.</summary>
    public bool InHub { get; set; } = true;
    public bool Midnight { get; set; }
    public bool Frenzy { get; set; }
    /// <summary>Lidos a cada quadro, mesmo com o jogo parado na conversa.</summary>
    public Func<bool> Talking { get; init; } = () => false;
    public Func<bool> Impact { get; init; } = () => false;
    /// <summary>Violão gravado do Compadre Fulô: recomeça junto com a base para os dois ficarem no compasso.</summary>
    public AudioStreamPlayer2D? Guitar { get; init; }

    /// <summary>0 na Bodega, 1 na caatinga.</summary>
    public float ZoneMix => _zone;
    public float NightMix => _night;
    public float DuckDb => Mathf.LinearToDb(_duck);
    public bool HubPlaying => _hub.Playing;
    public bool CaatingaPlaying => _caatinga.Playing;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _hub.Stream = Loop("hub_bodega_base");
        _layers.SetSyncStream(Day, Loop("caatinga_dia_forro_metal"));
        _layers.SetSyncStream(Night, Loop("caatinga_noite_zumbi_layer"));
        _caatinga.Stream = _layers;
        AddChild(_hub);
        AddChild(_caatinga);
    }

    private static AudioStreamOggVorbis Loop(string name)
    {
        var stream = GD.Load<AudioStreamOggVorbis>($"{Folder}{name}.ogg");
        stream.Loop = true;
        return stream;
    }

    public override void _ExitTree()
    {
        _hub.Stop();
        _caatinga.Stop();
        Guitar?.Stop();
        AudioDirector.WaitForRelease();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        // Na primeira vez já nasce no lugar certo; depois disso, sempre em transição.
        bool night = !InHub && (Midnight || Frenzy);
        if (!_started) (_zone, _night, _started) = (InHub ? 0 : 1, night ? 1 : 0, true);
        if (night) _byFrenzy = Frenzy;
        _zone = Mathf.MoveToward(_zone, InHub ? 0 : 1, dt / Mathf.Max(0.01f, Tuning.GateFade));
        float nightFade = InHub ? Tuning.GateFade
            : night ? Frenzy ? Tuning.FrenzyFade : Tuning.MidnightFade
            : _byFrenzy ? Tuning.FrenzyRelease : Tuning.MidnightFade;
        _night = Mathf.MoveToward(_night, night ? 1 : 0, dt / Mathf.Max(0.01f, nightFade));

        float duck = Mathf.DbToLinear((Talking() ? Tuning.DialogueDuckDb : 0) + (Impact() ? Tuning.ImpactDuckDb : 0));
        float speed = 1 / Mathf.Max(0.01f, duck < _duck ? Tuning.DuckAttack : Tuning.DuckRelease);
        _duck = Mathf.Lerp(_duck, duck, 1 - Mathf.Exp(-3 * speed * dt));

        // Potência constante: no meio da porteira as duas músicas somam o mesmo volume.
        float hub = Mathf.Cos(_zone * Mathf.Pi / 2), caatinga = Mathf.Sin(_zone * Mathf.Pi / 2);
        bool recorded = Guitar?.Stream is not null;
        Drive(_hub, hub, recorded ? Tuning.HubWithGuitarDb : Tuning.HubDb, recorded ? Guitar : null);
        Drive(_caatinga, caatinga, 0);
        _layers.SetSyncStreamVolume(Day, Mathf.Lerp(Tuning.DayDb, Tuning.DayUnderNightDb, _night));
        _layers.SetSyncStreamVolume(Night, Db(_night) + Tuning.NightDb);
    }

    /// <summary>Faixa muda não gasta processador: para, e volta do começo quando for ouvida de novo.</summary>
    private void Drive(AudioStreamPlayer player, float gain, float db, AudioStreamPlayer2D? along = null)
    {
        player.VolumeDb = Db(gain * _duck * Settings.Music) + db;
        if (gain <= Silent)
        {
            if (player.Playing) player.Stop();
        }
        else if (!player.Playing)
        {
            player.Play();
            along?.Play();
        }
    }

    private static float Db(float gain) => Mathf.LinearToDb(Mathf.Max(0.0001f, gain));
}
