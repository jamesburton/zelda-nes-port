using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tiles;

/// <summary>
/// Extracts metatile definitions from the Zelda NES ROM.
/// Metatiles are 16x16 pixel blocks composed of 4 8x8 tiles.
/// The ROM stores tile indices in 4 parallel arrays (TL, TR, BL, BR).
/// </summary>
public static class MetatileExtractor
{
    /// <summary>
    /// Extracts overworld metatile ("square") definitions from known ROM addresses.
    /// Zelda 1 uses a two-tier square system (from aldonunez/zelda1-disassembly):
    ///   PrimarySquaresOW: 56 entries at Bank 5 offset 0x297C (CPU $A97C)
    ///     Each byte is a base tile ID into the background pattern table.
    ///   SecondarySquaresOW: 16 entries × 4 bytes at Bank 5 offset 0x29B4 (CPU $A9B4)
    ///     Explicit TL, TR, BL, BR tile IDs for square indices 0-15.
    /// For index >= 0x10: tiles = {base, base+1, base+2, base+3}
    /// For index < 0x10: tiles come from SecondarySquaresOW lookup.
    /// </summary>
    public static List<Metatile> ExtractOverworldMetatiles(RomData rom)
    {
        var metatiles = new List<Metatile>();

        var bank5 = rom.PrgBanks[5].Data;
        const int primaryOffset = 0x297C;    // PrimarySquaresOW (56 bytes)
        const int secondaryOffset = 0x29B4;  // SecondarySquaresOW (16 × 4 = 64 bytes)
        const int primaryCount = 56;
        const int secondaryCount = 16;
        int romBase = rom.PrgBanks[5].RomOffset;

        for (int i = 0; i < primaryCount; i++)
        {
            byte baseTileId = bank5[primaryOffset + i];
            int tl, tr, bl, br;

            if (i < secondaryCount)
            {
                // "Type 3": explicit 4 tile IDs from SecondarySquaresOW
                // NES Zelda writes metatiles using PPU vertical increment (column-major):
                // byte 0 → TL, byte 1 → BL, byte 2 → TR, byte 3 → BR
                tl = bank5[secondaryOffset + i * 4];
                bl = bank5[secondaryOffset + i * 4 + 1];
                tr = bank5[secondaryOffset + i * 4 + 2];
                br = bank5[secondaryOffset + i * 4 + 3];
            }
            else
            {
                // "Type 1": sequential tiles from base ID
                // Column-major: {ID=TL, ID+1=BL, ID+2=TR, ID+3=BR}
                tl = baseTileId;
                bl = (baseTileId + 1) & 0xFF;
                tr = (baseTileId + 2) & 0xFF;
                br = (baseTileId + 3) & 0xFF;
            }

            metatiles.Add(new Metatile
            {
                TopLeft = tl,
                TopRight = tr,
                BottomLeft = bl,
                BottomRight = br,
                PaletteIndex = 2, // Default to sub-palette 2 (green terrain). Real game assigns per-room via LevelBlockAttrs.
                Collision = CollisionType.Walkable,
                RomOffset = romBase + primaryOffset + i,
                RawBytes = new byte[] { (byte)tl, (byte)tr, (byte)bl, (byte)br }
            });
        }

        // Pad to 256 entries (game engine expects 256 metatile definitions)
        while (metatiles.Count < 256)
        {
            metatiles.Add(new Metatile
            {
                TopLeft = 0,
                TopRight = 0,
                BottomLeft = 0,
                BottomRight = 0,
                PaletteIndex = 0,
                Collision = CollisionType.Walkable,
                RomOffset = 0,
                RawBytes = Array.Empty<byte>()
            });
        }

        return metatiles;
    }
}
