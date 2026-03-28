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
/// Decodes the overworld map from ROM data using the Zelda 1 column-based system.
/// Addresses and format sourced from aldonunez/zelda1-disassembly.
///
/// Zelda overworld structure:
/// - 128 screens arranged in a 16x8 grid
/// - Each screen = 16 columns x 11 rows of "squares" (metatiles)
/// - Room layouts reference columns via a two-level table/heap system
///
/// Room descriptor byte: high nibble = column table index, low nibble = column within table
///
/// Column heap byte format:
///   Bit 7 (0x80): Column start marker — set on the first byte of each column
///   Bit 6 (0x40): Repeat flag — draw this square twice (flip-flop: first=don't advance, second=advance)
///   Bits 5-0 (0x3F): Square index into PrimarySquaresOW (0-55)
///
/// ROM data locations:
/// - RoomLayoutsOW: Bank 5 offset 0x1408 (CPU $9408) — 128 rooms × 16 column descriptors
/// - ColumnDirectoryOW: Bank 6 offset 0x1D0F — 16 × 2-byte LE pointers to Bank 5 column tables
/// - ColumnHeapOW: Bank 5, pointed to by directory ($9BD8-$9F55 range)
/// </summary>
public static class OverworldDecoder
{
    private const int ScreenCount = 128;
    private const int ColumnsPerScreen = 16;
    private const int RowsPerColumn = 11;

    private const int RoomLayoutOffset = 0x1408;       // Bank 5, CPU $9408 (121 unique rooms × 16 bytes)
    private const int ColumnDirectoryOffset = 0x1D0F;  // Bank 6, 16 × 2-byte LE pointers

    // LevelBlockOW attribute tables: Bank 6, 6 × 128 bytes starting at 0x03F0
    // AttrsA (offset +0×128): bits 0-1 = outer palette selector
    // AttrsB (offset +1×128): bits 0-1 = inner palette selector
    // AttrsD (offset +3×128): bits 0-5 = unique room ID (maps 128 screens → 121 unique layouts)
    private const int LevelBlockAttrsOffset = 0x03F0;
    private const int AttrsASize = 128;
    private const int AttrsDOffset = 0x0570;            // Bank 6: 0x03F0 + 3×128

