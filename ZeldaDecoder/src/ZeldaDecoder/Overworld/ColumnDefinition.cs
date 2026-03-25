namespace ZeldaDecoder.Overworld;

/// <summary>
/// A shared column pattern: 11 metatile IDs from top to bottom.
/// </summary>
public class ColumnDefinition
{
    /// <summary>Column definition ID.</summary>
    public required int ColumnId { get; init; }

    /// <summary>11 metatile IDs (top to bottom).</summary>
    public required int[] MetatileIds { get; init; }

    /// <summary>ROM offset where this column was read from.</summary>
    public required int RomOffset { get; init; }
}
