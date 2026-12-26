using System.Numerics;

namespace Encourado.Core;

public enum BotStyle { Mixed, LightOnly, HeavyOnly, Kiter, Evasive, WhirlLoop }

/// <summary>Jogador automático para testes de regressão e balanceamento. Não mede diversão.</summary>
public sealed class BotPilot(int seed, float evadeChance, int reactionFrames = 14, BotStyle style = BotStyle.Mixed, bool devours = true)
{
    private readonly Random _random = new(seed);
    private readonly Dictionary<int, bool> _decisions = [];
    private int _press, _gather, _strike;

    public InputFrame Decide(CombatWorld world)
    {
        Player player = world.Player;
        if (!player.Alive) return InputFrame.Empty;

        Enemy? target = null;
        float nearest = float.MaxValue;
        int close = 0, alive = 0;
        foreach (Enemy e in world.Enemies)
        {
            if (!e.Alive || e.State == ActorState.Spawning) continue;
            alive++;
            float distance = Vector2.Distance(e.Position, player.Position);
            if (distance < 52) close++;
            if (distance < nearest) { nearest = distance; target = e; }
            if (ShouldEvade(e, distance, player, out InputFrame evade)) return evade;
        }
        foreach (Projectile p in world.Projectiles)
        {
            Vector2 to = player.Position - p.Position;
            float eta = to.Length() / p.Velocity.Length();
            if (eta < 0.12f && Geometry.AngleBetween(p.Velocity, to) < 0.3f && p.Id % 100 < (style == BotStyle.Evasive ? 95 : evadeChance * 100))
                return new InputFrame(Vector2.Normalize(new Vector2(-p.Velocity.Y, p.Velocity.X)), Vector2.Zero, ActionKind.Dodge);
        }
        if (target is null)
        {
            Vector2 home = world.Arena.Center - player.Position;
            return new InputFrame(home.Length() > 20 ? Vector2.Normalize(home) : Vector2.Zero, Vector2.Zero, ActionKind.None);
        }

        Vector2 dir = Geometry.SafeNormalize(target.Position - player.Position, Vector2.UnitY);
        if (style == BotStyle.Kiter && Gather(world, player, close, alive) is { } run) return run;

        bool hungry = player.Thirst > 55 || player.Health < player.MaxHealth * 0.6f;
        if (devours && hungry && style != BotStyle.HeavyOnly && style != BotStyle.LightOnly && close <= 4 && world.FindDevourable() is not null)
            return new InputFrame(Vector2.Zero, dir, ActionKind.Devour);

        ActionKind action = ActionKind.None;
        if (++_press >= 7)
        {
            _press = 0;
            if (nearest < 46) action = PickAttack(player, target, close);
            else if (nearest > 120 && _random.Next(5) == 0) action = ActionKind.Dash;
        }
        return new InputFrame(nearest > 26 ? dir : Vector2.Zero, dir, action);
    }

    private ActionKind PickAttack(Player player, Enemy target, int close) => style switch
    {
        BotStyle.LightOnly => ActionKind.Light,
        BotStyle.HeavyOnly or BotStyle.Kiter => ActionKind.Heavy,
        // Leve, leve, giro: o laço que a revisão de balanceamento encontrou.
        BotStyle.WhirlLoop => player.Attack?.Id == "light_2" ? ActionKind.Heavy : ActionKind.Light,
        _ when target.Guarding => ActionKind.Heavy,
        _ => close >= 3 && _random.Next(3) == 0 || target.Poise >= 2 && _random.Next(2) == 0 ? ActionKind.Heavy : ActionKind.Light,
    };

    private bool ShouldEvade(Enemy e, float distance, Player player, out InputFrame evade)
    {
        evade = default;
        if (e.Phase != AttackPhase.Startup) { _decisions.Remove(e.Id); return false; }
        if (e.Attack!.ProjectileSpeed > 0 || distance > e.Attack.Range + e.Attack.Lunge * e.Attack.Active * CombatWorld.Dt + player.Radius) return false;
        if (!_decisions.TryGetValue(e.Id, out bool wants))
            _decisions[e.Id] = wants = _random.NextSingle() < (style == BotStyle.Evasive ? 0.95f : evadeChance);
        if (!wants || e.StateFrame < reactionFrames || e.Attack.Startup - e.StateFrame > 5) return false;
        evade = new InputFrame(Vector2.Normalize(new Vector2(-e.Facing.Y, e.Facing.X)), Vector2.Zero, ActionKind.Dodge);
        return true;
    }

    /// <summary>A tática vista no playtest: correr em círculo, juntar a horda e só então bater.</summary>
    private InputFrame? Gather(CombatWorld world, Player player, int close, int alive)
    {
        // Depois de juntar, bate por alguns segundos antes de voltar a correr.
        if (_strike > 0) { _strike--; return null; }
        if (++_gather > 420 || close >= Math.Min(5, alive)) { _strike = 200; _gather = 0; return null; }
        Vector2 out_ = player.Position - world.Arena.Center;
        Vector2 tangent = Geometry.SafeNormalize(new Vector2(-out_.Y, out_.X), Vector2.UnitX);
        float pull = Math.Clamp((out_.Length() - 170) / 60, -1, 1);
        return new InputFrame(Vector2.Normalize(tangent - Geometry.SafeNormalize(out_, Vector2.UnitX) * pull), Vector2.Zero, ActionKind.None);
    }
}
