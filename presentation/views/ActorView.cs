using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Desenha um ator da simulação. Lê o estado; nunca escreve nele.</summary>
public sealed partial class ActorView : Node2D
{
    private readonly Sprite2D _sprite = new();
    /// <summary>Cópia do jogador por cima de tudo: some sobre ele mesmo e aparece através da horda.</summary>
    private Sprite2D? _ghost;
    private SpriteSheet _sheet = null!;
    private StripSheet? _strip, _pieces, _smoke;
    private Texture2D? _icons;
    private ShaderMaterial _material = null!;
    private float _flash, _squash, _walk, _veil = 1, _lift;
    private Color _flashColor = new(1, 0.95f, 0.85f);

    /// <summary>Mostra o sinal de que este inimigo pode ser devorado agora.</summary>
    public bool Devourable { get; set; }
    /// <summary>Está na frente do jogador e deve deixá-lo visível.</summary>
    public bool Covering { get; set; }
    public float Height => _strip?.Height ?? _sheet.Data.Height;

    /// <summary>Folha de 8 direções em assets/sprites, para as cenas de scenes/entities.</summary>
    [Export] public string SheetId { get; set; } = "";
    /// <summary>Tira de uma direção só (boneco de treino), no lugar da folha.</summary>
    [Export] public string StripPath { get; set; } = "";

    public Actor Actor { get; private set; } = null!;

    public ActorView() { }

    public ActorView(Actor actor, string sheet)
    {
        SheetId = sheet;
        Bind(actor);
    }

    /// <summary>Liga a cena a um ator da simulação. Chamar antes de entrar na árvore.</summary>
    public ActorView Bind(Actor actor)
    {
        Actor = actor;
        if (StripPath != "") _strip = StripSheet.Get(StripPath);
        else _sheet = SpriteSheet.Get(SheetId);
        if (actor is Player) _ghost = new Sprite2D { ZIndex = 5 };
        return this;
    }

    public override void _Ready()
    {
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://presentation/shaders/actor.gdshader") };
        _sprite.Material = _material;
        AddChild(_sprite);
        if (_ghost is not null) { _ghost.Material = _material; AddChild(_ghost); }
        if (_strip is null) Wear(_sheet); else Show(_strip, "idle", 0);
    }

    /// <summary>Troca a aparência sem mexer na simulação.</summary>
    public void Wear(SpriteSheet sheet)
    {
        _sheet = sheet;
        _sprite.Frame = 0;
        _sprite.Texture = sheet.Texture;
        _sprite.Hframes = sheet.Columns;
        _sprite.Vframes = SpriteSheet.Directions;
        _sprite.Offset = new Vector2(0, sheet.Data.Cell / 2f - sheet.Data.Feet + 5);
        _material.SetShaderParameter("rows", (float)SpriteSheet.Directions);
    }

    private void Show(StripSheet strip, string anim, float seconds) => Place(strip, strip.FrameAt(anim, seconds));

    private void Place(StripSheet strip, int frame)
    {
        _sprite.Frame = 0;
        (_sprite.Texture, _sprite.Hframes, _sprite.Vframes, _sprite.Frame) = (strip.Texture, strip.Columns, 1, frame);
        _sprite.Offset = new Vector2(0, strip.Cell / 2f - strip.FootY + 5);
        _material.SetShaderParameter("rows", 1f);
    }

    public void Flash(float amount, Color color)
    {
        _flash = amount;
        _flashColor = color;
        _squash = 0.22f;
    }

