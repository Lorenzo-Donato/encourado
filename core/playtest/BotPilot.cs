using System.Numerics;

namespace Encourado.Core;

/// <summary>Jogador automático para testes de regressão e balanceamento. Não mede diversão.</summary>
public sealed class BotPilot(int seed, float evadeChance, int reactionFrames = 14)
{
    private readonly Random _random = new(seed);
    private readonly Dictionary<int, bool> _decisions = [];
    private int _press;

    public InputFrame Decide(CombatWorld world)
    {
        Player player = world.Player;
        if (!player.Alive) return InputFrame.Empty;

        Enemy? target = null;
        float nearest = float.MaxValue;
        foreach (Enemy e in world.Enemies)
        {
            if (!e.Alive || e.State == ActorState.Spawning) continue;
            float distance = Vector2.Distance(e.Position, player.Position);
            if (distance < nearest) { nearest = distance; target = e; }

            if (e.Phase != AttackPhase.Startup) { _decisions.Remove(e.Id); continue; }
            if (distance > e.Attack!.Range + e.Attack.Lunge * e.Attack.Active * CombatWorld.Dt + player.Radius) continue;
            if (!_decisions.TryGetValue(e.Id, out bool evade)) _decisions[e.Id] = evade = _random.NextSingle() < evadeChance;
            if (evade && e.StateFrame >= reactionFrames && e.Attack.Startup - e.StateFrame <= 5)
            {
                Vector2 side = Vector2.Normalize(new Vector2(-e.Facing.Y, e.Facing.X));
                return new InputFrame(side, Vector2.Zero, ActionKind.Dodge);
            }
        }
        if (target is null)
        {
            Vector2 home = world.Arena.Center - player.Position;
            return new InputFrame(home.Length() > 20 ? Vector2.Normalize(home) : Vector2.Zero, Vector2.Zero, ActionKind.None);
        }

        Vector2 dir = Geometry.SafeNormalize(target.Position - player.Position, Vector2.UnitY);
        ActionKind action = ActionKind.None;
        if (++_press >= 7)
        {
            _press = 0;
            if (nearest < 46) action = _random.Next(4) == 0 ? ActionKind.Heavy : ActionKind.Light;
            else if (nearest > 120 && _random.Next(5) == 0) action = ActionKind.Dash;
        }
        return new InputFrame(nearest > 26 ? dir : Vector2.Zero, dir, action);
    }
}
