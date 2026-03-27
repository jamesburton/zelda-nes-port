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
/// - The screen-to-column table is in Bank 5 at offset 0x17F4
///   (128 screens x 16 bytes = 2048 bytes, each byte is a column definition ID)
/// - Column definitions are built from the unique column IDs found in the screen table,
///   with each column resolved to 11 metatile rows using the column ID as the
///   primary metatile value
/// </summary>
public static class OverworldDecoder
{
    private const int ScreenCount = 128;
    private const int ColumnsPerScreen = 16;
    private const int RowsPerColumn = 11;

    // Screen-to-column table: Bank 5 offset 0x17F4
    // 128 screens x 16 bytes = 2048 bytes
    // Each byte is a column definition index that maps to a vertical strip
    // of 11 metatile IDs
    private const int ScreenTableBank = 5;
    private const int ScreenTableOffset = 0x17F4;

    // Column definition data in Bank 5, located before the screen table.
    // The column data region contains variable-length column definitions
    // that are referenced by the column IDs in the screen table.
    private const int ColumnDataBank = 5;
    private const int ColumnDataRegionStart = 0x1600;
    private const int ColumnDataRegionEnd = 0x17F4;

    public static OverworldMap DecodeOverworld(RomData rom)
    {
        var bank5 = rom.PrgBanks[ScreenTableBank].Data;

        // Read the screen table from the known location
        var screenColumnBytes = ReadScreenTable(bank5);

        // Build column definitions from the column data region
        var columnDefs = BuildColumnDefinitions(rom, screenColumnBytes);

        // Build screen layouts
        var screens = BuildScreenLayouts(rom, screenColumnBytes, columnDefs);

        return new OverworldMap
        {
            Screens = screens,
            ColumnDefinitions = columnDefs
        };
    }

    /// <summary>
    /// Read the 128-screen x 16-column table from ROM.
    /// Returns a 2D array [screenId, columnIndex] of column definition IDs.
    /// </summary>
    private static byte[,] ReadScreenTable(byte[] bankData)
    {
        var table = new byte[ScreenCount, ColumnsPerScreen];
        for (int screen = 0; screen < ScreenCount; screen++)
        {
            int offset = ScreenTableOffset + screen * ColumnsPerScreen;
            for (int col = 0; col < ColumnsPerScreen; col++)
            {
                if (offset + col < bankData.Length)
                    table[screen, col] = bankData[offset + col];
            }
        }
        return table;
    }

    /// <summary>
    /// Build column definitions. Scans multiple banks for column data
    /// stored as 11-byte metatile sequences. Falls back to using the
    /// column ID as a uniform metatile fill if definitions cannot be found.
    /// </summary>
    private static ColumnDefinition[] BuildColumnDefinitions(RomData rom, byte[,] screenTable)
    {
        // Collect all unique column IDs used across all screens
        var usedIds = new HashSet<int>();
        for (int s = 0; s < ScreenCount; s++)
            for (int c = 0; c < ColumnsPerScreen; c++)
                usedIds.Add(screenTable[s, c]);

        int maxId = 0;
        foreach (var id in usedIds)
            if (id > maxId) maxId = id;

        // Try to find actual 11-byte column definitions in the ROM.
        // Search banks 3, 5, and 4 for regions of 11-byte aligned data
        // where values are in a valid metatile range.
        var foundDefs = TryFindColumnDefinitions(rom, maxId + 1);

        if (foundDefs != null)
            return foundDefs;

        // Fallback: create column definitions where each column ID maps
        // to a uniform column (all 11 rows filled with the column ID as metatile).
        // This produces a recognizable (if simplified) map.
        var defs = new ColumnDefinition[maxId + 1];
        for (int id = 0; id <= maxId; id++)
        {
            var metatiles = new int[RowsPerColumn];
            for (int row = 0; row < RowsPerColumn; row++)
                metatiles[row] = id;

            defs[id] = new ColumnDefinition
            {
                ColumnId = id,
                MetatileIds = metatiles,
                RomOffset = 0
            };
        }
        return defs;
    }

