using System.Numerics;

namespace Encourado.Core;

/// <summary>Perseguir, cercar, anunciar, atacar. Só alguns atacam ao mesmo tempo (ver MaxAttackers).</summary>
public static class EnemyBrain
{
    public const int SpawnFrames = 32;
    public const int CorpseFrames = 45;
    private const float RingDistance = 78;

    public static void Update(CombatWorld world, Enemy self)
    {
        if (self.Hitstop > 0) { self.Hitstop--; return; }
        self.StateFrame++;
        if (self.Cooldown > 0) self.Cooldown--;

        switch (self.State)
        {
            case ActorState.Spawning:
                if (self.StateFrame >= SpawnFrames) self.Enter(ActorState.Free);
                break;
            case ActorState.Free:
                Roam(world, self);
                break;
            case ActorState.Attacking:
                Strike(world, self);
                break;
            case ActorState.Staggered:
                self.Velocity = Vector2.Zero;
                if (self.StateFrame >= self.StaggerFrames) self.Enter(ActorState.Free);
                break;
            case ActorState.Dead:
                self.Velocity = Vector2.Zero;
                break;
        }
    }

    private static void Roam(CombatWorld world, Enemy self)
    {
        Player player = world.Player;
        Vector2 to = player.Position - self.Position;
        float distance = to.Length();
        Vector2 dir = Geometry.SafeNormalize(to, Vector2.UnitY);
        self.Facing = dir;

        bool ready = self.Cooldown == 0 && player.Alive && world.HasAttackSlot();
        if (ready && distance <= self.Def.AttackRange + player.Radius)
        {
            AttackDef attack = world.Content.Attacks[self.Def.Attack];
            self.BeginAttack(attack);
            self.Velocity = Vector2.Zero;
            world.Emit(new(SimEventKind.Telegraph, self.Position, dir, self.Id, 0, attack));
            return;
        }

        Vector2 wish;
        if (ready || distance > RingDistance + 26) wish = dir;
        else
        {
            var tangent = new Vector2(-dir.Y, dir.X) * self.OrbitSide;
            wish = tangent * 0.55f + dir * Math.Clamp((distance - RingDistance) / 30f, -0.8f, 0.8f);
        }
        self.Velocity = Geometry.MoveToward(self.Velocity, wish * self.Def.Speed, 700 * CombatWorld.Dt);
    }

    private static void Strike(CombatWorld world, Enemy self)
    {
        AttackDef attack = self.Attack!;
        // Acompanha o alvo só na primeira metade do aviso: esquivar tarde precisa funcionar.
        if (self.StateFrame < attack.Startup / 2)
            self.Facing = Geometry.SafeNormalize(world.Player.Position - self.Position, self.Facing);
        if (self.StateFrame == attack.Startup)
            world.Emit(new(SimEventKind.Swing, self.Position, self.Facing, self.Id, 0, attack));

        self.Velocity = self.Phase == AttackPhase.Active ? self.Facing * attack.Lunge : Vector2.Zero;
        if (self.Phase == AttackPhase.Active) world.ResolveEnemyAttack(self, attack);
        if (self.StateFrame >= attack.Total)
        {
            self.Enter(ActorState.Free);
            self.Cooldown = world.Random.Next(self.Def.CooldownMin, self.Def.CooldownMax + 1);
        }
    }
}
