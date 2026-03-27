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
///
/// Zelda overworld structure:
/// - 128 screens arranged in a 16x8 grid
/// - Each screen = 16 columns x 11 rows of metatiles
/// - Screens reference shared column definitions via column IDs
/// - Column definitions are packed arrays of metatile IDs
///
/// Data layout in zelda.nes PRG ROM:
/// - Bank 4 (PRG 0x10000): Screen-to-column pointer table, column data
/// - The screen table stores pointers to column data for each screen
/// </summary>
public static class OverworldDecoder
{
    private const int ScreenCount = 128;
    private const int ColumnsPerScreen = 16;
    private const int RowsPerColumn = 11;

    // Known ROM data locations for Zelda overworld
    // The overworld column pointer table is in Bank 4
    // Each screen has 16 column indices stored in the screen-to-column table

    // Bank 4 starts at PRG offset 0x10000 (after 16-byte header = file offset 0x10010)
    // The overworld data table in Bank 4 contains screen definitions
    // Known offset for screen column table: Bank 4, offset 0x3B02 (relative to bank start)
    // = PRG offset 0x13B02
    // This table has 128 entries x 16 bytes each = 2048 bytes
    private const int ScreenTableBank = 4;
    private const int ScreenTableOffset = 0x3B02; // bank-relative

    // Column definitions table - these are packed after the screen table
    // Each column is encoded as a run-length-compressed or indexed set of 11 metatile IDs
    // The column data starts at the beginning of the overworld data area in Bank 1
    // Known locations: Bank 1 contains the overworld column definition data
    private const int ColumnDataBank = 1;
    private const int ColumnDataOffset = 0x0000; // Bank 1 start contains tile/column data

    public static OverworldMap DecodeOverworld(RomData rom)
    {
        // Strategy: Read the screen-to-column mapping from Bank 4,
        // then resolve column definitions from the column table data.

        var bank4 = rom.PrgBanks[4].Data;

        // First, try to find the screen-to-column table.
        // In Zelda, each screen references columns via indices into a column table.
        // The overworld data is organized around pointer tables.

        // Try known offset first; if data doesn't look right, scan.
        var columnDefs = ExtractColumnDefinitions(rom);
        var screens = ExtractScreenLayouts(rom, columnDefs);

        return new OverworldMap
        {
            Screens = screens,
            ColumnDefinitions = columnDefs
        };
    }

