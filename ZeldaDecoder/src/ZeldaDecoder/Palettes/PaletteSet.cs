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
    /// <summary>4 palettes, each with 4 NES color indices.</summary>
    public required byte[][] Palettes { get; init; }
    public required PaletteContext Context { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }

    /// <summary>
    /// Resolves a palette + color index to an RGB color via the NES system palette.
    /// </summary>
    public NesColor GetRgbColor(int paletteIndex, int colorIndex)
    {
        if (paletteIndex < 0 || paletteIndex >= Palettes.Length)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if (colorIndex < 0 || colorIndex >= Palettes[paletteIndex].Length)
            throw new ArgumentOutOfRangeException(nameof(colorIndex));

        return NesPalette.GetColor(Palettes[paletteIndex][colorIndex]);
    }
}