    public static OverworldMap DecodeOverworld(RomData rom)
    {
        var bank5 = rom.PrgBanks[5].Data;
        var bank6 = rom.PrgBanks[6].Data;

        // 1. Read column directory: 16 pointers to column tables within Bank 5
        var columnTableOffsets = new int[16];
        for (int i = 0; i < 16; i++)
        {
            int lo = bank6[ColumnDirectoryOffset + i * 2];
            int hi = bank6[ColumnDirectoryOffset + i * 2 + 1];
            int cpuAddr = lo | (hi << 8);
            columnTableOffsets[i] = cpuAddr - 0x8000; // CPU address → bank-relative offset
        }

        // 2. Build a cache of decoded columns keyed by (tableIdx, colInTable)
        var columnCache = new Dictionary<(int, int), int[]>();

        // 3. Read room layouts and resolve columns
        var allColumnDefs = new List<ColumnDefinition>();
        var columnDefMap = new Dictionary<(int table, int col), int>();
        var screens = new ScreenLayout[ScreenCount];

        for (int screenId = 0; screenId < ScreenCount; screenId++)
        {
            // Look up unique room ID via LevelBlockAttrsD indirection
            // 128 screen IDs map to ~121 unique room layouts
            int uniqueRoomId = bank6[AttrsDOffset + screenId] & 0x3F;
            int screenDataOffset = RoomLayoutOffset + uniqueRoomId * ColumnsPerScreen;

            // Safety: don't read past bank boundary
            if (screenDataOffset + ColumnsPerScreen > bank5.Length)
                break;

            var columnIds = new int[ColumnsPerScreen];
            var rawBytes = new byte[ColumnsPerScreen];
            var metatiles = new int[ColumnsPerScreen, RowsPerColumn];

            for (int c = 0; c < ColumnsPerScreen; c++)
            {
                byte descriptor = bank5[screenDataOffset + c];
                rawBytes[c] = descriptor;

                int tableIdx = (descriptor >> 4) & 0x0F;
                int colInTable = descriptor & 0x0F;

                var key = (tableIdx, colInTable);
                if (!columnDefMap.TryGetValue(key, out int colDefIdx))
                {
                    // Decode this column from the heap
                    int[] squareIds;
                    if (!columnCache.TryGetValue(key, out squareIds!))
                    {
                        squareIds = DecodeColumn(bank5, columnTableOffsets[tableIdx], colInTable);
                        columnCache[key] = squareIds;
                    }

                    colDefIdx = allColumnDefs.Count;
                    columnDefMap[key] = colDefIdx;
                    allColumnDefs.Add(new ColumnDefinition
                    {
                        ColumnId = colDefIdx,
                        MetatileIds = squareIds,
                        RomOffset = rom.PrgBanks[5].RomOffset + columnTableOffsets[tableIdx]
                    });
                }

                columnIds[c] = colDefIdx;

                for (int r = 0; r < RowsPerColumn; r++)
                {
                    metatiles[c, r] = allColumnDefs[colDefIdx].MetatileIds[r];
                }
            }

            // Read per-room palette selectors from LevelBlockAttrs
            int outerPal = bank6[LevelBlockAttrsOffset + screenId] & 0x03;
            int innerPal = bank6[LevelBlockAttrsOffset + AttrsASize + screenId] & 0x03;

            screens[screenId] = new ScreenLayout
            {
                ScreenId = screenId,
                ColumnIds = columnIds,
                ResolvedMetatiles = metatiles,
                RomOffset = rom.PrgBanks[5].RomOffset + screenDataOffset,
                RawBytes = rawBytes,
                OuterPalette = outerPal,
                InnerPalette = innerPal
            };
        }

        // Fill any remaining screens (safety for short data)
        for (int i = 0; i < ScreenCount; i++)
        {
            if (screens[i] == null)
            {
                screens[i] = new ScreenLayout
                {
                    ScreenId = i,
                    ColumnIds = new int[ColumnsPerScreen],
                    ResolvedMetatiles = new int[ColumnsPerScreen, RowsPerColumn],
                    RomOffset = 0,
                    RawBytes = new byte[ColumnsPerScreen]
                };
            }
        }

        return new OverworldMap
        {
            Screens = screens,
            ColumnDefinitions = allColumnDefs.ToArray()
        };
    }

    /// <summary>
    /// Decodes column N from a column table in the heap.
    ///
    /// To find column N: scan the heap counting bytes with bit 7 set (column start markers).
    /// The Nth start marker begins column N.
    ///
    /// To decode a column: read bytes sequentially, filling 11 rows.
    ///   - Bits 5-0 = square index
    ///   - Bit 6 = repeat flag: first encounter writes the square and does NOT advance pointer;
    ///     second encounter writes again and advances. Produces 2 rows from 1 byte.
    ///   - Bit 7 = start marker (stripped, not part of square data)
    /// </summary>
    private static int[] DecodeColumn(byte[] bankData, int tableOffset, int columnIndex)
    {
        var column = new int[RowsPerColumn];

        // Find the start of the target column by counting bit-7 markers
        int pos = tableOffset;
        int maxPos = Math.Min(bankData.Length, tableOffset + 1024); // Safety limit
        int columnsFound = 0;

        while (pos < maxPos)
        {
            if ((bankData[pos] & 0x80) != 0)
            {
                if (columnsFound == columnIndex)
                    break; // Found our column
                columnsFound++;
            }
            pos++;
        }

        if (pos >= maxPos)
            return column; // Column not found, return zeros

        // Decode the column: fill 11 rows
        int row = 0;
        bool repeatActive = false;

        while (row < RowsPerColumn && pos < maxPos)
        {
            byte b = bankData[pos];
            int squareIdx = b & 0x3F; // Bits 5-0 = square index

            column[row] = squareIdx;
            row++;

            if ((b & 0x40) != 0)
            {
                // Repeat flag set
                repeatActive = !repeatActive;
                if (repeatActive)
                {
                    // First encounter: DON'T advance pointer (will re-read this byte)
                    continue;
                }
            }

            // Advance to next descriptor byte
            pos++;

            // If next byte has bit 7 set, it's a new column — we've run out of data
            // for this column. Fill remaining rows with last square.
            if (row < RowsPerColumn && pos < maxPos && (bankData[pos] & 0x80) != 0)
            {
                int lastSquare = squareIdx;
                while (row < RowsPerColumn)
                {
                    column[row++] = lastSquare;
                }
            }
        }

        return column;
    }
}