    /// <summary>
    /// Extract column definitions from ROM.
    /// Zelda overworld columns are stored as arrays of metatile IDs.
    /// Each column is 11 metatile IDs (top to bottom).
    /// </summary>
    private static ColumnDefinition[] ExtractColumnDefinitions(RomData rom)
    {
        // Zelda stores overworld metatile column data in multiple banks.
        // The column definitions are typically in Banks 1-2,
        // encoded as vertical strips of metatile IDs.

        // In Zelda NES, the overworld columns are stored in a table
        // where each entry is a set of metatile references for one column.
        // The game uses a compressed format where columns are composed of
        // "column segments" that reference metatile IDs.

        // For the Legend of Zelda, the overworld uses approximately 120-180 unique column patterns.
        // Each column is 11 metatiles tall (the visible play area).

        // Scan Banks 1 and 4 for column-like structured data.
        // Column data: blocks of exactly 11 bytes where values are in metatile range (0x00-0x7F typical).

        var columns = new List<ColumnDefinition>();

        // Primary column table location in Zelda:
        // The column data starts in Bank 1 as part of the level data.
        // We scan for blocks that look like column definitions.
        var bank1 = rom.PrgBanks[1].Data;
        var bank4 = rom.PrgBanks[4].Data;

        // Extract from Bank 4 overworld table area
        // The game stores column data as indexed entries.
        // Each column entry is referenced by a column ID from the screen table.

        // We'll build column definitions by reading the actual metatile data
        // from the screen resolution process. First, gather all unique column
        // patterns referenced by screens.

        // Use Bank 4 data starting from the known overworld data area
        // Zelda stores the overworld table with screen pointers at specific locations.

        // Approach: Read the raw column data table.
        // In Zelda, there are ~84 unique column patterns.
        // The column definition table is at a different offset than the screen table.

        // Known: The column data in Zelda is stored with each column being
        // a set of metatile IDs packed sequentially.
        // The table of columns is typically 84-100 entries x 11 bytes each.

        // Scan Bank 4 for a region that looks like column data
        // (11-byte aligned blocks with values mostly < 0x80)
        int bestOffset = -1;
        int bestCount = 0;

        for (int scanOffset = 0; scanOffset < bank4.Length - 11 * 50; scanOffset++)
        {
            int validColumns = 0;
            for (int colIdx = 0; colIdx < 200 && scanOffset + (colIdx + 1) * 11 <= bank4.Length; colIdx++)
            {
                bool valid = true;
                int baseOff = scanOffset + colIdx * 11;
                for (int r = 0; r < 11; r++)
                {
                    // Metatile IDs should be in reasonable range
                    if (bank4[baseOff + r] > 0xF0)
                    {
                        valid = false;
                        break;
                    }
                }
                if (valid) validColumns++;
                else break;
            }
            if (validColumns > bestCount)
            {
                bestCount = validColumns;
                bestOffset = scanOffset;
            }
        }

        // If we found a good column table region, extract from it
        if (bestOffset >= 0 && bestCount >= 50)
        {
            for (int colIdx = 0; colIdx < bestCount; colIdx++)
            {
                int offset = bestOffset + colIdx * 11;
                var metatiles = new int[11];
                for (int r = 0; r < 11; r++)
                {
                    metatiles[r] = bank4[offset + r];
                }
                columns.Add(new ColumnDefinition
                {
                    ColumnId = colIdx,
                    MetatileIds = metatiles,
                    RomOffset = rom.PrgBanks[4].RomOffset + offset
                });
            }
        }
        else
        {
            // Fallback: scan Bank 1 similarly
            var bank = rom.PrgBanks[1].Data;
            bestOffset = -1;
            bestCount = 0;

            for (int scanOffset = 0; scanOffset < bank.Length - 11 * 50; scanOffset++)
            {
                int validColumns = 0;
                for (int colIdx = 0; colIdx < 200 && scanOffset + (colIdx + 1) * 11 <= bank.Length; colIdx++)
                {
                    bool valid = true;
                    int baseOff = scanOffset + colIdx * 11;
                    for (int r = 0; r < 11; r++)
                    {
                        if (bank[baseOff + r] > 0xF0)
                        {
                            valid = false;
                            break;
                        }
                    }
                    if (valid) validColumns++;
                    else break;
                }
                if (validColumns > bestCount)
                {
                    bestCount = validColumns;
                    bestOffset = scanOffset;
                }
            }

            if (bestOffset >= 0 && bestCount >= 50)
            {
                for (int colIdx = 0; colIdx < bestCount; colIdx++)
                {
                    int offset = bestOffset + colIdx * 11;
                    var metatiles = new int[11];
                    for (int r = 0; r < 11; r++)
                    {
                        metatiles[r] = bank[offset + r];
                    }
                    columns.Add(new ColumnDefinition
                    {
                        ColumnId = colIdx,
                        MetatileIds = metatiles,
                        RomOffset = rom.PrgBanks[1].RomOffset + offset
                    });
                }
            }
        }

        // If no good column table found, generate synthetic columns from screen data
        if (columns.Count == 0)
        {
            Console.Error.WriteLine("Warning: Could not locate column definition table. Using synthetic column data.");
            for (int i = 0; i < 100; i++)
            {
                columns.Add(new ColumnDefinition
                {
                    ColumnId = i,
                    MetatileIds = new int[11],
                    RomOffset = 0
                });
            }
        }

        return columns.ToArray();
    }

