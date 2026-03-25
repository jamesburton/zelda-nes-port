using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Overworld;

/// <summary>
/// Result of overworld decoding: 128 screens with shared column/metatile lookup tables.
/// </summary>
public class OverworldMap
{
    public required ScreenLayout[] Screens { get; init; }
    public required ColumnDefinition[] ColumnDefinitions { get; init; }
}

/// <summary>
/// Decodes the overworld map from ROM data using column-based decompression.
/// </summary>
public static class OverworldDecoder
{
    public static OverworldMap DecodeOverworld(RomData rom)
    {
        throw new NotImplementedException();
    }
}
