using System.Numerics;

namespace Encourado.Core;

public enum ActorState { Spawning, Free, Attacking, Dodging, Dashing, Staggered, Devouring, Held, Dead, Parrying, UsingItem }

public enum AttackPhase { None, Startup, Active, Recovery }

public abstract class Actor
{
    public required int Id { get; init; }
    public required float Radius { get; init; }
    public required int MaxHealth { get; init; }
    public float Mass { get; init; } = 1;
    public int Poise { get; init; }

    public Vector2 Position;
    public Vector2 PreviousPosition;
    public Vector2 Velocity;
    /// <summary>Empurrão recebido. Decai separado da locomoção.</summary>
    public Vector2 Knock;
    public Vector2 Facing = Vector2.UnitY;

    public int Health { get; set; }
    public ActorState State { get; private set; } = ActorState.Free;
    public int StateFrame { get; set; }
    public int StaggerFrames { get; private set; }
    public int Hitstop { get; set; }
    public int Invulnerable { get; set; }
    public bool Launched { get; set; }
    public AttackDef? Attack { get; private set; }
    /// <summary>Alvos já atingidos pela ação atual, para que cada golpe acerte uma vez.</summary>
    public HashSet<int> AlreadyHit { get; } = [];
    /// <summary>Atores já derrubados pelo arremesso atual.</summary>
    public HashSet<int> Bowled { get; } = [];

    public bool Alive => State != ActorState.Dead;

    public AttackPhase Phase
    {
        get
        {
            if (State != ActorState.Attacking || Attack is null) return AttackPhase.None;
            if (StateFrame < Attack.Startup) return AttackPhase.Startup;
            return StateFrame < Attack.Startup + Attack.Active ? AttackPhase.Active : AttackPhase.Recovery;
        }
    }

    public void Enter(ActorState state)
    {
        State = state;
        StateFrame = 0;
        Attack = null;
        AlreadyHit.Clear();
    }

    public void BeginAttack(AttackDef attack)
    {
        Enter(ActorState.Attacking);
        Attack = attack;
    }

    public void Stagger(int frames)
    {
        Enter(ActorState.Staggered);
        StaggerFrames = frames;
    }
}

public sealed class Enemy : Actor
{
    public required EnemyDef Def { get; set; }
    public int Cooldown { get; set; }
    /// <summary>No ar: ignora obstáculos. Atingido, agarrado ou morto, volta ao chão.</summary>
    public bool Airborne => Def.Flies && State is ActorState.Spawning or ActorState.Free or ActorState.Attacking;
    /// <summary>Contorno em andamento: obstáculo e sentido.</summary>
    internal ObstacleDef? DetourBox;
    internal int DetourSide;
    public bool Guarding => Def.GuardArc > 0 && State is ActorState.Free;
    /// <summary>Lado para o qual circula enquanto espera a vez de atacar.</summary>
    public int OrbitSide { get; init; } = 1;

    // Demo v1
    /// <summary>Pilhas de Talho Aberto, abertas pela peixeira e detonadas pelo facão.</summary>
    public int Wounds { get; internal set; }
    internal int WoundTicks;
    public bool Zombie { get; set; }
    public float DamageScale { get; set; } = 1;
    /// <summary>Percebeu o jogador. Fora da demo, todo inimigo já nasce sabendo onde ele está.</summary>
    public bool Alerted { get; internal set; }
    public Vector2 Home { get; init; }
    public int Camp { get; init; } = -1;
    /// <summary>Golpes levados desde o último ataque próprio: insistir nas costas do boi chama o pisão.</summary>
    internal int RecentHits;
    internal int SinceHit;
    internal int WanderTicks;
    internal Vector2 WanderWay;
}
