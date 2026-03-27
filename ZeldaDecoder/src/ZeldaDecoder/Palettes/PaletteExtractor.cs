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
    /// Addresses from aldonunez/zelda1-disassembly: LevelInfoOW palette transfer record.
    /// Overworld palette: 32 bytes at Bank 6 offset 0x1303 (file 0x19313).
    ///   First 16 bytes = BG palettes (PPU $3F00-$3F0F), next 16 = sprite (PPU $3F10-$3F1F).
    /// </summary>
    private static readonly (int BankIndex, int BankOffset, PaletteContext Context, string Description)[] KnownLocations =
    [
        // Bank 6: overworld gameplay palettes from LevelInfoOW
        (6, 0x1303, PaletteContext.Overworld, "Overworld background palettes"),
        (6, 0x1313, PaletteContext.Sprite, "Overworld sprite palettes"),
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
