using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Ganon - Final boss of Dungeon 9.
/// INVISIBLE. Moves in figure-8 pattern (4 blocks then 90-degree turn).
/// Hitting with sword makes briefly visible (~32 frames).
/// Need cumulative sword hits: 4 Magical / 8 White / 16 Wooden.
/// When hit threshold reached: turns red (visible). MUST hit with Silver Arrow to kill.
/// Any non-Silver-Arrow hit on red Ganon = no effect.
/// Immune to all weapons except Sword (for revealing) and Silver Arrow (for killing).
/// </summary>
public sealed class GanonAI : BossBase
{
    /// <summary>Whether Ganon is currently visible.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>Frames remaining of visibility after sword hit.</summary>
    public int RevealTimer { get; private set; }
    private const int RevealDuration = 32;

    /// <summary>Cumulative sword damage dealt (tracks progress toward final phase).</summary>
    public int RevealHits { get; private set; }

    /// <summary>Whether Ganon is in the final phase (visible, only Silver Arrow kills).</summary>
    public bool InFinalPhase { get; private set; }

    /// <summary>Whether Ganon dropped the Triforce of Power.</summary>
    public bool DroppedTriforcePower { get; private set; }

    // Figure-8 movement
    private int _moveSteps;
    private const int StepsPerSegment = 4 * 16; // 4 blocks * 16 pixels
    private int _segmentCount;

    // Fireball timer
    private int _fireTimer = 90;

    /// <summary>Required cumulative sword damage to enter final phase.</summary>
    private readonly int _revealThreshold;

    public GanonAI(EnemyInstance instance, int dungeonNumber) : base(instance, dungeonNumber)
    {
        IsVisible = false;
        _revealThreshold = instance.HP; // HP represents total sword damage needed
        Instance.Facing = Direction.Right;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        // Reveal timer countdown
        if (RevealTimer > 0)
        {
            RevealTimer--;
            if (RevealTimer <= 0 && !InFinalPhase)
                IsVisible = false;
        }

        // Figure-8 movement pattern
        int speed = 1;
        switch (Instance.Facing)
        {
            case Direction.Right: Instance.X += speed; break;
            case Direction.Left: Instance.X -= speed; break;
            case Direction.Down: Instance.Y += speed; break;
            case Direction.Up: Instance.Y -= speed; break;
        }

        _moveSteps++;
        if (_moveSteps >= StepsPerSegment)
        {
            _moveSteps = 0;
            _segmentCount++;

            // Figure-8: alternating CW/CCW turns
            Instance.Facing = (_segmentCount % 8) switch
            {
                0 => Direction.Right,
                1 => Direction.Down,
                2 => Direction.Left,
                3 => Direction.Down,
                4 => Direction.Left,
                5 => Direction.Up,
                6 => Direction.Right,
                7 => Direction.Up,
                _ => Direction.Right
            };
        }

        // Keep in room bounds
        Instance.X = Math.Clamp(Instance.X, 16, 224);
        Instance.Y = Math.Clamp(Instance.Y, 16, 160);

        // Fire projectiles from current position
        _fireTimer--;
        if (_fireTimer <= 0)
        {
            FireFromPosition(player);
            _fireTimer = 60 + Random.Shared.Next(60);
        }
    }

    /// <summary>
    /// Override: Complex damage rules for Ganon.
    /// Before final phase: only sword reveals and accumulates hits.
    /// In final phase: only Silver Arrow kills.
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;

        if (InFinalPhase)
        {
            // Only Silver Arrow kills in final phase
            if (weaponType == "SilverArrow")
            {
                Instance.HP = 0;
                Instance.IsAlive = false;
                DroppedTriforcePower = true;
                OnDefeated();
                return true;
            }
            return false; // Everything else bounces off
        }

        // Before final phase: only sword counts
        if (weaponType != "Sword")
            return false;

        // Sword hit: reveal briefly and accumulate hits
        IsVisible = true;
        RevealTimer = RevealDuration;
        RevealHits += damage;

        if (RevealHits >= _revealThreshold)
        {
            InFinalPhase = true;
            IsVisible = true; // Permanently visible in final phase
        }

        return true;
    }

    private void FireFromPosition(PlayerState player)
    {
        // Fire fireball toward player
        PendingProjectiles.Add(new EnemyProjectile
        {
            X = Instance.X,
            Y = Instance.Y,
            Speed = 2,
            Damage = 2,
            ProjectileType = "fireball",
            IsActive = true,
            TargetX = player.X,
            TargetY = player.Y
        });
    }
}
