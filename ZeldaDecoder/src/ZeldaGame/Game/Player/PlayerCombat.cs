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
    /// If B is pressed and not already attacking, starts a new attack.
    /// During attack, increments frame counter and checks sword hitbox against enemies.
    /// After 12 frames, ends attack.
    /// </summary>
    public static void Update(PlayerState player, InputState input, List<EnemyInstance> enemies)
    {
        if (player.IsAttacking)
        {
            // Progress existing attack
            player.AttackFrame++;

            // Check hits on each frame during attack
            CheckHits(player, enemies);

            if (player.AttackFrame >= AttackDuration)
            {
                // End attack
                player.IsAttacking = false;
                player.AttackFrame = 0;
                player.HitEnemiesThisSwing.Clear();
            }
        }
        else if (input.IsButtonDown(NesButton.B))
        {
            // Start new attack
            player.IsAttacking = true;
            player.AttackFrame = 0;
            player.HitEnemiesThisSwing.Clear();

            // Check hits immediately on first frame
            CheckHits(player, enemies);
        }
    }

    /// <summary>
    /// Returns the sword hitbox rectangle based on player position and facing direction.
    /// Horizontal: 16x8 extending one tile from player.
    /// Vertical: 8x16 extending one tile from player.
    /// </summary>
    public static Rectangle GetSwordHitbox(PlayerState player)
    {
        return player.Facing switch
        {
            Direction.Right => new Rectangle(player.X + 16, player.Y + 4, 16, 8),
            Direction.Left => new Rectangle(player.X - 16, player.Y + 4, 16, 8),
            Direction.Down => new Rectangle(player.X + 4, player.Y + 16, 8, 16),
            Direction.Up => new Rectangle(player.X + 4, player.Y - 16, 8, 16),
            _ => Rectangle.Empty
        };
    }

    /// <summary>
    /// Checks sword hitbox against all alive enemies not yet hit this swing.
    /// Deals SwordDamage to each hit enemy and marks them as hit.
    /// </summary>
    private static void CheckHits(PlayerState player, List<EnemyInstance> enemies)
    {
        if (!player.IsAttacking) return;

        var swordRect = GetSwordHitbox(player);

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;
            if (player.HitEnemiesThisSwing.Contains(enemy.Id)) continue;

            // Enemy hitbox is 16x16 at enemy position
            var enemyRect = new Rectangle(enemy.X, enemy.Y, EnemyInstance.HitboxSize, EnemyInstance.HitboxSize);

            if (swordRect.IntersectsWith(enemyRect))
            {
                // Deal damage
                enemy.HP -= SwordDamage;
                if (enemy.HP <= 0)
                {
                    enemy.IsAlive = false;
                }
                enemy.HitFlashTimer = 8; // Visual feedback

                // Mark as hit this swing
                player.HitEnemiesThisSwing.Add(enemy.Id);
            }
        }
    }
}
