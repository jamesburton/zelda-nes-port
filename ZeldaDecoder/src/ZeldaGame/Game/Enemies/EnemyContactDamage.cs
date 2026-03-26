using System.Drawing;
using ZeldaGame.Audio;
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
    public const int InvincibilityDuration = 48; // ~0.8 seconds at 60fps
    public const int KnockbackFrames = 4;
    private const int PlayerHitboxSize = 16;

    /// <summary>
    /// Checks all alive enemies for contact with player. Applies damage, knockback, and invincibility.
    /// Only one enemy can deal contact damage per check (first overlap found).
    /// </summary>
    public static void CheckContactDamage(PlayerState player, List<EnemyInstance> enemies, CollisionMap collision)
    {
        // No damage during invincibility
        if (player.InvincibilityTimer > 0) return;

        var playerRect = new Rectangle(player.X, player.Y, PlayerHitboxSize, PlayerHitboxSize);

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;

            var enemyRect = new Rectangle(enemy.X, enemy.Y, EnemyInstance.HitboxSize, EnemyInstance.HitboxSize);

            if (playerRect.IntersectsWith(enemyRect))
            {
                // Apply damage
                player.HP -= enemy.ContactDamage;

                // SFX: Link takes damage
                AudioManager.Instance?.PlaySfx(SfxId.LinkDamage);

                // Set invincibility
                player.InvincibilityTimer = InvincibilityDuration;

                // Calculate knockback direction (away from enemy center)
                int playerCenterX = player.X + PlayerHitboxSize / 2;
                int playerCenterY = player.Y + PlayerHitboxSize / 2;
                int enemyCenterX = enemy.X + EnemyInstance.HitboxSize / 2;
                int enemyCenterY = enemy.Y + EnemyInstance.HitboxSize / 2;

                int diffX = playerCenterX - enemyCenterX;
                int diffY = playerCenterY - enemyCenterY;

                // Choose knockback axis based on larger difference
                if (Math.Abs(diffX) >= Math.Abs(diffY))
                {
                    player.KnockbackDirection = diffX >= 0 ? Direction.Right : Direction.Left;
                }
                else
                {
                    player.KnockbackDirection = diffY >= 0 ? Direction.Down : Direction.Up;
                }

                player.KnockbackTimer = KnockbackFrames;

                // Only one enemy deals damage per frame
                return;
            }
        }
    }
}
