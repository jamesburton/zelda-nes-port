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

    /// <summary>
    /// Creates a 16x11 collision grid from a dungeon room.
    /// Dungeon rooms are 12x7 metatiles centered with 32px (2 metatile) borders.
    /// Border cells are solid walls; interior uses metatile collision types.
    /// Door openings in the border are marked walkable.
    /// </summary>
    public static CollisionMap BuildFromRoom(RoomEntry room, MetatileData metatiles)
    {
        var map = new CollisionMap();

        // Fill entire grid as solid (border walls)
        map.Fill(CollisionType.Solid);

        // Map room interior (12x7) starting at grid offset (2, 2)
        // Border is 32px = 2 metatiles on each side
        const int offsetCol = 2;
        const int offsetRow = 2;

        for (int col = 0; col < RoomRenderer.RoomCols; col++)
        {
            for (int row = 0; row < RoomRenderer.RoomRows; row++)
            {
                int metatileId = room.GetMetatile(col, row);
                var def = metatiles.GetDefinition(metatileId);

                int gridCol = offsetCol + col;
                int gridRow = offsetRow + row;

                if (gridCol < CollisionMap.GridWidth && gridRow < CollisionMap.GridHeight)
                {
                    map[gridCol, gridRow] = def?.Collision ?? CollisionType.Walkable;
                }
            }
        }

        // Open door walkable areas in the border
        if (room.DoorStates != null)
        {
            // North door: centered horizontally at row 0-1, cols 7-8
            if (room.DoorStates.North != "Wall")
            {
                map[7, 0] = CollisionType.Walkable;
                map[8, 0] = CollisionType.Walkable;
                map[7, 1] = CollisionType.Walkable;
                map[8, 1] = CollisionType.Walkable;
            }

            // South door: centered horizontally at row 9-10, cols 7-8
            if (room.DoorStates.South != "Wall")
            {
                map[7, 9] = CollisionType.Walkable;
                map[8, 9] = CollisionType.Walkable;
                map[7, 10] = CollisionType.Walkable;
                map[8, 10] = CollisionType.Walkable;
            }

            // West door: centered vertically at col 0-1, rows 4-5
            if (room.DoorStates.West != "Wall")
            {
                map[0, 4] = CollisionType.Walkable;
                map[1, 4] = CollisionType.Walkable;
                map[0, 5] = CollisionType.Walkable;
                map[1, 5] = CollisionType.Walkable;
            }

            // East door: centered vertically at col 14-15, rows 4-5
            if (room.DoorStates.East != "Wall")
            {
                map[14, 4] = CollisionType.Walkable;
                map[15, 4] = CollisionType.Walkable;
                map[14, 5] = CollisionType.Walkable;
                map[15, 5] = CollisionType.Walkable;
            }
        }

        return map;
    }
}
