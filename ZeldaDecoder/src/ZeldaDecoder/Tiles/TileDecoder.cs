using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tiles;

public static class TileDecoder
{
    private const int BytesPerTile = 16;
    private const int TilesPerTable = 256;
    private const int BytesPerTable = BytesPerTile * TilesPerTable; // 4096

    /// <summary>
    /// Decodes a single 8x8 NES 2bpp tile from raw data at the given offset.
    /// Returns a byte[8,8] array of color indices (0-3).
    /// </summary>
    public static byte[,] DecodeTile(byte[] data, int offset)
    {
        var tile = new byte[8, 8];

        for (int row = 0; row < 8; row++)
        {
            byte lowBitplane = data[offset + row];
            byte highBitplane = data[offset + 8 + row];

            for (int col = 0; col < 8; col++)
            {
                int shift = 7 - col; // Bit 7 = leftmost pixel
                int low = (lowBitplane >> shift) & 1;
                int high = (highBitplane >> shift) & 1;
                tile[row, col] = (byte)(low | (high << 1));
            }
        }

        return tile;
    }

    /// <summary>
    /// Decodes 256 consecutive tiles (4096 bytes) into a PatternTable.
    /// </summary>
    public static PatternTable DecodePatternTable(byte[] data, int offset, int bankIndex, int tableIndex)
    {
        var tiles = new byte[TilesPerTable][,];

        for (int i = 0; i < TilesPerTable; i++)
        {
            tiles[i] = DecodeTile(data, offset + i * BytesPerTile);
        }

        int romOffset = 16 + bankIndex * 16384 + offset; // 16-byte iNES header + bank offset
        return new PatternTable(tiles, bankIndex, tableIndex, romOffset);
    }

    /// <summary>
    /// Extracts all pattern tables from the ROM using known Zelda tile data locations
    /// and entropy-based heuristic scanning. NES Zelda uses CHR-RAM, so tile graphics
    /// are embedded in PRG ROM and copied to PPU pattern tables at runtime.
    /// </summary>
    public static List<PatternTable> ExtractAllTables(RomData rom)
    {
        var tables = new List<PatternTable>();

        // Known Zelda PRG ROM tile data locations (CHR-RAM game):
        // Bank 7 (last bank, fixed): background pattern table data
        // Bank 5: sprite pattern table data
        // Bank 4: additional sprite/tile data
        // Bank 6: additional background tile data
        var knownLocations = new (int bankIdx, int offset, int tableIdx)[]
        {
            (7, 0x0000, 0), // Background tiles table 0 (bank 7, first 4KB)
            (7, 0x1000, 1), // Background tiles table 1 (bank 7, second 4KB)
            (5, 0x0000, 0), // Sprite tiles table 0 (bank 5)
            (5, 0x1000, 1), // Sprite tiles table 1 (bank 5)
            (4, 0x0000, 0), // Additional sprite data (bank 4)
            (4, 0x1000, 1), // Additional sprite data (bank 4)
            (6, 0x0000, 0), // Additional background data (bank 6)
            (6, 0x1000, 1), // Additional background data (bank 6)
        };

        var usedBankOffsets = new HashSet<(int, int)>();

        // Try known locations first, validate with tile diversity check
        foreach (var (bankIdx, offset, tableIdx) in knownLocations)
        {
            if (bankIdx >= rom.PrgBanks.Length) continue;
            if (offset + BytesPerTable > rom.PrgBanks[bankIdx].Data.Length) continue;

            var table = DecodePatternTable(rom.PrgBanks[bankIdx].Data, offset, bankIdx, tableIdx);
            int uniformCount = CountUniformTiles(table);

            // Accept if fewer than 50% of tiles are uniform (solid single color)
            if (uniformCount < TilesPerTable / 2)
            {
                tables.Add(table);
                usedBankOffsets.Add((bankIdx, offset));
            }
        }

        // If we didn't find enough good tables from known locations, scan all banks
        if (tables.Count < 2)
        {
            var candidates = new List<(PatternTable table, int uniformCount, double entropy)>();

            for (int bankIdx = 0; bankIdx < rom.PrgBanks.Length; bankIdx++)
            {
                var bankData = rom.PrgBanks[bankIdx].Data;

                for (int offset = 0; offset + BytesPerTable <= bankData.Length; offset += BytesPerTable)
                {
                    if (usedBankOffsets.Contains((bankIdx, offset))) continue;

                    double entropy = CalculateShannonEntropy(bankData, offset, BytesPerTable);

                    // Tile data typically has entropy between 2.0 and 5.5
                    // Code/random data is higher; all-zero is 0
                    if (entropy >= 1.5 && entropy <= 5.5)
                    {
                        int tableIdx = offset / BytesPerTable;
                        var table = DecodePatternTable(bankData, offset, bankIdx, tableIdx);
                        int uniformCount = CountUniformTiles(table);

                        if (uniformCount < TilesPerTable / 2)
                        {
                            candidates.Add((table, uniformCount, entropy));
                        }
                    }
                }
            }

            // Sort by fewest uniform tiles (most diverse = most likely real tile data)
            foreach (var (table, _, _) in candidates.OrderBy(c => c.uniformCount))
            {
                tables.Add(table);
            }
        }

        // Ensure we always return at least 2 tables (background + sprite)
        // even if the data looks bad, fall back to the best available
        if (tables.Count == 0)
        {
            // Last resort: bank 7 (fixed bank in MMC1) offsets 0x0000 and 0x1000
            int lastBank = rom.PrgBanks.Length - 1;
            tables.Add(DecodePatternTable(rom.PrgBanks[lastBank].Data, 0, lastBank, 0));
            tables.Add(DecodePatternTable(rom.PrgBanks[lastBank].Data, 0x1000, lastBank, 1));
        }

        return tables;
    }

    /// <summary>
    /// Counts how many tiles in a pattern table are uniform (all pixels the same color).
    /// Real tile data has relatively few uniform tiles; program code decoded as tiles
    /// tends to produce many solid-color tiles.
    /// </summary>
    private static int CountUniformTiles(PatternTable table)
    {
        int uniformCount = 0;
        for (int i = 0; i < table.TileCount; i++)
        {
            var tile = table.GetTile(i);
            byte first = tile[0, 0];
            bool allSame = true;
            for (int r = 0; r < 8 && allSame; r++)
                for (int c = 0; c < 8 && allSame; c++)
                    if (tile[r, c] != first) allSame = false;
            if (allSame) uniformCount++;
        }
        return uniformCount;
    }

    /// <summary>
    /// Calculates Shannon entropy for a block of data.
    /// Lower entropy indicates more repetitive/structured data (likely tile patterns).
    /// Higher entropy indicates code or random data.
    /// </summary>
    private static double CalculateShannonEntropy(byte[] data, int offset, int length)
    {
        var frequency = new int[256];
        for (int i = 0; i < length; i++)
        {
            frequency[data[offset + i]]++;
        }

        double entropy = 0.0;
        for (int i = 0; i < 256; i++)
        {
            if (frequency[i] == 0) continue;
            double p = (double)frequency[i] / length;
            entropy -= p * Math.Log2(p);
        }

        return entropy;
    }
}
