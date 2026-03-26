using System.Drawing;
using ZeldaGame.Data;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Manages enemy instances and projectiles for the current screen.
/// Drives per-enemy AI updates and handles enemy projectile lifecycle.
/// </summary>
public sealed class EnemyManager
{
    /// <summary>Active enemy instances for the current screen.</summary>
    public List<EnemyInstance> Enemies { get; private set; } = new();

    /// <summary>Active enemy-fired projectiles (rocks, arrows, fireballs, etc.).</summary>
    public List<EnemyProjectile> EnemyProjectiles { get; } = new();

    /// <summary>Drop counter for deterministic NES-faithful item drops.</summary>
    public DropCounter DropCounter { get; } = new();

    /// <summary>Decoder enemy placement data (loaded by GameDataLoader).</summary>
    public EnemiesFile? EnemyData { get; set; }

    /// <summary>
    /// Loads enemies for a given screen from decoder placement data.
    /// Creates instances with curated stats and assigns AI controllers.
    /// </summary>
    public void LoadForScreen(int screenId)
    {
        Enemies.Clear();
        EnemyProjectiles.Clear();

        var spawned = EnemySpawner.LoadForScreen(screenId, EnemyData);
        foreach (var enemy in spawned)
        {
            AssignAI(enemy);
            Enemies.Add(enemy);
        }
    }

    /// <summary>
    /// Adds a test/placeholder enemy at the given position.
    /// Preserves Phase 2 API for existing code compatibility.
    /// </summary>
    public void AddEnemy(int x, int y, int hp, int contactDamage, int spriteId = 0)
    {
        var enemy = new EnemyInstance
        {
            X = x,
            Y = y,
            HP = hp,
            MaxHP = hp,
            ContactDamage = contactDamage,
            SpriteId = spriteId,
            IsAlive = true
        };
        Enemies.Add(enemy);
    }

    /// <summary>
    /// Updates all enemy AI and projectiles for one frame.
    /// </summary>
    public void UpdateAll(PlayerState player, CollisionMap collision)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            var enemy = Enemies[i];
            if (!enemy.IsAlive) continue;

            // Update stun timer
            if (enemy.StunTimer > 0)
            {
                enemy.StunTimer--;
                continue; // Stunned enemies don't act
            }

            // Update hit flash
            if (enemy.HitFlashTimer > 0)
                enemy.HitFlashTimer--;

            // Run AI
            if (enemy.AI != null)
            {
                enemy.AI.Update(player, collision);

                // Collect spawned projectiles
                if (enemy.AI.PendingProjectiles.Count > 0)
                {
                    EnemyProjectiles.AddRange(enemy.AI.PendingProjectiles);
                    enemy.AI.PendingProjectiles.Clear();
                }
            }
        }

        // Update enemy projectiles
        for (int i = EnemyProjectiles.Count - 1; i >= 0; i--)
        {
            EnemyProjectiles[i].Update();
            if (!EnemyProjectiles[i].IsActive)
                EnemyProjectiles.RemoveAt(i);
        }
    }

    /// <summary>
    /// Removes dead enemies from the list.
    /// </summary>
    public void CleanupDead()
    {
        Enemies.RemoveAll(e => !e.IsAlive);
    }

    /// <summary>
    /// Checks enemy projectile hits against the player.
    /// </summary>
    public void CheckProjectileHits(PlayerState player)
    {
        if (player.InvincibilityTimer > 0) return;

        var playerRect = new Rectangle(player.X, player.Y, 16, 16);

        for (int i = 0; i < EnemyProjectiles.Count; i++)
        {
            var proj = EnemyProjectiles[i];
            if (!proj.IsActive) continue;

            if (playerRect.IntersectsWith(proj.GetHitbox()))
            {
                player.HP -= proj.Damage;
                player.InvincibilityTimer = 48;
                proj.IsActive = false;
                return; // Only one hit per frame
            }
        }
    }

    /// <summary>
    /// Assigns the appropriate AI controller based on enemy type.
    /// Override this method or extend for dungeon/boss AI types.
    /// </summary>
    private static void AssignAI(EnemyInstance enemy)
    {
        // AI assignment will be done in Task 2 when overworld AI classes are created.
        // For now, leave AI null (enemies will be static).
    }
}
