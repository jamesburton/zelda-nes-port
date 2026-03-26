using System.Drawing;
using ZeldaGame.Data;
using ZeldaGame.Game.Enemies.Dungeon;
using ZeldaGame.Game.Enemies.Overworld;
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

    /// <summary>Initial enemy count when room was loaded (for shutter door tracking).</summary>
    public int InitialEnemyCount { get; private set; }

    /// <summary>Callback invoked when an enemy is killed. Parameters: (EnemyInstance killed, int aliveCount).</summary>
    public Action<EnemyInstance, int>? OnEnemyKilled { get; set; }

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
        InitialEnemyCount = Enemies.Count;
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
    /// Removes dead enemies from the list and fires OnEnemyKilled for newly dead enemies.
    /// </summary>
    public void CleanupDead()
    {
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            if (!Enemies[i].IsAlive)
            {
                var dead = Enemies[i];
                Enemies.RemoveAt(i);
                DropCounter.OnEnemyKilled(dead.DropGroup, false);
                int aliveCount = Enemies.Count(e => e.IsAlive);
                OnEnemyKilled?.Invoke(dead, aliveCount);
            }
        }
    }

    /// <summary>
    /// Returns the count of currently alive enemies.
    /// </summary>
    public int AliveEnemyCount => Enemies.Count(e => e.IsAlive);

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
    /// Supports all overworld enemy types. Dungeon/boss AI added in later plans.
    /// </summary>
    private static void AssignAI(EnemyInstance enemy)
    {
        enemy.AI = enemy.TypeId switch
        {
            "RedOctorok" => new OctorokAI(enemy, isBlue: false),
            "BlueOctorok" => new OctorokAI(enemy, isBlue: true),
            "RedMoblin" => new MoblinAI(enemy, isBlue: false),
            "BlueMoblin" => new MoblinAI(enemy, isBlue: true),
            "RedTektite" => new TektiteAI(enemy, isBlue: false),
            "BlueTektite" => new TektiteAI(enemy, isBlue: true),
            "RedLeever" => new LeeverAI(enemy, isBlue: false),
            "BlueLeever" => new LeeverAI(enemy, isBlue: true),
            "Zora" => new ZoraAI(enemy),
            "RedLynel" => new LynelAI(enemy, isBlue: false),
            "BlueLynel" => new LynelAI(enemy, isBlue: true),
            "Peahat" => new PeahatAI(enemy),
            "Armos" => new ArmosAI(enemy),
            "Ghini" => new GhiniAI(enemy, isLeader: true),

            // Dungeon enemies
            "Stalfos" => new StalfosAI(enemy),
            "RedDarknut" => new DarknutAI(enemy, isBlue: false),
            "BlueDarknut" => new DarknutAI(enemy, isBlue: true),
            "RedWizzrobe" => new WizzrobeAI(enemy, isBlue: false),
            "BlueWizzrobe" => new WizzrobeAI(enemy, isBlue: true),
            "RedGoriya" or "Goriya" => new GoriyaAI(enemy, isBlue: false),
            "BlueGoriya" => new GoriyaAI(enemy, isBlue: true),
            "Gibdo" => new GibdoAI(enemy),
            "LikeLike" => new LikeLikeAI(enemy),
            "Keese" => new KeeseAI(enemy),
            "Gel" => new GelZolAI(enemy, isZol: false),
            "Zol" => new GelZolAI(enemy, isZol: true),
            "Rope" => new RopeAI(enemy),
            "Vire" => new VireAI(enemy),
            "PolsVoice" => new PolsVoiceAI(enemy),
            "Wallmaster" => new WallmasterAI(enemy),
            "Bubble" => new BubbleAI(enemy, isBlue: false),
            "BlueBubble" => new BubbleAI(enemy, isBlue: true),
            "Lanmola" => new LanmolaAI(enemy),
            "Moldorm" => new MoldormAI(enemy),
            _ => null // Boss/special AI added in later plans
        };
    }
}
