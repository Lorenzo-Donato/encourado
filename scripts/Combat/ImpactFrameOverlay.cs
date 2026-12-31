using System.Text.Json;
using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>
/// Quadros de impacto em xilogravura: 160 x 90 ampliado 4 vezes, cobrindo o mundo por um décimo de segundo.
/// Respeita a opção Clarões e um intervalo mínimo (impactFrames.minGapMs), para a tela não piscar sem parar.
/// </summary>
public sealed partial class ImpactFrameOverlay : CanvasLayer
{
    private const string Stem = "res://assets/vfx/vfx_impact_frames_combo";
    private const int CellW = 160, CellH = 90;

    private readonly Dictionary<string, (int[] Frames, float Seconds)> _sequences = [];
    private readonly Queue<int> _queue = [];
    private TextureRect _view = null!;
    private AtlasTexture _atlas = null!;
    private float _left, _each;
    private ulong _last;

    public GameSettings? Settings { get; set; }
    public int MinGapMs { get; set; } = 700;
    public int Shown { get; private set; }

    public override void _Ready()
    {
        _view = GetNode<TextureRect>("Quadro");
        _atlas = new AtlasTexture { Atlas = GD.Load<Texture2D>(Stem + ".png") };
        _view.Texture = _atlas;
        using JsonDocument json = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Stem + ".json"));
        foreach (JsonProperty s in json.RootElement.GetProperty("sequences").EnumerateObject())
            _sequences[s.Name] = ([.. s.Value.GetProperty("frames").EnumerateArray().Select(f => f.GetInt32())], s.Value.GetProperty("duration_ms_each").GetSingle() / 1000);
        Visible = false;
    }

    public void React(in SimEvent e)
    {
        switch (e.Kind)
        {
            case SimEventKind.Detonated: Play("combo_completo_LLP_PP"); break;
            case SimEventKind.Hit when e.Attack?.Id is "ceifa_180" or "ceifa_360" or "rachador": Play("combo_completo_LLP_PP"); break;
            case SimEventKind.Devoured or SimEventKind.FrenzyStarted: Play("execucao_ou_frenesi"); break;
            case SimEventKind.Parried: Play("parry_perfeito"); break;
        }
    }

    public void Play(string sequence)
    {
        ulong now = Time.GetTicksMsec();
        if (Settings is null || Settings.Flash <= 0.05f || Shown > 0 && now - _last < (ulong)MinGapMs) return;
        _last = now;
        Shown++;
        (int[] frames, _each) = _sequences[sequence];
        _queue.Clear();
        foreach (int f in frames) _queue.Enqueue(f);
        _view.Modulate = new Color(1, 1, 1, Settings.Flash);
        Next();
    }

    public override void _Process(double delta)
    {
        if (Visible && (_left -= (float)delta) <= 0) Next();
    }

    private void Next()
    {
        Visible = _queue.TryDequeue(out int frame);
        _left = _each;
        if (Visible) _atlas.Region = new Rect2(frame * CellW, 0, CellW, CellH);
    }
}
