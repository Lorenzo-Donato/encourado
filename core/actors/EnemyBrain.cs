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
        self.SinceHit++;
        if (self.WoundTicks > 0 && --self.WoundTicks == 0) self.Wounds = 0;
        if (self.Def.Immortal && self.State == ActorState.Free) { Dummy(world, self); return; }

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
                if (self.StateFrame < self.StaggerFrames) break;
                if (self.Def.Immortal && self.Health <= self.MaxHealth * world.Content.Player.DevourThreshold) self.Health = self.MaxHealth;
                self.Enter(ActorState.Free);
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
        if (world.Rules is not null && !world.Perceives(self)) { Wander(world, self); return; }
        self.Facing = self.Def.TurnRate <= 0 ? dir : Turn(self.Facing, dir, self.Def.TurnRate * CombatWorld.Dt);

        bool ranged = self.Def.KeepDistance > 0;
        bool ready = self.Cooldown == 0 && player.Alive && world.HasAttackSlot();
        if (ready && self.Def.Secondary is { } second && distance <= self.Def.SecondaryRange + player.Radius
            && (self.RecentHits >= 3 || Geometry.AngleBetween(self.Facing, dir) > 1.2f || distance < self.Radius + player.Radius + 6))
        {
            Begin(world, self, world.Content.Attacks[second]);
            return;
        }
        bool sees = !ranged && !self.Def.Flies && self.Def.Secondary is null || world.HasSight(self.Position, player.Position);
        if (ready && sees && distance <= self.Def.AttackRange + player.Radius && (self.Def.TurnRate <= 0 || Geometry.AngleBetween(self.Facing, dir) < 0.5f))
        {
            Begin(world, self, world.Content.Attacks[self.Def.Attack]);
            return;
        }
        if (self.Def.Rooted) { self.Velocity = Vector2.Zero; return; }

        var tangent = new Vector2(-dir.Y, dir.X) * self.OrbitSide;
        float ring = ranged ? self.Def.KeepDistance : RingDistance;
        Vector2 wish;
        if (!ranged && ready || distance > ring + 26) wish = dir;
        else wish = tangent * (sees ? 0.55f : 1) + dir * Math.Clamp((distance - ring) / 30f, -0.8f, 0.8f);
        wish = world.Steer(self, Geometry.SafeNormalize(wish + world.Crowding(self), dir) * MathF.Min(1, wish.Length()));
        self.Velocity = Geometry.MoveToward(self.Velocity, wish * self.Def.Speed, 700 * CombatWorld.Dt);
    }

    private static void Begin(CombatWorld world, Enemy self, AttackDef attack)
    {
        self.RecentHits = 0;
        self.BeginAttack(attack);
        self.Velocity = Vector2.Zero;
        world.Emit(new(SimEventKind.Telegraph, self.Position, self.Facing, self.Id, 0, attack));
    }

    /// <summary>O boneco só se mexe na lição de aparar, e o golpe dele não tira vida.</summary>
    private static void Dummy(CombatWorld world, Enemy self)
    {
        self.Velocity = Vector2.Zero;
        if (self.SinceHit > 180) self.Health = self.MaxHealth;
        Vector2 to = world.Player.Position - self.Position;
        if (!world.DummyStrikes || self.Cooldown > 0 || to.Length() > self.Def.AttackRange + world.Player.Radius) return;
        self.Facing = Geometry.SafeNormalize(to, Vector2.UnitY);
        Begin(world, self, world.Content.Attacks[self.Def.Attack]);
    }

    /// <summary>Sem ninguém à vista, ronda devagar em volta de onde nasceu.</summary>
    private static void Wander(CombatWorld world, Enemy self)
    {
        if (self.Def.Rooted) { self.Velocity = Vector2.Zero; return; }
        Vector2 back = self.Home - self.Position;
        if (--self.WanderTicks <= 0)
        {
            self.WanderTicks = world.Random.Next(70, 190);
            float angle = world.Random.NextSingle() * MathF.Tau;
            self.WanderWay = world.Random.Next(3) == 0 ? Vector2.Zero : new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 0.3f;
        }
        Vector2 wish = back.Length() > 70 ? Geometry.SafeNormalize(back, Vector2.UnitY) * (back.Length() > 220 ? 1 : 0.5f) : self.WanderWay;
        wish = world.Steer(self, wish);
        self.Velocity = Geometry.MoveToward(self.Velocity, wish * self.Def.Speed, 400 * CombatWorld.Dt);
        self.Facing = Geometry.SafeNormalize(self.Velocity, self.Facing);
    }

    private static Vector2 Turn(Vector2 from, Vector2 to, float degrees)
    {
        float left = Geometry.AngleBetween(from, to), step = degrees * MathF.PI / 180;
        if (left <= step) return to;
        float sign = from.X * to.Y - from.Y * to.X >= 0 ? 1 : -1, c = MathF.Cos(step), s = MathF.Sin(step) * sign;
        return new Vector2(from.X * c - from.Y * s, from.X * s + from.Y * c);
    }

    private static void Strike(CombatWorld world, Enemy self)
    {
        AttackDef attack = self.Attack!;
        // Acompanha o alvo só na primeira metade do aviso: esquivar tarde precisa funcionar.
        if (self.StateFrame < attack.Startup / 2)
        {
            Vector2 aim = Geometry.SafeNormalize(world.Player.Position - self.Position, self.Facing);
            self.Facing = self.Def.TurnRate <= 0 ? aim : Turn(self.Facing, aim, self.Def.TurnRate * CombatWorld.Dt);
        }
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
