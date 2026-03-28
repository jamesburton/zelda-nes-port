using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Raw PPU nametable data for a single screen, extracted by the emulator.
/// Contains the exact tile arrangement and attribute/palette data as the NES PPU sees it.
/// This bypasses the metatile system entirely for verified-accurate rendering.
/// </summary>
public sealed class NametableScreen
{
    /// <summary>
    /// 960 tile IDs (32 columns x 30 rows) from nametable at $2000-$23BF.
    /// Row-major: index = row * 32 + col.
    /// </summary>
    [JsonPropertyName("tileIds")]
    public int[] TileIds { get; set; } = Array.Empty<int>();

    /// <summary>
    /// 64 attribute bytes from $23C0-$23FF.
    /// Each byte controls palette selection for a 4x4 tile (2x2 metatile) region.
    /// </summary>
    [JsonPropertyName("attributes")]
    public int[] Attributes { get; set; } = Array.Empty<int>();

    /// <summary>
    /// 32 NES palette bytes ($3F00-$3F1F): 4 BG palettes + 4 sprite palettes, 4 colors each.
    /// Stored as NES color indices (0x00-0x3F).
    /// </summary>
    [JsonPropertyName("palette")]
    public int[] Palette { get; set; } = Array.Empty<int>();

    /// <summary>
    /// PPUCTRL bit 4: which pattern table the background uses (0 or 1).
    /// 0 = $0000-$0FFF, 1 = $1000-$1FFF (adds 256 to tile IDs).
    /// </summary>
    [JsonPropertyName("patternTableIndex")]
    public int PatternTableIndex { get; set; }

    /// <summary>
    /// Screen ID in the overworld grid (0-127), or -1 for non-overworld screens.
    /// </summary>
    [JsonPropertyName("screenId")]
    public int ScreenId { get; set; } = -1;

    /// <summary>
    /// Gets the tile ID at (col, row) in the nametable.
    /// </summary>
    public int GetTileId(int col, int row)
    {
        int index = row * 32 + col;
        if (index < 0 || index >= TileIds.Length) return 0;
        return TileIds[index];
    }

    /// <summary>
    /// Gets the 2-bit palette index for a tile at (tileCol, tileRow).
    /// Uses the attribute table encoding where each byte covers a 4x4 tile area.
    /// </summary>
    public int GetPaletteIndex(int tileCol, int tileRow)
    {
        if (Attributes.Length < 64) return 0;

        int attrIndex = (tileRow / 4) * 8 + (tileCol / 4);
        if (attrIndex < 0 || attrIndex >= Attributes.Length) return 0;

        int attr = Attributes[attrIndex];
        int shift = ((tileRow & 2) != 0 ? 4 : 0) + ((tileCol & 2) != 0 ? 2 : 0);
        return (attr >> shift) & 0x03;
    }
}

/// <summary>
/// Root wrapper for nametable-screens.json deserialization.
/// </summary>
public sealed class NametableScreensFile
{
    [JsonPropertyName("screens")]
    public NametableScreen[] Screens { get; set; } = Array.Empty<NametableScreen>();
}
