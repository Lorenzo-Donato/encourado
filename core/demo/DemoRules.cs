namespace Encourado.Core;

// Regras da Demo v1 (data/tuning/demo_combat_tuning.json, chave "demo"). Ticks de 1/60 s.
// Como em Definitions.cs, "set" preserva os padrões quando a chave falta no JSON.

public sealed record DemoRules
{
    public MovementRules Movement { get; set; } = new();
    public BladeRules Blade { get; set; } = new();
    public ParryRules Parry { get; set; } = new();
    public WhipRules Whip { get; set; } = new();
    public ThrowRules Throw { get; set; } = new();
    public StyleRules Style { get; set; } = new();
    public ExecutionRules Execution { get; set; } = new();
    public ItemRules Items { get; set; } = new();
    public ClockRules Clock { get; set; } = new();
    public SpawnRules Spawns { get; set; } = new();
    public ImpactFrameRules ImpactFrames { get; set; } = new();
}

public sealed record MovementRules
{
    /// <summary>Segurar a esquiva por estes ticks vira investida (11 = 183 ms).</summary>
    public int HoldTicks { get; set; } = 11;
    public float RunSpeed { get; set; } = 285;
    public float RunDrain { get; set; } = 26;
    public float RunMinStamina { get; set; } = 10;
    public float WalkScale { get; set; } = 0.6f;
    /// <summary>Inclinação do analógico abaixo da qual o Lu pisa leve.</summary>
    public float WalkTilt { get; set; } = 0.6f;
    public float WalkAggro { get; set; } = 0.55f;
}

public sealed record BladeRules
{
    /// <summary>A partir deste leve seguido sem trocar de arma, vale SpamScale.</summary>
    public int SpamFrom { get; set; } = 4;
    public float SpamScale { get; set; } = 0.6f;
    public int SpamForget { get; set; } = 90;
    public int WoundMax { get; set; } = 3;
    public int WoundTicks { get; set; } = 300;
    public float DetonateBonus { get; set; } = 0.5f;
    public float DetonateReclaim { get; set; } = 2;
}

public sealed record ParryRules
{
    public int Window { get; set; } = 10;
    public int Total { get; set; } = 26;
    public int Stun { get; set; } = 80;
    public int Invulnerable { get; set; } = 24;
    public int Hitstop { get; set; } = 6;
    public float ReflectDamage { get; set; } = 2.5f;
}

public sealed record WhipRules
{
    public string Attack { get; set; } = "chicote";
    /// <summary>Até esta massa o bicho vem; acima dela, quem vai é o Lu.</summary>
    public float LightMass { get; set; } = 1;
    public float PullGap { get; set; } = 8;
    public int Stagger { get; set; } = 28;
    public int GroundedTicks { get; set; } = 90;
    /// <summary>Atordoamento do Arpão (chicote nível 2).</summary>
    public int HarpoonStun { get; set; } = 80;
}

public sealed record ThrowRules
{
    public string Attack { get; set; } = "arremesso";
    public int HoldTicks { get; set; } = 16;
    public int Cooldown { get; set; } = 60;
    public int PierceLevel { get; set; } = 3;
    /// <summary>Dano extra por nível acima do primeiro.</summary>
    public float DamagePerLevel { get; set; } = 0.25f;
}

public sealed record StyleRules
{
    public float Hit { get; set; } = 4;
    public float Switch { get; set; } = 11;
    /// <summary>Ganho ao insistir na mesma arma pela terceira vez ou mais.</summary>
    public float Repeat { get; set; } = 1;
    public float Parry { get; set; } = 22;
    public float Evade { get; set; } = 12;
    public float Execution { get; set; } = 25;
    public float Hurt { get; set; } = 18;
    public int IdleTicks { get; set; } = 150;
    public float Decay { get; set; } = 9;
    public float FrenzyDrain { get; set; } = 12.5f;
    /// <summary>No Frenesi, um quadro de golpe é pulado a cada tantos ticks. Menor é mais rápido.</summary>
    public int FrenzyTempo { get; set; } = 4;
    public float GainPerLevel { get; set; } = 0.25f;
    public float DrainPerLevel { get; set; } = 0.25f;
}

