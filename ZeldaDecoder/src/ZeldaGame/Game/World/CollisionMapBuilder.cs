using ZeldaGame.Data;

namespace ZeldaGame.Game.World;

/// <summary>
/// Builds a CollisionMap from screen metatile data by looking up each metatile's
/// collision type from the metatile definitions.
/// </summary>
public static class CollisionMapBuilder
{
    /// <summary>
    /// Creates a 16x11 collision grid from the screen's metatile grid and metatile definitions.
    /// </summary>
    public static CollisionMap BuildFromScreen(ScreenEntry screen, MetatileData metatiles)
    {
        var map = new CollisionMap();

        for (int col = 0; col < CollisionMap.GridWidth; col++)
        {
            for (int row = 0; row < CollisionMap.GridHeight; row++)
            {
                int metatileId = screen.GetMetatile(col, row);
                var def = metatiles.GetDefinition(metatileId);

                if (def != null)
                {
                    map[col, row] = def.Collision;
                }
                else
                {
                    // Unknown metatile: treat as solid (safe default)
                    map[col, row] = CollisionType.Solid;
                }
            }
        }

        return map;
    }
}
