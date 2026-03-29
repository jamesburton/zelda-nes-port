using ZeldaGame.Data;
using ZeldaGame.Engine;

namespace ZeldaGame.Game.World;

/// <summary>
/// Renders an overworld screen's metatile grid to the pixel buffer.
/// Game area starts at Y=HudHeight (56px), below the HUD.
/// Overworld screens are 16 cols x 11 rows of 16x16 metatiles = 256x176 pixels.
/// </summary>
public static class ScreenRenderer
{
    public const int HudHeight = 56;
    public const int MetatileSize = 16;
    public const int TileSize = 8;
    public const int GridCols = 16;
    public const int GridRows = 11;
    public const int GameAreaWidth = GridCols * MetatileSize;   // 256
    public const int GameAreaHeight = GridRows * MetatileSize;  // 176

    /// <summary>
    /// Renders an overworld screen to the pixel buffer.
    /// Resolves each metatile to 4 tiles, looks up pre-computed pixels, blits at correct position.
    /// </summary>
    public static void RenderScreen(PixelBuffer buffer, ScreenEntry screen, MetatileData metatiles, TileLookup tileLookup)
    {
        for (int col = 0; col < GridCols; col++)
        {
            for (int row = 0; row < GridRows; row++)
            {
                int metatileId = screen.GetMetatile(col, row);
                var def = metatiles.GetDefinition(metatileId);

                if (def == null)
                {
                    // Out of range metatile: render as black (skip -- buffer is already black)
                    continue;
                }

                int baseX = col * MetatileSize;
                int baseY = HudHeight + row * MetatileSize;
                // Use per-room palette: inner palette for most squares.
                // TODO: implement outer vs inner assignment per-square type
                int paletteId = screen.InnerPalette;

                // Blit 4 constituent 8x8 tiles
                // TopLeft: (baseX, baseY)
                tileLookup.BlitTile(buffer, def.TopLeft, paletteId, baseX, baseY);
                // TopRight: (baseX + 8, baseY)
                tileLookup.BlitTile(buffer, def.TopRight, paletteId, baseX + TileSize, baseY);
                // BottomLeft: (baseX, baseY + 8)
                tileLookup.BlitTile(buffer, def.BottomLeft, paletteId, baseX, baseY + TileSize);
                // BottomRight: (baseX + 8, baseY + 8)
                tileLookup.BlitTile(buffer, def.BottomRight, paletteId, baseX + TileSize, baseY + TileSize);
            }
        }
    }

    /// <summary>
    /// Renders a screen directly from PPU nametable data, bypassing the metatile system.
    /// Uses pre-computed TileLookup for tile pixels. Renders all 30 visible nametable rows
    /// (rows 0-3 = HUD area, rows 4-25 = play area, rows 26-29 = bottom).
    /// When rendering all rows, the caller should skip the old HudRenderer to avoid conflicts.
    /// </summary>
    public static void RenderNametableScreen(PixelBuffer buffer, NametableScreen screen, TileLookup tileLookup)
    {
        // Render all 30 nametable rows (full visible screen including HUD)
        const int ntRowCount = 30;

        // Pattern table offset: if the BG uses pattern table 1, tile IDs are offset by 256
        int patternBase = screen.PatternTableIndex * 256;

        for (int ntRow = 0; ntRow < ntRowCount; ntRow++)
        {
            int destY = ntRow * TileSize;

            for (int ntCol = 0; ntCol < 32; ntCol++)
            {
                int tileId = screen.GetTileId(ntCol, ntRow) + patternBase;
                int paletteId = screen.GetPaletteIndex(ntCol, ntRow);
                int destX = ntCol * TileSize;

                tileLookup.BlitTile(buffer, tileId, paletteId, destX, destY);
            }
        }
    }
}
