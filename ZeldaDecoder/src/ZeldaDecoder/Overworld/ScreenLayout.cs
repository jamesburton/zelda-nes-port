namespace ZeldaDecoder.Overworld;

/// <summary>
/// Represents one of the 128 overworld screens (16x8 grid).
/// </summary>
public class ScreenLayout
{
    /// <summary>Screen ID (0x00-0x7F).</summary>
    public required int ScreenId { get; init; }

    /// <summary>Row in overworld grid (screenId / 16).</summary>
    public int Row => ScreenId / 16;

    /// <summary>Column in overworld grid (screenId % 16).</summary>
    public int Col => ScreenId % 16;

    /// <summary>16 column IDs for this screen.</summary>
    public required int[] ColumnIds { get; init; }

    /// <summary>Resolved metatile grid: 16 columns x 11 rows.</summary>
    public required int[,] ResolvedMetatiles { get; init; }

    /// <summary>ROM offset where this screen's data was read from.</summary>
    public required int RomOffset { get; init; }

    /// <summary>Raw bytes of this screen's column ID data.</summary>
    public required byte[] RawBytes { get; init; }
}
