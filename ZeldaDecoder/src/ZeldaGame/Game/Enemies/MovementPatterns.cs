using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Static movement pattern helpers for enemy AI.
/// These provide reusable movement calculations that AI classes compose.
/// </summary>
public static class MovementPatterns
{
    /// <summary>
    /// Random walk: pick a random direction every N frames, move grid-aligned.
    /// Returns the new facing direction.
    /// </summary>
    public static Direction RandomWalk(EnemyInstance enemy, int changeInterval)
    {
        enemy.ObjectTimer--;
        if (enemy.ObjectTimer <= 0)
        {
            enemy.ObjectTimer = changeInterval + Random.Shared.Next(changeInterval);
            return Random.Shared.Next(4) switch
            {
                0 => Direction.Up,
                1 => Direction.Down,
                2 => Direction.Left,
                _ => Direction.Right
            };
        }
        return enemy.Facing;
    }

    /// <summary>
    /// Chase player: move in the axis with the larger delta.
    /// Returns the direction toward the player.
    /// </summary>
    public static Direction ChasePlayer(EnemyInstance enemy, PlayerState player)
    {
        int dx = player.X - enemy.X;
        int dy = player.Y - enemy.Y;

        if (Math.Abs(dx) >= Math.Abs(dy))
            return dx >= 0 ? Direction.Right : Direction.Left;
        else
            return dy >= 0 ? Direction.Down : Direction.Up;
    }

    /// <summary>
    /// Parabolic jump arc for Tektites.
    /// Returns (deltaX, deltaY) for this frame.
    /// velocityY should start negative (jumping up) and increase each frame.
    /// </summary>
    public static (int dx, int dy) JumpArc(int velocityX, ref int velocityY, int gravity = 1)
    {
        int dx = velocityX;
        int dy = velocityY;
        velocityY += gravity;
        return (dx, dy);
    }

    /// <summary>
    /// Burrow cycle state machine for Leevers.
    /// Returns true when the enemy should be visible/vulnerable.
    /// </summary>
    public static bool BurrowCycle(EnemyInstance enemy, int undergroundDuration, int surfaceDuration, ref bool isSurfaced)
    {
        enemy.ObjectTimer--;
        if (enemy.ObjectTimer <= 0)
        {
            isSurfaced = !isSurfaced;
            enemy.ObjectTimer = isSurfaced ? surfaceDuration : undergroundDuration;
        }
        return isSurfaced;
    }

    /// <summary>
    /// Teleport pattern for Zoras/Wizzrobes.
    /// Returns true when the enemy should be visible/active.
    /// </summary>
    public static bool TeleportCycle(EnemyInstance enemy, int hiddenDuration, int visibleDuration, ref bool isVisible)
    {
        enemy.ObjectTimer--;
        if (enemy.ObjectTimer <= 0)
        {
            isVisible = !isVisible;
            enemy.ObjectTimer = isVisible ? visibleDuration : hiddenDuration;
        }
        return isVisible;
    }
}
