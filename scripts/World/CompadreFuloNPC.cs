using Godot;

namespace Encourado.Game;

/// <summary>Compadre Fulô na cadeira de balanço, tocando. Balança mesmo com o jogo parado na conversa.</summary>
public sealed partial class CompadreFuloNPC : Node2D
{
    private const string Song = "res://assets/audio/espacial2d/fulo_violao.ogg";
    private readonly StripSheet _strip = StripSheet.Get("res://assets/sprites/npcs/compadre_fulo_balanco");
    private Sprite2D _sprite = null!;
    private AudioStreamPlayer2D _guitar = null!;
    private float _time;

    /// <summary>Tem assunto novo: missão, conserto ou melhoria ao alcance.</summary>
    public bool Calling { get; set; }
    public GameSettings? Settings { get; set; }
    /// <summary>Tocador do violão gravado. Sem gravação, fica sem stream; quem dá a partida é o MusicDirector.</summary>
    public AudioStreamPlayer2D Guitar => _guitar;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _sprite = GetNode<Sprite2D>("Corpo");
        (_sprite.Texture, _sprite.Hframes) = (_strip.Texture, _strip.Columns);
        _sprite.Offset = new Vector2(0, _strip.Cell / 2f - _strip.FootY + 5);
        // A gravação do violão ainda não existe. O tocador espacial fica pronto: basta pôr o arquivo no lugar.
        _guitar = GetNode<AudioStreamPlayer2D>("Violao");
        if (!ResourceLoader.Exists(Song)) return;
        _guitar.Stream = GD.Load<AudioStream>(Song);
        if (_guitar.Stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _sprite.Frame = _strip.FrameAt("idle_balanco_violao", _time);
        if (Settings is not null) _guitar.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0005f, Settings.Music));
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSetTransform(new Vector2(0, 3), 0, new Vector2(1, 0.4f));
        DrawCircle(Vector2.Zero, 26, new Color(0.09f, 0.055f, 0.07f, 0.4f));
        DrawSetTransform(Vector2.Zero);
        if (!Calling) return;
        var at = new Vector2(0, -80 + Mathf.Sin(_time * 4) * 2);
        DrawColoredPolygon([at + new Vector2(-6, -6), at + new Vector2(6, -6), at + new Vector2(0, 5)], new Color(0.09f, 0.055f, 0.07f));
        DrawColoredPolygon([at + new Vector2(-4, -5), at + new Vector2(4, -5), at + new Vector2(0, 2)], new Color(0.99f, 0.88f, 0.6f));
    }
}
