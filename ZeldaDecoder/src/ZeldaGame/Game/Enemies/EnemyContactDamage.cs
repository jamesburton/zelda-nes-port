using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Handles enemy contact damage: when player overlaps alive enemy and is not invincible,
/// applies damage, knockback, and invincibility.
/// </summary>
public static class EnemyContactDamage
{
    /// <summary>
    /// Checks all alive enemies for contact with player. Applies damage, knockback, and invincibility.
    /// </summary>
    public static void CheckContactDamage(PlayerState player, List<EnemyInstance> enemies, CollisionMap collision)
    {
        // TODO: implement
        throw new NotImplementedException();
    }
}
