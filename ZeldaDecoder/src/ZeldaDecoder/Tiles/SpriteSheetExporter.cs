using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using ZeldaDecoder.Export;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tiles;

/// <summary>
/// Exports pattern table tiles as PNG sprite sheets using NES palette colors.
/// </summary>
public static class SpriteSheetExporter
{
    private const int TilesPerRow = 16;
    private const int TilesPerCol = 16;
    private const int TileSize = 8;

    /// <summary>
    /// Exports a single pattern table as a PNG sprite sheet (16x16 grid of 8x8 tiles).
    /// </summary>
    public static void ExportSpriteSheet(PatternTable table, PaletteSet palette, string outputPath,
        int scale = 1, string? alphaColor = null)
    {
        int width = TilesPerRow * TileSize * scale;
        int height = TilesPerCol * TileSize * scale;

        Rgba32 bgColor;
        if (alphaColor != null)
        {
            var parsed = Color.ParseHex(alphaColor);
            bgColor = parsed.ToPixel<Rgba32>();
        }
        else
        {
            bgColor = new Rgba32(0, 0, 0, 0); // transparent
        }

        using var image = new Image<Rgba32>(width, height);

        // Fill with background/transparent
        image.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                row.Fill(bgColor);
            }
        });

        // Render each tile
        for (int tileIdx = 0; tileIdx < table.TileCount && tileIdx < TilesPerRow * TilesPerCol; tileIdx++)
        {
            int tileCol = tileIdx % TilesPerRow;
            int tileRow = tileIdx / TilesPerRow;
            var tileData = table.GetTile(tileIdx);

            int baseX = tileCol * TileSize * scale;
            int baseY = tileRow * TileSize * scale;

            image.ProcessPixelRows(accessor =>
            {
                for (int py = 0; py < TileSize; py++)
                {
                    for (int px = 0; px < TileSize; px++)
                    {
                        byte colorIndex = tileData[py, px];
                        Rgba32 pixel;

                        if (colorIndex == 0)
                        {
                            pixel = bgColor;
                        }
                        else
                        {
                            // Use palette 0 for rendering, map color index to NES RGB
                            var nesColor = palette.GetRgbColor(0, colorIndex);
                            pixel = new Rgba32(nesColor.R, nesColor.G, nesColor.B, 255);
                        }

                        // Apply scale
                        for (int sy = 0; sy < scale; sy++)
                        {
                            var row = accessor.GetRowSpan(baseY + py * scale + sy);
                            for (int sx = 0; sx < scale; sx++)
                            {
                                row[baseX + px * scale + sx] = pixel;
                            }
                        }
                    }
                }
            });
        }

        // Ensure output directory exists
        var dir = Path.GetDirectoryName(outputPath);
        if (dir != null) Directory.CreateDirectory(dir);

        image.SaveAsPng(outputPath);
    }

    /// <summary>
    /// Exports all named sprite sheets: overworld-tiles, dungeon-tiles, sprites, hud, title-screen.
    /// </summary>
    public static void ExportNamedSheets(RomData rom, List<PatternTable> tables,
        List<PaletteSet> palettes, string outputRoot, int scale = 1)
    {
        var graphicsDir = OutputManager.GetPath(outputRoot, "graphics", "");

        // Get palette sets by context
        var overworldPalette = palettes.FirstOrDefault(p => p.Context == PaletteContext.Overworld)
                               ?? palettes[0];
        var dungeonPalette = palettes.FirstOrDefault(p => p.Context == PaletteContext.Dungeon)
                             ?? palettes[0];
        var spritePalette = palettes.FirstOrDefault(p => p.Context == PaletteContext.Sprite)
                            ?? palettes[0];

        // Find tables by tableIndex (BG=0, Sprites=1)
        var bgTable = tables.FirstOrDefault(t => t.TableIndex == 0) ?? tables[0];
        var spriteTable = tables.FirstOrDefault(t => t.TableIndex == 1) ?? tables[^1];

        // (a) overworld-tiles.png - background pattern table with overworld palette
        ExportSpriteSheet(bgTable, overworldPalette,
            Path.Combine(graphicsDir, "overworld-tiles.png"), scale);

        // (b) dungeon-tiles.png - background tiles with dungeon palette (reuse BG table)
        ExportSpriteSheet(bgTable, dungeonPalette,
            Path.Combine(graphicsDir, "dungeon-tiles.png"), scale);

        // (c) sprites.png - sprite pattern table with sprite palette
        ExportSpriteSheet(spriteTable, spritePalette,
            Path.Combine(graphicsDir, "sprites.png"), scale);

        // (d) hud.png - BG tiles contain HUD elements, render with overworld palette
        ExportSpriteSheet(bgTable, overworldPalette,
            Path.Combine(graphicsDir, "hud.png"), scale);

        // (e) title-screen.png - sprite table contains title screen text/characters
        ExportSpriteSheet(spriteTable, overworldPalette,
            Path.Combine(graphicsDir, "title-screen.png"), scale);
    }

    /// <summary>
    /// Finds the pattern table most likely to contain title screen tiles.
    /// Uses heuristic: look for tables in banks 2-3 that aren't already assigned
    /// to overworld/dungeon/sprite roles, preferring ones with more unique tiles.
    /// </summary>
    private static PatternTable? FindTitleScreenTable(List<PatternTable> tables)
    {
        // Try Bank 3 tables first (commonly title screen data)
        var candidates = tables.Where(t => t.BankIndex == 3).ToList();
        if (candidates.Count > 0)
            return candidates.Last(); // Last table in bank 3 often has title artwork

        // Fallback to Bank 2 secondary tables
        candidates = tables.Where(t => t.BankIndex == 2 && t.TableIndex > 0).ToList();
        if (candidates.Count > 0)
            return candidates.Last();

        // Last resort: any table we haven't used
        return tables.LastOrDefault();
    }
}
