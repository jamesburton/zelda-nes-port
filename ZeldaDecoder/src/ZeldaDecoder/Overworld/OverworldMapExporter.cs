using System.Text.Json;
using System.Text.Json.Serialization;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Overworld;

/// <summary>
/// Exports overworld map data as JSON and composite PNG.
/// </summary>
public static class OverworldMapExporter
{
    private const int ColumnsPerScreen = 16;
    private const int RowsPerScreen = 11;
    private const int MetatilePixelSize = 16; // Each metatile is 16x16 pixels (2x2 tiles)
    private const int ScreenPixelWidth = ColumnsPerScreen * MetatilePixelSize; // 256
    private const int ScreenPixelHeight = RowsPerScreen * MetatilePixelSize; // 176
    private const int GridCols = 16;
    private const int GridRows = 8;

    public static void ExportScreensJson(OverworldMap map, string outputPath)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (dir != null) Directory.CreateDirectory(dir);

        var screens = new List<object>();
        foreach (var screen in map.Screens)
        {
            var metatileGrid = new int[ColumnsPerScreen][];
            for (int c = 0; c < ColumnsPerScreen; c++)
            {
                metatileGrid[c] = new int[RowsPerScreen];
                for (int r = 0; r < RowsPerScreen; r++)
                {
                    metatileGrid[c][r] = screen.ResolvedMetatiles[c, r];
                }
            }

            screens.Add(new
            {
                screenId = screen.ScreenId,
                row = screen.Row,
                col = screen.Col,
                columnIds = screen.ColumnIds,
                metatiles = metatileGrid,
                outerPalette = screen.OuterPalette,
                innerPalette = screen.InnerPalette,
                _rom = new
                {
                    offset = screen.RomOffset,
                    rawBytes = Convert.ToHexString(screen.RawBytes)
                }
            });
        }

        var output = new { screens };
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        File.WriteAllText(outputPath, JsonSerializer.Serialize(output, options));
    }

    public static void ExportCompositeMap(OverworldMap map, List<PatternTable> tables,
        List<PaletteSet> palettes, string outputPath, int scale = 1)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (dir != null) Directory.CreateDirectory(dir);

        // Full overworld: 16 screens wide x 8 screens tall
        // Each screen: 256 x 176 pixels at 1x
        // Total: 4096 x 1408 pixels at 1x
        int totalWidth = GridCols * ScreenPixelWidth * scale;
        int totalHeight = GridRows * ScreenPixelHeight * scale;

        // Get the overworld palette and pattern table
        var palette = palettes.FirstOrDefault(p => p.Context == PaletteContext.Overworld)
                      ?? palettes[0];
        var patternTable = tables.FirstOrDefault(t => t.BankIndex == 0 && t.TableIndex == 0)
                           ?? tables[0];

        using var image = new Image<Rgba32>(totalWidth, totalHeight);

        // Fill with a base color (dark background)
        image.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                row.Fill(new Rgba32(0, 0, 0, 255));
            }
        });

        // Render each screen
        foreach (var screen in map.Screens)
        {
            int screenBaseX = screen.Col * ScreenPixelWidth * scale;
            int screenBaseY = screen.Row * ScreenPixelHeight * scale;

            // Render each metatile position
            for (int c = 0; c < ColumnsPerScreen; c++)
            {
                for (int r = 0; r < RowsPerScreen; r++)
                {
                    int metatileId = screen.ResolvedMetatiles[c, r];
                    int pixelX = screenBaseX + c * MetatilePixelSize * scale;
                    int pixelY = screenBaseY + r * MetatilePixelSize * scale;

                    // Render the metatile as a colored block based on its ID
                    // (Full tile resolution would require metatile-to-tile lookup)
                    RenderMetatileBlock(image, pixelX, pixelY, metatileId, palette, scale);
                }
            }
        }

        image.SaveAsPng(outputPath);
    }

    /// <summary>
    /// Renders a metatile as a colored block. Uses the metatile ID to derive
    /// a representative color from the palette.
    /// </summary>
    private static void RenderMetatileBlock(Image<Rgba32> image, int x, int y,
        int metatileId, PaletteSet palette, int scale)
    {
        // Map metatile ID to a palette color for visualization
        // Use palette index = (metatileId / 64) % 4, color = (metatileId % 4)
        int palIdx = (metatileId / 16) % 4;
        int colIdx = (metatileId % 3) + 1; // Avoid index 0 (transparent)
        var nesColor = palette.GetRgbColor(palIdx, colIdx);
        var pixel = new Rgba32(nesColor.R, nesColor.G, nesColor.B, 255);

        int blockSize = MetatilePixelSize * scale;

        image.ProcessPixelRows(accessor =>
        {
            for (int dy = 0; dy < blockSize && y + dy < accessor.Height; dy++)
            {
                var row = accessor.GetRowSpan(y + dy);
                for (int dx = 0; dx < blockSize && x + dx < row.Length; dx++)
                {
                    row[x + dx] = pixel;
                }
            }
        });
    }
}
