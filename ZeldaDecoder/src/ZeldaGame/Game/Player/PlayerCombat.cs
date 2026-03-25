using System.Drawing;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;

namespace ZeldaGame.Game.Player;

/// <summary>
/// Handles sword attack logic: initiation, duration, hitbox calculation, and damage dealing.
/// Sword attack is a 12-frame thrust extending one tile (16px) in the facing direction.
/// </summary>
public static class PlayerCombat
{
    public const int AttackDuration = 12;
    public const int SwordDamage = 1; // Wooden sword base damage

    /// <summary>
    /// Updates combat state for one frame.
    /// </summary>
    public static void Update(PlayerState player, InputState input, List<EnemyInstance> enemies)
    {
        // TODO: implement
        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns the sword hitbox rectangle based on player position and facing direction.
    /// </summary>
    public static Rectangle GetSwordHitbox(PlayerState player)
    {
        // TODO: implement
        throw new NotImplementedException();
    }
}
