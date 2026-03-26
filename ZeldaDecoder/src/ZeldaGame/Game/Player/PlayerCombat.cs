using System.Drawing;
using ZeldaGame.Audio;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Weapons;

namespace ZeldaGame.Game.Player;

/// <summary>
/// Handles sword attack logic and B-button weapon system integration.
/// B-button (Z/J key): sword swing (12-frame thrust). At full HP, sword swing
/// also fires a sword beam projectile.
/// A-button (X/K key): fires equipped item weapon via WeaponSystem.
/// </summary>
public static class PlayerCombat
{
    public const int AttackDuration = 12;
    public const int SwordDamage = 1; // Wooden sword base damage

    /// <summary>
    /// Updates combat state for one frame.
    /// B-button: sword swing. A-button: use equipped item.
    /// </summary>
    public static void Update(PlayerState player, InputState input, List<EnemyInstance> enemies)
    {
        Update(player, input, enemies, null, 0);
    }

    /// <summary>
    /// Updates combat state with weapon system integration.
    /// B-button: sword swing (fires sword beam at full HP).
    /// A-button: fires equipped item weapon via WeaponSystem.
    /// </summary>
    public static void Update(PlayerState player, InputState input, List<EnemyInstance> enemies,
        WeaponSystem? weaponSystem, int currentScreenId)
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
            // Start new sword attack
            player.IsAttacking = true;
            player.AttackFrame = 0;
            player.HitEnemiesThisSwing.Clear();

            // SFX: sword swing
            AudioManager.Instance?.PlaySfx(SfxId.SwordSwing);

            // Check hits immediately on first frame
            CheckHits(player, enemies);

            // Fire sword beam at full HP (NES: beam extends from sword swing)
            if (weaponSystem != null && player.HP == player.MaxHP && player.Inventory.SwordLevel > 0)
            {
                AudioManager.Instance?.PlaySfx(SfxId.SwordBeam);
                weaponSystem.FireSwordBeam(player);
            }
        }

        // A-button: fire equipped item weapon
        if (input.IsButtonDown(NesButton.A) && !player.IsAttacking && weaponSystem != null)
        {
            FireEquippedWeapon(player, weaponSystem, currentScreenId);
        }
    }

    /// <summary>
    /// Fires the weapon currently equipped on the B-item slot via the A button.
    /// Checks that player has the required item and ammo before firing.
    /// </summary>
    private static void FireEquippedWeapon(PlayerState player, WeaponSystem weaponSystem, int screenId)
    {
        var inv = player.Inventory;
        switch (inv.EquippedBItem)
        {
            case ItemId.Boomerang:
                if (inv.HasBoomerang)
                    weaponSystem.FireBoomerang(player, isMagical: false);
                break;

            case ItemId.MagicalBoomerang:
                if (inv.HasMagicalBoomerang)
                    weaponSystem.FireBoomerang(player, isMagical: true);
                break;

            case ItemId.Bomb:
                if (inv.ConsumeBomb())
                    weaponSystem.PlaceBomb(player);
                break;

            case ItemId.Bow:
            case ItemId.Arrow:
                if (inv.HasBow && inv.ConsumeRupee())
                    weaponSystem.FireArrow(player, isSilver: false);
                break;

            case ItemId.SilverArrow:
                if (inv.HasBow && inv.ConsumeRupee())
                    weaponSystem.FireArrow(player, isSilver: true);
                break;

            case ItemId.BlueCandle:
                if (inv.HasBlueCandle)
                    weaponSystem.FireCandle(player, isRed: false, screenId);
                break;

            case ItemId.RedCandle:
                if (inv.HasRedCandle)
                    weaponSystem.FireCandle(player, isRed: true, screenId);
                break;

            case ItemId.Wand:
                if (inv.HasWand)
                    weaponSystem.FireWand(player, inv.HasBook);
                break;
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
                // Deal damage based on sword level
                int damage = player.Inventory.SwordLevel switch
                {
                    3 => WeaponDamage.MagicalSword,
                    2 => WeaponDamage.WhiteSword,
                    _ => WeaponDamage.WoodenSword
                };
                enemy.HP -= damage;
                if (enemy.HP <= 0)
                {
                    enemy.IsAlive = false;
                    AudioManager.Instance?.PlaySfx(SfxId.EnemyDeath);
                }
                else
                {
                    AudioManager.Instance?.PlaySfx(SfxId.EnemyHit);
                }
                enemy.HitFlashTimer = 8; // Visual feedback

                // Mark as hit this swing
                player.HitEnemiesThisSwing.Add(enemy.Id);
            }
        }
    }
}
