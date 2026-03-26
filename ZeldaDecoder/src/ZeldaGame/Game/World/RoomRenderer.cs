using ZeldaGame.Data;
using ZeldaGame.Engine;

namespace ZeldaGame.Game.World;

/// <summary>
/// Door state types for dungeon room rendering.
/// </summary>
public enum DoorState
{
    Wall,
    Open,
    Locked,
    Bombed,
    Shutter
}

/// <summary>
/// Renders dungeon rooms with 12x7 metatile layout, borders, and door states.
/// Dungeon rooms are smaller than overworld screens and centered in the game area.
/// </summary>
public static class RoomRenderer
{
    public const int HudHeight = 56;
    public const int MetatileSize = 16;
    public const int TileSize = 8;

    // Dungeon room inner area: 12 cols x 7 rows
    public const int RoomCols = 12;
    public const int RoomRows = 7;
    public const int RoomPixelWidth = RoomCols * MetatileSize;   // 192
    public const int RoomPixelHeight = RoomRows * MetatileSize;  // 112

    // Border: 2 metatiles (32px) on each side
    public const int BorderSize = 32;

    // Room offset within game area (centered with borders)
    public const int RoomOffsetX = BorderSize; // 32
    public const int RoomOffsetY = BorderSize; // 32 relative to game area top

    // Door position constants (center of each wall)
    public const int DoorWidthMetatiles = 2;
    public const int DoorHeightMetatiles = 2;

    /// <summary>
    /// Renders a dungeon room to the pixel buffer.
    /// Game area starts at Y=56 (below HUD).
    /// Room inner area starts at (32, 56+32) = (32, 88) absolute.
    /// </summary>
    public static void RenderRoom(PixelBuffer buffer, RoomEntry? room, MetatileData metatiles, TileLookup tileLookup)
    {
        if (room == null) return;

        // 1. Render border walls (fill entire game area with dungeon wall)
        RenderBorder(buffer, tileLookup);

        // 2. Render room interior (12x7 metatiles)
        RenderRoomInterior(buffer, room, metatiles, tileLookup);

        // 3. Render doors based on door states
        if (room.DoorStates != null)
        {
            RenderDoors(buffer, room.DoorStates, tileLookup);
        }
    }

    /// <summary>
    /// Renders the dungeon wall border around the room.
    /// Fills the game area padding with dungeon wall tiles.
    /// </summary>
    private static void RenderBorder(PixelBuffer buffer, TileLookup tileLookup)
    {
        int gameAreaTop = HudHeight;

        // Fill entire game area with dark dungeon wall color
        for (int y = gameAreaTop; y < gameAreaTop + 176; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                buffer.SetPixel(x, y, 0x10, 0x10, 0x10, 0xFF);
            }
        }
    }

    /// <summary>
    /// Renders the 12x7 inner room area.
    /// </summary>
    private static void RenderRoomInterior(PixelBuffer buffer, RoomEntry room, MetatileData metatiles, TileLookup tileLookup)
    {
        int startX = RoomOffsetX;
        int startY = HudHeight + RoomOffsetY;

        // Dungeon rooms use a simpler metatile layout based on template
        // For now, use the room's template to determine tile content
        for (int col = 0; col < RoomCols; col++)
        {
            for (int row = 0; row < RoomRows; row++)
            {
                int baseX = startX + col * MetatileSize;
                int baseY = startY + row * MetatileSize;

                // Use per-cell metatile data (falls back to TemplateId when no Metatiles array)
                int metatileId = room.GetMetatile(col, row);
                var def = metatiles.GetDefinition(metatileId);
                if (def == null) continue;

                int paletteId = def.PaletteIndex;
                tileLookup.BlitTile(buffer, def.TopLeft, paletteId, baseX, baseY);
                tileLookup.BlitTile(buffer, def.TopRight, paletteId, baseX + TileSize, baseY);
                tileLookup.BlitTile(buffer, def.BottomLeft, paletteId, baseX, baseY + TileSize);
                tileLookup.BlitTile(buffer, def.BottomRight, paletteId, baseX + TileSize, baseY + TileSize);
            }
        }
    }

    /// <summary>
    /// Renders doors as openings (or locked/shutter tiles) in the border.
    /// </summary>
    private static void RenderDoors(PixelBuffer buffer, DoorStates doors, TileLookup tileLookup)
    {
        // North door: centered at top border
        RenderDoor(buffer, TransitionDirection.Up, ParseDoorState(doors.North));
        // South door: centered at bottom border
        RenderDoor(buffer, TransitionDirection.Down, ParseDoorState(doors.South));
        // West door: centered at left border
        RenderDoor(buffer, TransitionDirection.Left, ParseDoorState(doors.West));
        // East door: centered at right border
        RenderDoor(buffer, TransitionDirection.Right, ParseDoorState(doors.East));
    }

    /// <summary>
    /// Renders a single door opening (or blocked door) in the border.
    /// </summary>
    private static void RenderDoor(PixelBuffer buffer, TransitionDirection direction, DoorState state)
    {
        if (state == DoorState.Wall) return;

        int gameAreaTop = HudHeight;
        int doorX, doorY, doorW, doorH;

        switch (direction)
        {
            case TransitionDirection.Up:
                // North door: centered horizontally in top border
                doorW = DoorWidthMetatiles * MetatileSize; // 32
                doorH = BorderSize; // 32
                doorX = (256 - doorW) / 2; // 112
                doorY = gameAreaTop;
                break;
            case TransitionDirection.Down:
                // South door: centered horizontally in bottom border
                doorW = DoorWidthMetatiles * MetatileSize;
                doorH = BorderSize;
                doorX = (256 - doorW) / 2;
                doorY = gameAreaTop + BorderSize + RoomPixelHeight;
                break;
            case TransitionDirection.Left:
                // West door: centered vertically in left border
                doorW = BorderSize;
                doorH = DoorHeightMetatiles * MetatileSize; // 32
                doorX = 0;
                doorY = gameAreaTop + BorderSize + (RoomPixelHeight - doorH) / 2;
                break;
            case TransitionDirection.Right:
                // East door: centered vertically in right border
                doorW = BorderSize;
                doorH = DoorHeightMetatiles * MetatileSize;
                doorX = 256 - BorderSize;
                doorY = gameAreaTop + BorderSize + (RoomPixelHeight - doorH) / 2;
                break;
            default:
                return;
        }

        // Render door appearance based on state
        byte r, g, b;
        switch (state)
        {
            case DoorState.Open:
            case DoorState.Bombed:
                // Open/Bombed: black opening (floor color)
                r = 0x00; g = 0x00; b = 0x00;
                break;
            case DoorState.Locked:
                // Locked: brownish door
                r = 0x80; g = 0x40; b = 0x00;
                break;
            case DoorState.Shutter:
                // Shutter: gray door
                r = 0x60; g = 0x60; b = 0x60;
                break;
            default:
                return;
        }

        for (int y = doorY; y < doorY + doorH; y++)
        {
            for (int x = doorX; x < doorX + doorW; x++)
            {
                buffer.SetPixel(x, y, r, g, b, 0xFF);
            }
        }
    }

    /// <summary>
    /// Parses door state string from JSON to enum.
    /// </summary>
    public static DoorState ParseDoorState(string state)
    {
        return state switch
        {
            "Open" => DoorState.Open,
            "Locked" => DoorState.Locked,
            "Bombed" => DoorState.Bombed,
            "Shutter" => DoorState.Shutter,
            _ => DoorState.Wall
        };
    }
}
