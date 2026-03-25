using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Palettes;

public static class PaletteExtractor
{
    private const int PalettesPerSet = 4;
    private const int ColorsPerPalette = 4;
    private const int BytesPerPaletteSet = PalettesPerSet * ColorsPerPalette; // 16

    /// <summary>
    /// Known palette data locations in the Zelda ROM.
    /// Each entry: (bankIndex, bankOffset, context, description)
    /// </summary>
    private static readonly (int BankIndex, int BankOffset, PaletteContext Context, string Description)[] KnownLocations =
    [
        // Bank 2: overworld and sprite palettes at PRG offset 0x094F0 and 0x09552
        (2, 0x14F0, PaletteContext.Overworld, "Overworld background palettes (set A)"),
        (2, 0x1500, PaletteContext.Overworld, "Overworld background palettes (set B)"),
        (2, 0x1552, PaletteContext.Sprite, "Sprite palettes (overworld)"),
        (2, 0x1562, PaletteContext.Sprite, "Sprite palettes (dungeon)"),
        // Bank 6: dungeon palettes
        (6, 0x1480, PaletteContext.Dungeon, "Dungeon palettes"),
    ];

    public static List<PaletteSet> ExtractPalettes(RomData rom)
    {
        var paletteSets = new List<PaletteSet>();

        // Extract from known locations
        foreach (var (bankIndex, bankOffset, context, _) in KnownLocations)
        {
            if (bankIndex >= rom.PrgBanks.Length)
                continue;

            var bankData = rom.PrgBanks[bankIndex].Data;
            if (bankOffset + BytesPerPaletteSet > bankData.Length)
                continue;

            var rawBytes = new byte[BytesPerPaletteSet];
            Array.Copy(bankData, bankOffset, rawBytes, 0, BytesPerPaletteSet);

            // Validate all bytes are valid NES color indices (0x00-0x3F)
            if (!IsValidPaletteData(rawBytes))
                continue;

            var palettes = ParsePaletteSet(rawBytes);
            int prgOffset = rom.PrgBanks[bankIndex].RomOffset + bankOffset;

            paletteSets.Add(new PaletteSet
            {
                Palettes = palettes,
                Context = context,
                RomOffset = prgOffset,
                RawBytes = rawBytes
            });
        }

        // Scan Bank 6 for additional dungeon palette sets (8 consecutive sets at each location)
        if (rom.PrgBanks.Length > 6)
        {
            var bank6 = rom.PrgBanks[6].Data;
            int[] bank6PaletteStarts = [0x1580, 0x1670, 0x1770, 0x1870, 0x1970, 0x1A60, 0x1B60, 0x1C60];

            foreach (var start in bank6PaletteStarts)
            {
                if (start + BytesPerPaletteSet > bank6.Length)
                    continue;

                var rawBytes = new byte[BytesPerPaletteSet];
                Array.Copy(bank6, start, rawBytes, 0, BytesPerPaletteSet);

                if (!IsValidPaletteData(rawBytes))
                    continue;

                var palettes = ParsePaletteSet(rawBytes);
                int prgOffset = rom.PrgBanks[6].RomOffset + start;

                paletteSets.Add(new PaletteSet
                {
                    Palettes = palettes,
                    Context = PaletteContext.Dungeon,
                    RomOffset = prgOffset,
                    RawBytes = rawBytes
                });
            }
        }

        return paletteSets;
    }

    private static bool IsValidPaletteData(byte[] data)
    {
        for (int i = 0; i < data.Length; i++)
        {
            if (data[i] > 0x3F)
                return false;
        }
        return true;
    }

    private static byte[][] ParsePaletteSet(byte[] rawBytes)
    {
        var palettes = new byte[PalettesPerSet][];
        for (int p = 0; p < PalettesPerSet; p++)
        {
            palettes[p] = new byte[ColorsPerPalette];
            Array.Copy(rawBytes, p * ColorsPerPalette, palettes[p], 0, ColorsPerPalette);
        }
        return palettes;
    }
}
