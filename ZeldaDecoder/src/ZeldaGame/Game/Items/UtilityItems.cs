using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Items;

/// <summary>
/// Handles utility item activation in the correct contexts.
/// Raft: activates on dock tiles. Ladder: bridges single-tile gaps.
/// Recorder: warps between dungeons. Power bracelet: pushes certain rocks.
/// </summary>
public static class UtilityItems
{
    /// <summary>
    /// Checks if raft should activate. Player must be on a dock tile
    /// (Special collision type adjacent to water) and have the raft.
    /// Returns true if raft activated and player should move across water.
    /// </summary>
    public static bool CheckRaft(PlayerState player, CollisionMap collision)
    {
        if (!player.Inventory.HasRaft) return false;

        // Check if player is on a dock tile (Special type next to water)
        int gx = player.X / CollisionMap.MetatileSize;
        int gy = player.Y / CollisionMap.MetatileSize;

        if (collision[gx, gy] != CollisionType.Special) return false;

        // Check that facing direction has water
        int checkX = gx, checkY = gy;
        switch (player.Facing)
        {
            case Engine.Direction.Up:    checkY--; break;
            case Engine.Direction.Down:  checkY++; break;
            case Engine.Direction.Left:  checkX--; break;
            case Engine.Direction.Right: checkX++; break;
        }

        return collision[checkX, checkY] == CollisionType.Water;
    }

    /// <summary>
    /// Checks if ladder should activate. Player must be adjacent to a single-tile
    /// gap (water) and have the ladder. Bridges the gap temporarily.
    /// Returns true if ladder activated.
    /// </summary>
    public static bool CheckLadder(PlayerState player, CollisionMap collision)
    {
        if (!player.Inventory.HasLadder) return false;

        // Check tile ahead in facing direction
        int gx = player.X / CollisionMap.MetatileSize;
        int gy = player.Y / CollisionMap.MetatileSize;

        int checkX = gx, checkY = gy;
        switch (player.Facing)
        {
            case Engine.Direction.Up:    checkY--; break;
            case Engine.Direction.Down:  checkY++; break;
            case Engine.Direction.Left:  checkX--; break;
            case Engine.Direction.Right: checkX++; break;
        }

        if (collision[checkX, checkY] == CollisionType.Water)
        {
            // Temporarily bridge the gap
            collision[checkX, checkY] = CollisionType.Walkable;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Uses the recorder to warp between dungeons.
    /// Returns the dungeon number to warp to, or -1 if not usable.
    /// </summary>
    public static int UseRecorder(PlayerState player)
    {
        if (!player.Inventory.HasRecorder) return -1;

        // Recorder cycles through visited dungeons
        // Implementation will be expanded when dungeon progression is added
        return -1;
    }

    /// <summary>
    /// Checks if power bracelet can push the rock/block ahead.
    /// Returns true if push activated.
    /// </summary>
    public static bool CheckPowerBracelet(PlayerState player, CollisionMap collision)
    {
        if (!player.Inventory.HasPowerBracelet) return false;

        // Check tile ahead for pushable block
        int gx = player.X / CollisionMap.MetatileSize;
        int gy = player.Y / CollisionMap.MetatileSize;

        int checkX = gx, checkY = gy;
        switch (player.Facing)
        {
            case Engine.Direction.Up:    checkY--; break;
            case Engine.Direction.Down:  checkY++; break;
            case Engine.Direction.Left:  checkX--; break;
            case Engine.Direction.Right: checkX++; break;
        }

        // Special tiles are pushable with power bracelet
        if (collision[checkX, checkY] == CollisionType.Special)
        {
            collision[checkX, checkY] = CollisionType.Walkable;
            return true;
        }

        return false;
    }
}
