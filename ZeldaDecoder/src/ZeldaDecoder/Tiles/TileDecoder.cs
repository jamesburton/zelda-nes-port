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
    /// Extracts all pattern tables from the ROM using known tile data locations
    /// and entropy-based heuristic scanning.
    /// </summary>
    public static List<PatternTable> ExtractAllTables(RomData rom)
    {
        var tables = new List<PatternTable>();

        // Primary known locations: Bank 0 has tile data
        // Table 0 at offset 0x0000 (background tiles)
        tables.Add(DecodePatternTable(rom.PrgBanks[0].Data, 0, bankIndex: 0, tableIndex: 0));
        // Table 1 at offset 0x1000 (sprite tiles)
        tables.Add(DecodePatternTable(rom.PrgBanks[0].Data, 0x1000, bankIndex: 0, tableIndex: 1));

        // Scan Banks 1-3 for additional tile data using entropy heuristic
        for (int bankIdx = 1; bankIdx <= 3 && bankIdx < rom.PrgBanks.Length; bankIdx++)
        {
            var bankData = rom.PrgBanks[bankIdx].Data;
            int tableIdx = 0;

            // Check each 4KB block
            for (int offset = 0; offset + BytesPerTable <= bankData.Length; offset += BytesPerTable)
            {
                double entropy = CalculateShannonEntropy(bankData, offset, BytesPerTable);
                if (entropy < 5.5)
                {
                    tables.Add(DecodePatternTable(bankData, offset, bankIndex: bankIdx, tableIndex: tableIdx));
                }
                tableIdx++;
            }
        }

        return tables;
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