    public void Sync(float alpha, float delta)
    {
        Position = Actor.PreviousPosition.ToGodot().Lerp(Actor.Position.ToGodot(), alpha);
        _flash = Mathf.MoveToward(_flash, 0, delta * 9);
        _squash = Mathf.MoveToward(_squash, 0, delta * 1.8f);

        Vector2 f = Actor.Facing.ToGodot();
        if (_strip is not null) PoseStrip(_strip);
        else if (Actor is Player { Arrival: not ArrivalKind.None } arriving) { PoseArrival(arriving); return; }
        else
        {
            if (_sprite.Texture != _sheet.Texture) Wear(_sheet);
            _sprite.Frame = Row * _sheet.Columns + PickColumn(delta);
        }

        float stretch = Actor.State is ActorState.Dashing or ActorState.Dodging ? 0.16f : 0;
        float anticipation = Actor.Phase == AttackPhase.Startup ? 0.07f : 0;
        _sprite.Scale = new Vector2(1 + _squash + stretch + anticipation, 1 - _squash - stretch - anticipation);

        // Tremor local durante o hitstop: o peso do golpe aparece no alvo, não só na câmera.
        _sprite.Position = Actor.Hitstop > 0 && Actor.State is ActorState.Staggered or ActorState.Dead && Actor.Hitstop > 0
            ? new Vector2(Actor.Hitstop % 2 == 0 ? 1.5f : -1.5f, 0) : Vector2.Zero;

        _lift = Mathf.MoveToward(_lift, Actor is Enemy { Airborne: true } ? Actor.Phase == AttackPhase.Active ? 4 : 20 : 0, delta * 130);
        _sprite.Position += new Vector2(0, -_lift - (_lift > 10 ? 2 * Mathf.Sin(Time.GetTicksMsec() / 190f + Actor.Id) : 0));

        float hidden = 0, opacity = 1;
        _sprite.Rotation = Actor.State switch
        {
            ActorState.Staggered => (Actor.Knock.X >= 0 ? 0.16f : -0.16f) * (1 - Actor.StateFrame / (float)Math.Max(1, Actor.StaggerFrames)),
            ActorState.Dashing or ActorState.Dodging => f.X * 0.22f,
            ActorState.Held => 0.25f * Mathf.Sin(Actor.Id + Time.GetTicksMsec() / 45f) * 0.4f,
            _ => 0,
        };
        if (Actor.State == ActorState.Spawning)
        {
            float left = 1 - Actor.StateFrame / (float)EnemyBrain.SpawnFrames;
            if (Actor is Enemy { Def.Flies: true })
            {
                // Quem voa desce do céu; o resto sai da terra.
                opacity = 1 - left;
                _sprite.Position += new Vector2(0, -left * 90);
            }
            else
            {
                hidden = left;
                _sprite.Position = new Vector2(0, hidden * 40);
            }
        }
        else if (Actor.State == ActorState.Dead)
        {
            float t = Mathf.Min(1, Actor.StateFrame / 9f);
            _sprite.Rotation = t * Mathf.Pi / 2 * (Actor.Knock.X < 0 || f.X > 0 ? -1 : 1);
            _sprite.Position += new Vector2(0, -4 * t - 14 * Mathf.Sin(t * Mathf.Pi));
            if (Actor is Enemy) ZIndex = -1;
            if (Actor is Enemy) opacity = 1 - Mathf.Clamp((Actor.StateFrame - 28) / 17f, 0, 1);
        }
        else if (Actor is Player && Actor.Invulnerable > 0 && Actor.State != ActorState.Dodging)
            opacity = Actor.Invulnerable / 4 % 2 == 0 ? 0.65f : 1;
        else if (Actor.State == ActorState.Dodging)
            opacity = 0.7f;

        _veil = Mathf.MoveToward(_veil, Covering ? 0.42f : 1, delta * 6);
        opacity *= _veil;
        _material.SetShaderParameter("flash", _flash * 0.8f);
        _material.SetShaderParameter("flash_color", _flashColor);
        _material.SetShaderParameter("hidden", hidden);
        _material.SetShaderParameter("zombie", Actor is Enemy { Zombie: true } ? 1f : 0f);
        _sprite.Modulate = new Color(1, 1, 1, opacity);
        if (_ghost is not null)
        {
            (_ghost.Texture, _ghost.Hframes, _ghost.Vframes, _ghost.Frame) = (_sprite.Texture, _sprite.Hframes, _sprite.Vframes, _sprite.Frame);
            (_ghost.Offset, _ghost.Position, _ghost.Rotation, _ghost.Scale) = (_sprite.Offset, _sprite.Position, _sprite.Rotation, _sprite.Scale);
            _ghost.Modulate = new Color(1, 1, 1, opacity * 0.6f);
        }
        QueueRedraw();
    }

    /// <summary>Boneco: parado, balança ao apanhar e fica pendurado quando dá para executar.</summary>
    private void PoseStrip(StripSheet strip)
    {
        if (Actor.State is ActorState.Held || Devourable) Show(strip, "stagger_execucao", Time.GetTicksMsec() / 1000f);
        else if (Actor.State is ActorState.Staggered) Show(strip, "hit_reacao", Actor.StateFrame / 60f);
        else if (Actor.Phase != AttackPhase.None) Show(strip, "hit_reacao", Actor.Phase == AttackPhase.Startup ? 0.17f : 0);
        else Show(strip, "idle", 0);
    }