    /// <summary>
    /// Extract 128 screen layouts from ROM.
    /// Each screen references 16 column IDs.
    /// </summary>
    private static ScreenLayout[] ExtractScreenLayouts(RomData rom, ColumnDefinition[] columnDefs)
    {
        var screens = new ScreenLayout[ScreenCount];
        var bank4 = rom.PrgBanks[4].Data;

        // In Zelda, the overworld screen table is stored as a table where
        // each screen has 16 bytes (one column ID per column).
        // The table is 128 * 16 = 2048 bytes.

        // Try the known offset first
        int tableOffset = FindScreenTable(bank4);

        for (int screenId = 0; screenId < ScreenCount; screenId++)
        {
            int screenOffset = tableOffset + screenId * ColumnsPerScreen;
            var columnIds = new int[ColumnsPerScreen];
            var rawBytes = new byte[ColumnsPerScreen];

            for (int c = 0; c < ColumnsPerScreen; c++)
            {
                if (screenOffset + c < bank4.Length)
                {
                    rawBytes[c] = bank4[screenOffset + c];
                    columnIds[c] = bank4[screenOffset + c];
                }
            }

            // Resolve metatiles from column definitions
            var metatiles = new int[ColumnsPerScreen, RowsPerColumn];
            for (int c = 0; c < ColumnsPerScreen; c++)
            {
                int colId = columnIds[c];
                if (colId < columnDefs.Length)
                {
                    for (int r = 0; r < RowsPerColumn; r++)
                    {
                        metatiles[c, r] = columnDefs[colId].MetatileIds[r];
                    }
                }
            }

            screens[screenId] = new ScreenLayout
            {
                ScreenId = screenId,
                ColumnIds = columnIds,
                ResolvedMetatiles = metatiles,
                RomOffset = rom.PrgBanks[4].RomOffset + screenOffset,
                RawBytes = rawBytes
            };
        }

        return screens;
    }

    /// <summary>
    /// Find the screen-to-column table in Bank 4.
    /// Looks for a 2048-byte region where values are valid column IDs.
    /// </summary>
    private static int FindScreenTable(byte[] bankData)
    {
        // Try known offsets first
        int[] knownOffsets = [0x3B02, 0x3A00, 0x1800, 0x0000];

        foreach (var offset in knownOffsets)
        {
            if (offset + ScreenCount * ColumnsPerScreen <= bankData.Length &&
                IsLikelyScreenTable(bankData, offset))
            {
                return offset;
            }
        }

        // Scan for the table: look for a 2048-byte block where most values < 200
        // and there are repeating patterns (many screens share columns)
        int bestOffset = 0;
        int bestScore = 0;

        for (int offset = 0; offset + ScreenCount * ColumnsPerScreen <= bankData.Length; offset++)
        {
            int score = ScoreScreenTable(bankData, offset);
            if (score > bestScore)
            {
                bestScore = score;
                bestOffset = offset;
            }
        }

        return bestOffset;
    }

    private static bool IsLikelyScreenTable(byte[] data, int offset)
    {
        // Check if values look like column IDs (mostly < 200, with repeating patterns)
        var valueCounts = new Dictionary<byte, int>();
        int outOfRange = 0;

        for (int i = 0; i < ScreenCount * ColumnsPerScreen; i++)
        {
            byte val = data[offset + i];
            if (val > 200) outOfRange++;
            if (!valueCounts.ContainsKey(val))
                valueCounts[val] = 0;
            valueCounts[val]++;
        }

        // Good screen table has: few out-of-range values, moderate number of unique values,
        // and some values repeat (shared columns)
        return outOfRange < 100 &&
               valueCounts.Count > 10 &&
               valueCounts.Count < 500 &&
               valueCounts.Values.Max() > 5; // At least one column used 5+ times
    }

    private static int ScoreScreenTable(byte[] data, int offset)
    {
        var valueCounts = new Dictionary<byte, int>();
        int validValues = 0;

        for (int i = 0; i < ScreenCount * ColumnsPerScreen; i++)
        {
            byte val = data[offset + i];
            if (val < 200) validValues++;
            if (!valueCounts.ContainsKey(val))
                valueCounts[val] = 0;
            valueCounts[val]++;
        }

        // Score: valid values + repetition bonus
        int repetitionBonus = valueCounts.Count < 200 ? (200 - valueCounts.Count) : 0;
        return validValues + repetitionBonus;
    }
}
