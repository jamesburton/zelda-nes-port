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
    /// Extracts background and sprite pattern tables from the ROM.
    /// Zelda 1 uses CHR-RAM (MMC1 mapper): tile graphics are scattered across PRG ROM
    /// and assembled into PPU pattern tables at runtime via writes to PPU $2006/$2007.
    /// Addresses sourced from aldonunez/zelda1-disassembly.
    /// </summary>
    public static List<PatternTable> ExtractAllTables(RomData rom)
    {
        // Background pattern table = PPU PT1 ($1000-$1FFF), selected by PPUCTRL bit 4 = 1.
        // Used by nametable rendering for overworld terrain, dungeon walls, HUD, etc.
        // Assembled from 3 PRG ROM sources loaded in sequence at game start:
        //   $1000-$16FF (tiles $00-$6F): CommonBackgroundPatterns, Bank 2 offset 0x077F, 1792 bytes
        //     Note: same +16 subroutine prefix as sprite data; tile $00 = digit "0" at 0x077F.
        //   $1700-$1F1F (tiles $70-$F1): PatternBlockOWBG, Bank 3 offset 0x092B, 2080 bytes
        //   $1F20-$1FFF (tiles $F2-$FF): CommonMiscPatterns, Bank 2 offset 0x0E7F, 224 bytes
        //     Same +16 offset (contiguous with CommonBackgroundPatterns).
        var bgTiles = new byte[TilesPerTable][,];
        ReadTileRange(rom.PrgBanks[2].Data, 0x077F, bgTiles, 0x00, 112);  // $00-$6F
        ReadTileRange(rom.PrgBanks[3].Data, 0x092B, bgTiles, 0x70, 130);  // $70-$F1
        ReadTileRange(rom.PrgBanks[2].Data, 0x0E7F, bgTiles, 0xF2, 14);   // $F2-$FF

        // Sprite pattern table = PPU PT0 ($0000-$0FFF), selected by PPUCTRL bit 3 = 0.
        // Used by sprite rendering for Link, enemies, items, text characters.
        // Assembled from 3 PRG ROM sources:
        //   $0000-$06FF (tiles $00-$6F): CommonSpritePatterns, Bank 2 offset 0x007F, 1792 bytes
        //     Note: disassembly label at 0x006F includes 16 bytes of transfer subroutine;
        //     actual tile data begins at 0x007F (after RTS at 0x007E).
        //   $0700-$08DF (tiles $70-$8D): DemoSpritePatterns (retained from title), Bank 1 offset 0x0DB4, 480 bytes
        //     Same +16 offset for subroutine prefix.
        //   $08E0-$0FFF (tiles $8E-$FF): PatternBlockOWSP, Bank 3 offset 0x114B, 1824 bytes
        var spriteTiles = new byte[TilesPerTable][,];
        ReadTileRange(rom.PrgBanks[2].Data, 0x007F, spriteTiles, 0x00, 112);  // $00-$6F
        ReadTileRange(rom.PrgBanks[1].Data, 0x0DB4, spriteTiles, 0x70, 30);   // $70-$8D
        ReadTileRange(rom.PrgBanks[3].Data, 0x114B, spriteTiles, 0x8E, 114);  // $8E-$FF

        return new List<PatternTable>
        {
            new PatternTable(bgTiles, 0, 0, 0x0877F),       // BG table (tableIndex=0)
            new PatternTable(spriteTiles, 0, 1, 0x0807F),    // Sprite table (tableIndex=1)
        };
    }

    /// <summary>
    /// Reads a range of 2bpp tiles from bank data into the target tile array.
    /// </summary>
    private static void ReadTileRange(byte[] bankData, int bankOffset, byte[][,] tiles, int startTileIndex, int tileCount)
    {
        for (int i = 0; i < tileCount; i++)
        {
            tiles[startTileIndex + i] = DecodeTile(bankData, bankOffset + i * BytesPerTile);
        }
    }
}