    /// <summary>Chegada no Ponto Riscado: remontado pedaço por pedaço ou saindo da fumaça.</summary>
    private void PoseArrival(Player p)
    {
        bool pieces = p.Arrival == ArrivalKind.Pieces;
        StripSheet strip = pieces ? _pieces ??= StripSheet.Get("res://assets/sprites/player/lu_respawn_pedacos") : _smoke ??= StripSheet.Get("res://assets/sprites/player/lu_spawn_fumaca");
        Place(strip, Math.Min(strip.Columns - 1, p.StateFrame * strip.Columns / Math.Max(1, p.ArrivalTicks)));
        (_sprite.Scale, _sprite.Rotation, _sprite.Position, _sprite.Modulate) = (Vector2.One, 0, Vector2.Zero, Colors.White);
        _material.SetShaderParameter("flash", 0f);
        _material.SetShaderParameter("hidden", 0f);
        if (_ghost is not null) _ghost.Modulate = Colors.Transparent;
        QueueRedraw();
    }

    /// <summary>Estados da demo que não têm quadro próprio ainda: escudo, aparar, item em uso, Frenesi.</summary>
    private void DrawKit(Player p)
    {
        var bone = new Color(0.957f, 0.918f, 0.824f);
        float now = Time.GetTicksMsec() / 1000f;
        if (p.Frenzy)
            for (int i = 0; i < 6; i++)
            {
                float a = now * 5 + i * Mathf.Tau / 6;
                DrawCircle(new Vector2(Mathf.Cos(a) * 17, Mathf.Sin(a) * 7 - 8 - 16 * Mathf.PosMod(now * 1.4f + i * 0.17f, 1)), 2, i % 2 == 0 ? new Color(0.76f, 0.15f, 0.18f) : new Color(0.91f, 0.35f, 0.2f));
            }
        if (p.Shield > 0 && p.ShieldMax > 0)
        {
            // Anel de fumaça: o arco mostra quanto do teto já foi canalizado ou ainda resta.
            float share = p.Shield / p.ShieldMax, fade = p.ShieldTicks < 90 && p.State != ActorState.UsingItem ? 0.4f + 0.3f * Mathf.Sin(now * 18) : 0.8f;
            DrawArc(new Vector2(0, -20), 27, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * share, 40, new Color(bone, fade), 3);
            for (int i = 0; i < 8 * share; i++)
            {
                float a = now * 0.9f + i * Mathf.Tau / 8;
                DrawCircle(new Vector2(0, -20) + Vector2.FromAngle(a) * (26 + 2 * Mathf.Sin(now * 3 + i)), 4, new Color(bone, fade * 0.35f));
            }
        }
        if (p.State == ActorState.Parrying)
        {
            float angle = p.Facing.ToGodot().Angle();
            DrawArc(new Vector2(0, -14), 22, angle - 0.9f, angle + 0.9f, 14, p.ParryActive ? new Color(0.99f, 0.88f, 0.6f) : new Color(bone, 0.3f), p.ParryActive ? 4 : 2);
        }
        if (p.State != ActorState.UsingItem) return;
        _icons ??= GD.Load<Texture2D>("res://assets/items/items_e_vfx_hud.png");
        int cell = p.ItemSlot switch { 0 => 0, 1 => 1, 2 => 2, _ => 4 };
        DrawTextureRectRegion(_icons, new Rect2(-12, -90, 24, 24), new Rect2(cell * 32, 0, 32, 32));
        if (p.ItemSlot != 3) return;
        float ritual = Math.Clamp(p.StateFrame / (float)p.RitualTicks, 0, 1);
        DrawArc(new Vector2(0, -78), 15, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * ritual, 32, bone, 2);
        // O risco no chão cresce junto.
        DrawSetTransform(new Vector2(0, 3), 0, new Vector2(1, 0.5f));
        DrawArc(Vector2.Zero, 26, 0, Mathf.Tau * ritual, 40, bone, 2);
        for (int i = 0; i < 4 * ritual; i++) DrawLine(Vector2.FromAngle(i * Mathf.Pi / 4) * 26, -Vector2.FromAngle(i * Mathf.Pi / 4) * 26, new Color(bone, 0.8f), 1.5f);
        DrawSetTransform(Vector2.Zero);
    }

