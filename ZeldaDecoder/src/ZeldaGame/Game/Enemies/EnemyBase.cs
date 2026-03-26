using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Abstract base class for all enemy AI types.
/// Provides shared movement helpers (wander, chase, fire projectile)
/// and the Update contract called per frame by EnemyManager.
/// Uses subpixel movement matching NES pattern (speed/256 per tick, 4 ticks per frame).
/// </summary>
public abstract class EnemyBase
{
    public EnemyInstance Instance { get; }

    /// <summary>
    /// Enemy projectiles spawned this frame (rocks, arrows, fireballs, etc.).
    /// EnemyManager collects these after each Update call.
    /// </summary>
    public List<EnemyProjectile> PendingProjectiles { get; } = new();

    protected EnemyBase(EnemyInstance instance)
    {
        Instance = instance;
    }

    /// <summary>
    /// Update AI state for one frame. Called by EnemyManager.UpdateAll().
    /// </summary>
    public abstract void Update(PlayerState player, CollisionMap collision);

    // --- Shared movement helpers ---

    /// <summary>
    /// Random-direction grid-aligned movement. Changes direction every directionInterval frames.
    /// </summary>
    protected void Wander(CollisionMap collision, int directionInterval = 32)
    {
        Instance.ObjectTimer--;
        if (Instance.ObjectTimer <= 0)
        {
            Instance.Facing = RandomDirection();
            Instance.ObjectTimer = directionInterval + Random.Shared.Next(directionInterval);
        }

        MoveInFacing(collision);
    }

    /// <summary>
    /// Move toward the player on the axis with the larger delta.
    /// </summary>
    protected void ChasePlayer(PlayerState player, CollisionMap collision)
    {
        int dx = player.X - Instance.X;
        int dy = player.Y - Instance.Y;

        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            Instance.Facing = dx >= 0 ? Direction.Right : Direction.Left;
        }
        else
        {
            Instance.Facing = dy >= 0 ? Direction.Down : Direction.Up;
        }

        MoveInFacing(collision);
    }

    /// <summary>
    /// Fires an enemy projectile in the given direction.
    /// Projectile is added to PendingProjectiles for EnemyManager to collect.
    /// </summary>
    protected void FireProjectile(Direction direction, int speed, int damage = 1, string projectileType = "rock")
    {
        PendingProjectiles.Add(new EnemyProjectile
        {
            X = Instance.X,
            Y = Instance.Y,
            Direction = direction,
            Speed = speed,
            Damage = damage,
            ProjectileType = projectileType,
            IsActive = true
        });
    }

    /// <summary>
    /// Move instance in its facing direction using subpixel movement.
    /// NES pattern: speed added to subpixel accum, when >= 256 move 1 pixel.
    /// 4 ticks per frame for NES-faithful movement.
    /// </summary>
    protected void MoveInFacing(CollisionMap collision)
    {
        int speed = Instance.Speed * 96; // 96/256 per tick base (matches player)

        for (int tick = 0; tick < 4; tick++)
        {
            int newX = Instance.X;
            int newY = Instance.Y;
            int subX = Instance.SubX;
            int subY = Instance.SubY;

            switch (Instance.Facing)
            {
                case Direction.Right:
                    subX += speed;
                    newX += subX / 256;
                    subX %= 256;
                    break;
                case Direction.Left:
                    subX -= speed;
                    if (subX < 0) { newX += (subX - 255) / 256; subX = ((subX % 256) + 256) % 256; }
                    else { newX += subX / 256; subX %= 256; }
                    break;
                case Direction.Down:
                    subY += speed;
                    newY += subY / 256;
                    subY %= 256;
                    break;
                case Direction.Up:
                    subY -= speed;
                    if (subY < 0) { newY += (subY - 255) / 256; subY = ((subY % 256) + 256) % 256; }
                    else { newY += subY / 256; subY %= 256; }
                    break;
            }

            // Only move if destination is walkable
            if (!collision.IsBlocked(newX, newY))
            {
                Instance.X = newX;
                Instance.Y = newY;
                Instance.SubX = subX;
                Instance.SubY = subY;
                Instance.IsMoving = true;
            }
            else
            {
                Instance.IsMoving = false;
            }
        }

        // Update animation
        Instance.AnimationTimer++;
        if (Instance.AnimationTimer >= 8)
        {
            Instance.AnimationTimer = 0;
            Instance.AnimationFrame = (Instance.AnimationFrame + 1) % 2;
        }
    }

    /// <summary>
    /// Move directly toward a target position (non-grid-aligned, for Tektites etc.).
    /// </summary>
    protected void MoveToward(int targetX, int targetY, int pixelSpeed)
    {
        int dx = targetX - Instance.X;
        int dy = targetY - Instance.Y;

        if (dx != 0) Instance.X += dx > 0 ? Math.Min(pixelSpeed, dx) : Math.Max(-pixelSpeed, dx);
        if (dy != 0) Instance.Y += dy > 0 ? Math.Min(pixelSpeed, dy) : Math.Max(-pixelSpeed, dy);
    }

    protected static Direction RandomDirection()
    {
        return Random.Shared.Next(4) switch
        {
            0 => Direction.Up,
            1 => Direction.Down,
            2 => Direction.Left,
            _ => Direction.Right
        };
    }
}