public sealed record ExecutionRules
{
    public int Heal { get; set; } = 18;
    public int HealPerLevel { get; set; } = 10;
    public int ExtraInvulnerable { get; set; } = 14;
    public float ShoveRadius { get; set; } = 80;
    public float ShoveForce { get; set; } = 340;
}

/// <summary>Escudo de fumaça: cresce enquanto se segura o botão, até Absorb em FullTicks, e dura Ticks depois de soltar.</summary>
public sealed record ShieldDef(float Absorb, int FullTicks, int Ticks);

public sealed record FireRules
{
    public string Attack { get; set; } = "garrafa_fogo";
    public float Range { get; set; } = 130;
    public int FlightTicks { get; set; } = 26;
    public float Radius { get; set; } = 46;
    public int BurnTicks { get; set; } = 240;
    public int Interval { get; set; } = 24;
    public int BurnDamage { get; set; } = 5;
}

public sealed record ItemRules
{
    public int DrinkTicks { get; set; } = 34;
    public int DrinkAt { get; set; } = 24;
    public int CachacaHeal { get; set; } = 40;
    public int CachacaGoles { get; set; } = 2;
    public int CachimboCargas { get; set; } = 2;
    public int ThrowTicks { get; set; } = 18;
    public int ThrowAt { get; set; } = 10;
    /// <summary>Primeira tragada: gasta a carga e já vale o que canalizou até aqui.</summary>
    public int SmokeAt { get; set; } = 14;
    /// <summary>Tempo riscando o chão (72 = 1,2 s). Levar golpe interrompe e não gasta nada.</summary>
    public int RitualTicks { get; set; } = 72;
    public ShieldDef CachimboShield { get; set; } = new(40, 120, 360);
    public ShieldDef CharutoShield { get; set; } = new(70, 150, 600);
    public FireRules FireBottle { get; set; } = new();
    public int ErvaHeal { get; set; } = 12;
    public float PickupRadius { get; set; } = 62;
    public int PickupLife { get; set; } = 2400;
    /// <summary>item de agressão -> etiqueta ou id do bicho -> multiplicador. Vale o maior que servir.</summary>
    public Dictionary<string, Dictionary<string, float>> Weaknesses { get; set; } = [];

    public float Weakness(string item, Enemy e)
    {
        if (!Weaknesses.TryGetValue(item, out Dictionary<string, float>? table)) return 1;
        if (table.TryGetValue(e.Def.Id, out float own)) return own;
        float best = float.MinValue;
        foreach (string tag in e.Zombie ? e.Def.Tags.Append("zumbi") : e.Def.Tags)
            if (table.TryGetValue(tag, out float scale)) best = MathF.Max(best, scale);
        return best == float.MinValue ? 1 : best;
    }
}

/// <summary>Uma faixa de 3 horas do relógio.</summary>
public sealed record HourDef
{
    public required int Hour { get; init; }
    /// <summary>dia, entardecer ou noite: escolhe a paleta.</summary>
    public required string Palette { get; init; }
    public bool Zombies { get; set; }
    public float EnemyDamage { get; set; } = 1;
    public float Coins { get; set; } = 1;
}

public sealed record ClockRules
{
    public float SecondsPerBlock { get; set; } = 90;
    public int StartHour { get; set; } = 6;
    public float JumpHours { get; set; } = 3;
    /// <summary>Oito faixas, na ordem 06h a 03h.</summary>
    public List<HourDef> Hours { get; set; } =
        [.. new[] { 6, 9, 12, 15, 18, 21, 0, 3 }.Select(h => new HourDef { Hour = h, Palette = h == 18 ? "entardecer" : h is 21 or 0 or 3 ? "noite" : "dia", Zombies = h is 0 or 3 })];
}

public sealed record SpawnRules
{
    public int MaxAttackers { get; set; } = 3;
    public int CampRespawnTicks { get; set; } = 2700;
    public float CampFarFrom { get; set; } = 430;
    public float LoseAt { get; set; } = 400;
    public float PackAlarm { get; set; } = 130;
    public int DeathTicks { get; set; } = 110;
    public int PiecesTicks { get; set; } = 80;
    public int SmokeTicks { get; set; } = 62;
    public int DummyStagger { get; set; } = 240;
}

public sealed record ImpactFrameRules
{
    /// <summary>Intervalo mínimo entre dois, para a tela não virar um pisca-pisca.</summary>
    public int MinGapMs { get; set; } = 700;
}
