using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Root wrapper for screens.json deserialization.
/// </summary>
public sealed class ScreensFile
{
    [JsonPropertyName("screens")]
    public ScreenEntry[] Screens { get; set; } = Array.Empty<ScreenEntry>();
}

/// <summary>
/// A single overworld screen from screens.json.
/// The overworld is a 16-column x 8-row grid of 128 screens.
/// Each screen contains a 16x11 grid of metatile IDs (column-major in JSON).
/// </summary>
public sealed class ScreenEntry
{
    [JsonPropertyName("screenId")]
    public int ScreenId { get; set; }

    [JsonPropertyName("row")]
    public int Row { get; set; }

    [JsonPropertyName("col")]
    public int Col { get; set; }

    [JsonPropertyName("columnIds")]
    public int[] ColumnIds { get; set; } = Array.Empty<int>();

    /// <summary>
    /// Metatile grid: metatiles[col][row], 16 columns x 11 rows.
    /// Column-major layout matching the JSON output.
    /// </summary>
    [JsonPropertyName("metatiles")]
    public int[][] Metatiles { get; set; } = Array.Empty<int[]>();

    /// <summary>BG sub-palette for outer/border squares (0-3). From LevelBlockAttrsA.</summary>
    [JsonPropertyName("outerPalette")]
    public int OuterPalette { get; set; }

    /// <summary>BG sub-palette for inner/walkable squares (0-3). From LevelBlockAttrsB.</summary>
    [JsonPropertyName("innerPalette")]
    public int InnerPalette { get; set; }

    /// <summary>
    /// Gets the metatile ID at (col, row) in the grid.
    /// </summary>
    public int GetMetatile(int col, int row)
    {
        if (col < 0 || col >= Metatiles.Length) return 0;
        if (row < 0 || row >= Metatiles[col].Length) return 0;
        return Metatiles[col][row];
    }
}
