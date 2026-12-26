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
            case ActorState.Held or ActorState.Dead:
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

        bool ranged = self.Def.KeepDistance > 0;
        bool ready = self.Cooldown == 0 && player.Alive && world.HasAttackSlot();
        bool sees = !ranged && !self.Def.Flies || world.HasSight(self.Position, player.Position);
        if (ready && sees && distance <= self.Def.AttackRange + player.Radius)
        {
            AttackDef attack = world.Content.Attacks[self.Def.Attack];
            self.BeginAttack(attack);
            self.Velocity = Vector2.Zero;
            world.Emit(new(SimEventKind.Telegraph, self.Position, dir, self.Id, 0, attack));
            return;
        }

        var tangent = new Vector2(-dir.Y, dir.X) * self.OrbitSide;
        float ring = ranged ? self.Def.KeepDistance : RingDistance;
        Vector2 wish;
        if (!ranged && ready || distance > ring + 26) wish = dir;
        else wish = tangent * (sees ? 0.55f : 1) + dir * Math.Clamp((distance - ring) / 30f, -0.8f, 0.8f);
        wish = world.Steer(self, Geometry.SafeNormalize(wish + world.Crowding(self), dir) * MathF.Min(1, wish.Length()));
        self.Velocity = Geometry.MoveToward(self.Velocity, wish * self.Def.Speed, 700 * CombatWorld.Dt);
    }

    private static void Strike(CombatWorld world, Enemy self)
    {
        AttackDef attack = self.Attack!;
        // Acompanha o alvo só na primeira metade do aviso: esquivar tarde precisa funcionar.
        if (self.StateFrame < attack.Startup / 2)
            self.Facing = Geometry.SafeNormalize(world.Player.Position - self.Position, self.Facing);
        if (self.StateFrame == attack.Startup)
        {
            if (attack.ProjectileSpeed > 0) world.Fire(self, attack);
            else world.Emit(new(SimEventKind.Swing, self.Position, self.Facing, self.Id, 0, attack));
        }

        self.Velocity = self.Phase == AttackPhase.Active ? self.Facing * attack.Lunge : Vector2.Zero;
        if (self.Phase == AttackPhase.Active && attack.ProjectileSpeed <= 0) world.ResolveEnemyAttack(self, attack);
        if (self.StateFrame >= attack.Total)
        {
            self.Enter(ActorState.Free);
            self.Cooldown = world.Random.Next(self.Def.CooldownMin, self.Def.CooldownMax + 1);
        }
    }
}
