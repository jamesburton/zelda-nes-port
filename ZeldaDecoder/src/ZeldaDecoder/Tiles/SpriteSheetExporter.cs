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

        // (a) overworld-tiles.png - Bank 0 table 0 with overworld palette
        var overworldTable = tables.FirstOrDefault(t => t.BankIndex == 0 && t.TableIndex == 0);
        if (overworldTable != null)
        {
            ExportSpriteSheet(overworldTable, overworldPalette,
                Path.Combine(graphicsDir, "overworld-tiles.png"), scale);
        }

        // (b) dungeon-tiles.png - Bank 2 dungeon tiles with dungeon palette
        var dungeonTable = tables.FirstOrDefault(t => t.BankIndex == 2);
        if (dungeonTable != null)
        {
            ExportSpriteSheet(dungeonTable, dungeonPalette,
                Path.Combine(graphicsDir, "dungeon-tiles.png"), scale);
        }
        else
        {
            // Fallback: use Bank 1 table 0 if no Bank 2 table found
            var fallback = tables.FirstOrDefault(t => t.BankIndex == 1);
            if (fallback != null)
            {
                ExportSpriteSheet(fallback, dungeonPalette,
                    Path.Combine(graphicsDir, "dungeon-tiles.png"), scale);
            }
        }

        // (c) sprites.png - sprite pattern table with sprite palette
        var spriteTable = tables.FirstOrDefault(t => t.BankIndex == 0 && t.TableIndex == 1)
                          ?? tables.FirstOrDefault(t => t.BankIndex == 3);
        if (spriteTable != null)
        {
            ExportSpriteSheet(spriteTable, spritePalette,
                Path.Combine(graphicsDir, "sprites.png"), scale);
        }

        // (d) hud.png - HUD tiles (typically in Bank 1 or Bank 3)
        var hudTable = tables.FirstOrDefault(t => t.BankIndex == 1 && t.TableIndex == 0)
                       ?? tables.FirstOrDefault(t => t.BankIndex == 3);
        if (hudTable != null)
        {
            ExportSpriteSheet(hudTable, overworldPalette,
                Path.Combine(graphicsDir, "hud.png"), scale);
        }

        // (e) title-screen.png - title screen tile bank
        // Use heuristic: look for a bank with low-entropy (tile-like) data that is
        // distinct from the main gameplay banks. Typically a later bank pattern table.
        var titleTable = FindTitleScreenTable(tables);
        var titlePalette = palettes.FirstOrDefault(p => p.Context == PaletteContext.Title)
                           ?? overworldPalette;
        if (titleTable != null)
        {
            ExportSpriteSheet(titleTable, titlePalette,
                Path.Combine(graphicsDir, "title-screen.png"), scale);
        }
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