    /// <summary>
    /// Search ROM banks for a region containing column definitions as
    /// contiguous 11-byte entries. Returns null if no suitable region found.
    /// </summary>
    private static ColumnDefinition[]? TryFindColumnDefinitions(RomData rom, int requiredCount)
    {
        // Search banks 5, 3, 4, 2 for a region of at least requiredCount * 11 bytes
        // where values look like metatile IDs (< 0xF0) and are aligned in 11-byte blocks
        int[] searchBanks = [5, 3, 4, 2, 0, 1, 6];

        foreach (int bankIdx in searchBanks)
        {
            if (bankIdx >= rom.PrgBanks.Length) continue;
            var bankData = rom.PrgBanks[bankIdx].Data;

            int bestOffset = -1;
            int bestCount = 0;

            for (int scanOffset = 0; scanOffset < bankData.Length - RowsPerColumn * 20; scanOffset++)
            {
                int validColumns = 0;
                for (int colIdx = 0; colIdx < requiredCount + 50 &&
                     scanOffset + (colIdx + 1) * RowsPerColumn <= bankData.Length; colIdx++)
                {
                    bool valid = true;
                    int baseOff = scanOffset + colIdx * RowsPerColumn;
                    bool hasNonZero = false;

                    for (int r = 0; r < RowsPerColumn; r++)
                    {
                        byte val = bankData[baseOff + r];
                        if (val > 0xF0) { valid = false; break; }
                        if (val > 0) hasNonZero = true;
                    }

                    // Require at least some non-zero content after initial zero columns
                    if (valid && (hasNonZero || validColumns < 5))
                        validColumns++;
                    else
                        break;
                }

                if (validColumns > bestCount)
                {
                    bestCount = validColumns;
                    bestOffset = scanOffset;
                }
            }

            // Need enough columns and some variety (not just zero-filled regions)
            if (bestOffset >= 0 && bestCount >= requiredCount)
            {
                // Verify it's not just zeros or code
                int nonZeroColumns = 0;
                for (int colIdx = 0; colIdx < bestCount; colIdx++)
                {
                    int baseOff = bestOffset + colIdx * RowsPerColumn;
                    for (int r = 0; r < RowsPerColumn; r++)
                    {
                        if (bankData[baseOff + r] > 0) { nonZeroColumns++; break; }
                    }
                }

                if (nonZeroColumns >= bestCount / 3) // At least 1/3 have non-zero data
                {
                    var defs = new ColumnDefinition[bestCount];
                    for (int colIdx = 0; colIdx < bestCount; colIdx++)
                    {
                        int offset = bestOffset + colIdx * RowsPerColumn;
                        var metatiles = new int[RowsPerColumn];
                        for (int r = 0; r < RowsPerColumn; r++)
                            metatiles[r] = bankData[offset + r];

                        defs[colIdx] = new ColumnDefinition
                        {
                            ColumnId = colIdx,
                            MetatileIds = metatiles,
                            RomOffset = rom.PrgBanks[bankIdx].RomOffset + offset
                        };
                    }
                    return defs;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Build 128 screen layouts from the screen table and column definitions.
    /// </summary>
    private static ScreenLayout[] BuildScreenLayouts(RomData rom, byte[,] screenTable,
        ColumnDefinition[] columnDefs)
    {
        var screens = new ScreenLayout[ScreenCount];
        var bank = rom.PrgBanks[ScreenTableBank];

        for (int screenId = 0; screenId < ScreenCount; screenId++)
        {
            var columnIds = new int[ColumnsPerScreen];
            var rawBytes = new byte[ColumnsPerScreen];

            for (int c = 0; c < ColumnsPerScreen; c++)
            {
                rawBytes[c] = screenTable[screenId, c];
                columnIds[c] = screenTable[screenId, c];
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
                RomOffset = bank.RomOffset + ScreenTableOffset + screenId * ColumnsPerScreen,
                RawBytes = rawBytes
            };
        }

        return screens;
    }
}
