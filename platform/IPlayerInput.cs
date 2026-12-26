using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Fonte de intenções do jogador. Teclado, controle, toque e bot entram por aqui.</summary>
public interface IPlayerInput
{
    /// <summary>Lida uma vez por tick da simulação.</summary>
    InputFrame Read(CombatWorld world, Vector2 mouseWorld);
}
