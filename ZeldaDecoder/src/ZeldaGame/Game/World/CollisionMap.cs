namespace ZeldaGame.Game.World;

/// <summary>
/// Collision types matching NES Zelda metatile collision behavior.
/// </summary>
public enum CollisionType
{
    Walkable,
    Solid,
    Water,
    Ladder,
    Stairs,
    Cave,
    Special
}

/// <summary>
/// Stores collision data for one screen as a grid of metatile collision types.
/// Each metatile is 16x16 pixels. The game area is 256x176 pixels (below 56px HUD),
/// giving a 16x11 grid of metatiles.
/// </summary>
public sealed class CollisionMap
{
    public const int MetatileSize = 16;
    public const int GridWidth = 16;   // 256 / 16
    public const int GridHeight = 11;  // 176 / 16

    private readonly CollisionType[,] _grid = new CollisionType[GridWidth, GridHeight];

    /// <summary>
    /// Gets or sets the collision type at the given metatile grid coordinate.
    /// </summary>
    public CollisionType this[int gridX, int gridY]
    {
        get
        {
            if (gridX < 0 || gridX >= GridWidth || gridY < 0 || gridY >= GridHeight)
                return CollisionType.Solid; // Out of bounds = solid
            return _grid[gridX, gridY];
        }
        set
        {
            if (gridX >= 0 && gridX < GridWidth && gridY >= 0 && gridY < GridHeight)
                _grid[gridX, gridY] = value;
        }
    }

    /// <summary>
    /// Checks if the given pixel position overlaps a solid or water metatile.
    /// </summary>
    public bool IsSolid(int pixelX, int pixelY)
    {
        // Negative pixel coords are out of bounds (solid)
        if (pixelX < 0 || pixelY < 0) return true;

        int gx = pixelX / MetatileSize;
        int gy = pixelY / MetatileSize;
        var type = this[gx, gy];
        return type == CollisionType.Solid || type == CollisionType.Water;
    }

    /// <summary>
    /// Checks if a 16x16 hitbox at (x, y) would overlap any solid metatile.
    /// Checks all 4 corners of the hitbox.
    /// </summary>
    public bool IsBlocked(int x, int y, int width = 16, int height = 16)
    {
        // Check all 4 corners
        return IsSolid(x, y)                          // Top-left
            || IsSolid(x + width - 1, y)              // Top-right
            || IsSolid(x, y + height - 1)             // Bottom-left
            || IsSolid(x + width - 1, y + height - 1); // Bottom-right
    }

    /// <summary>
    /// Fills all metatiles with the specified collision type.
    /// </summary>
    public void Fill(CollisionType type)
    {
        for (int x = 0; x < GridWidth; x++)
            for (int y = 0; y < GridHeight; y++)
                _grid[x, y] = type;
    }
}
