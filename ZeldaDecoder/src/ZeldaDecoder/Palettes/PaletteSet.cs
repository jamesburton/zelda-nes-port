namespace ZeldaDecoder.Palettes;

public enum PaletteContext
{
    Overworld,
    Dungeon,
    Sprite,
    Title,
    Unknown
}

public record PaletteSet
{
    public required byte[][] Palettes { get; init; }
    public required PaletteContext Context { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }

    public NesColor GetRgbColor(int paletteIndex, int colorIndex)
    {
        throw new NotImplementedException();
    }
}
