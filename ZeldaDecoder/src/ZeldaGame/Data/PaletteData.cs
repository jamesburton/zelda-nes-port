using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Deserialization model for palettes.json palette set entries.
/// Each palette set contains 4 palettes of 4 NES color indices (as hex strings).
/// </summary>
public sealed class PaletteData
{
    [JsonPropertyName("context")]
    public string Context { get; set; } = "";

    [JsonPropertyName("romOffset")]
    public int RomOffset { get; set; }

    /// <summary>
    /// 4 palettes, each with 4 NES color index hex strings (e.g., "0x20").
    /// </summary>
    [JsonPropertyName("palettes")]
    public string[][] Palettes { get; set; } = Array.Empty<string[]>();
}

/// <summary>
/// Root wrapper for palettes.json deserialization.
/// </summary>
public sealed class PalettesFile
{
    [JsonPropertyName("palettes")]
    public PaletteData[] PaletteSets { get; set; } = Array.Empty<PaletteData>();
}
