using System.Drawing;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Armos AI: Stationary until touched by player. Once activated, moves aggressively
/// toward the player. Before activation, acts as a solid obstacle.
/// </summary>
public sealed class ArmosAI : EnemyBase
{
    private const int ActivationRange = 16; // Pixel overlap distance to activate

    public bool IsActivated { get; private set; }

    public ArmosAI(EnemyInstance instance) : base(instance)
    {
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (!IsActivated)
        {
            // Check if player hitbox overlaps with this enemy
            var playerRect = new Rectangle(player.X, player.Y, 16, 16);
            var enemyRect = new Rectangle(Instance.X, Instance.Y, EnemyInstance.HitboxSize, EnemyInstance.HitboxSize);

            if (playerRect.IntersectsWith(enemyRect))
            {
                IsActivated = true;
            }
            else
            {
                Instance.IsMoving = false;
                return; // Stay stationary
            }
        }

        // Once activated: aggressive chase toward player
        ChasePlayer(player, collision);
    }
}