    public override void _Draw()
    {
        if (Actor is Player { Arrival: not ArrivalKind.None }) return;
        float r = Actor.Radius;
        if (Actor.State == ActorState.Dead) return;
        DrawSetTransform(new Vector2(0, 3), 0, new Vector2(1, 0.45f));
        DrawCircle(Vector2.Zero, r + 2, new Color(0.08f, 0.03f, 0.05f, 0.42f));
        // Anel do jogador: acha-se o Encourado no meio da horda sem depender da cor do couro.
        if (Actor is Player) DrawArc(Vector2.Zero, r + 5, 0, Mathf.Tau, 28, new Color(0.62f, 0.05f, 0.1f, 0.9f), 2);
        DrawSetTransform(Vector2.Zero);
        if (Actor is Player p) { DrawAimMark(Actor.Facing.ToGodot()); DrawKit(p); }
        float top = -Height - 2 - _lift;
        if (Actor is Enemy { Wounds: > 0 } cut)
            for (int i = 0; i < cut.Wounds; i++)
            {
                // Talho Aberto: um risco por pilha, para saber quando descer o facão.
                var at = new Vector2(-6 * (cut.Wounds - 1) / 2f + 6 * i, top - 5);
                DrawLine(at + new Vector2(2, -4), at + new Vector2(-2, 4), new Color(0.09f, 0.055f, 0.07f), 4);
                DrawLine(at + new Vector2(2, -3), at + new Vector2(-2, 3), new Color(0.76f, 0.15f, 0.18f), 2);
            }
        if (Actor is Enemy { State: not ActorState.Held } && Actor.Health < Actor.MaxHealth && Actor.MaxHealth > 50)
        {
            const float w = 30;
            DrawRect(new Rect2(-w / 2 - 1, top - 1, w + 2, 5), new Color(0.07f, 0.03f, 0.05f));
            DrawRect(new Rect2(-w / 2, top, w * Actor.Health / Actor.MaxHealth, 3), new Color(0.76f, 0.13f, 0.16f));
        }
        if (Devourable)
        {
            // Gota de sangue: este dá para devorar.
            float y = top - 7 + Mathf.Sin(Time.GetTicksMsec() / 120f) * 1.5f;
            var dark = new Color(0.1f, 0.02f, 0.04f);
            DrawColoredPolygon([new(0, y - 7), new(5, y + 1), new(-5, y + 1)], dark);
            DrawCircle(new Vector2(0, y + 1), 5, dark);
            DrawColoredPolygon([new(0, y - 5), new(3.4f, y + 1), new(-3.4f, y + 1)], new Color(0.92f, 0.12f, 0.16f));
            DrawCircle(new Vector2(0, y + 1), 3.4f, new Color(0.92f, 0.12f, 0.16f));
        }
        if (Actor is Enemy { Guarding: true } guard)
        {
            float half = Mathf.DegToRad(guard.Def.GuardArc) / 2, angle = Actor.Facing.ToGodot().Angle();
            DrawArc(new Vector2(0, -6), r + 8, angle - half, angle + half, 14, new Color(0.98f, 0.86f, 0.55f, 0.75f), 2);
        }
    }

    private void DrawAimMark(Vector2 dir)
    {
        Vector2 tip = new Vector2(0, 3) + new Vector2(dir.X, dir.Y * 0.6f) * (Actor.Radius + 13), side = dir.Orthogonal() * 3.5f;
        DrawColoredPolygon([tip, tip - dir * 6 + side, tip - dir * 6 - side], new Color(0.62f, 0.05f, 0.1f, 0.9f));
    }

    private int PickColumn(float delta)
    {
        if (Actor.State is ActorState.Attacking && Actor.Attack is { } attack) return AttackColumn(attack);
        if (Actor.State is ActorState.Devouring) return Peak("light");
        if (Actor.State is ActorState.Dashing) return Column("walk", 2);
        if (Actor.State is not ActorState.Free) return 0;
        float speed = Actor.Velocity.Length();
        // Quem voa bate as asas mesmo parado.
        if (Actor is Enemy { Def.Flies: true }) return Column("walk", (int)(Time.GetTicksMsec() / 75 + (ulong)Actor.Id));
        if (speed < 14) { _walk = 0; return 0; }
        // O passo avança com a distância percorrida, então os pés não patinam.
        _walk += speed * delta / (_sheet.Data.Height * 0.15f);
        return Column("walk", (int)_walk);
    }

    /// <summary>Preparação termina no quadro de impacto exatamente quando o golpe fica ativo.</summary>
    private int AttackColumn(AttackDef attack)
    {
        string name = Actor is Player && attack.Commit ? "heavy" : "light";
        if (_sheet.Find(name) is not { } anim) return 0;
        int peak = anim.Peak[Row];
        int t = Actor.StateFrame, after = anim.Count - peak - 1;
        int frame = t < attack.Startup ? peak * t / attack.Startup
            : t < attack.Startup + attack.Active ? peak
            : peak + 1 + after * (t - attack.Startup - attack.Active) / attack.Recovery;
        return anim.Start + Math.Clamp(frame, 0, anim.Count - 1);
    }

    private int Row => SpriteSheet.Row(Actor.Facing.ToGodot());

    private int Column(string name, int frame) => _sheet.Find(name) is { } a ? a.Start + frame % a.Count : 0;

    private int Peak(string name) => _sheet.Find(name) is { } a ? a.Start + a.Peak[Row] : 0;
}

public static class VectorExtensions
{
    public static Vector2 ToGodot(this System.Numerics.Vector2 v) => new(v.X, v.Y);
}
