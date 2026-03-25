using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tiles;

/// <summary>
/// Exports pattern table tiles as PNG sprite sheets using NES palette colors.
/// </summary>
public static class SpriteSheetExporter
{
    /// <summary>
    /// Exports a single pattern table as a PNG sprite sheet (16x16 grid of 8x8 tiles).
    /// </summary>
    public static void ExportSpriteSheet(PatternTable table, PaletteSet palette, string outputPath,
        int scale = 1, string? alphaColor = null)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Exports all named sprite sheets: overworld-tiles, dungeon-tiles, sprites, hud, title-screen.
    /// </summary>
    public static void ExportNamedSheets(RomData rom, List<PatternTable> tables,
        List<PaletteSet> palettes, string outputRoot, int scale = 1)
    {
        throw new NotImplementedException();
    }
}
