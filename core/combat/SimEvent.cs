using System.Numerics;

namespace Encourado.Core;

public enum SimEventKind
{
    Swing, Hit, Kill, PlayerHurt, PlayerDied, Evaded, Dodge, Dash,
    WallSlam, Bowl, Telegraph, Spawn, WaveStarted, WaveCleared,
    Denied, Blocked, GuardBroken, Reclaimed, DevourStarted, Devoured, ShotFired, ShotBroken,
    // Demo v1
    Parried, Reflected, WoundOpened, Detonated, WhipPulled, Thrown, FrenzyStarted, FrenzyEnded,
    ItemStarted, ItemUsed, ItemRefused, ShieldHit, ShieldBroken, FireBurst, Bled, Dropped, PickedUp, RitualDone,
    Teleported, Respawned, HourChanged, Caption, GateOpened,
}

/// <summary>Fato ocorrido no tick. A apresentação reage a isto e nunca altera a simulação.</summary>
public readonly record struct SimEvent(
    SimEventKind Kind, Vector2 Position, Vector2 Direction = default,
    int ActorId = 0, int Value = 0, AttackDef? Attack = null, string? Tag = null);
