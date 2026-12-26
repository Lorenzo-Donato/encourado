using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Bot de teste ligado ao jogo real, usado por --bot, --smoke e --shots.</summary>
public sealed class BotInput(int seed) : IPlayerInput
{
    private readonly BotPilot _pilot = new(seed, 0.8f);

    public InputFrame Read(CombatWorld world, Vector2 mouseWorld) => _pilot.Decide(world);
}
