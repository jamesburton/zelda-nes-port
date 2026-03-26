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
    /// Scans the ROM for the overworld metatile definition table.
    /// Returns a list of metatile definitions with tile indices and palette info.
    /// </summary>
    public static List<Metatile> ExtractOverworldMetatiles(RomData rom)
    {
        var metatiles = new List<Metatile>();

        // The Zelda NES overworld metatile table stores 4 tile IDs per metatile
        // in 4 parallel arrays. We scan PRG banks for groups of 4 arrays
        // where values are valid background tile indices (0-255).

        // Strategy: scan each bank for a region where 4 consecutive blocks
        // of N bytes (N=56..128) all contain valid tile indices with
        // reasonable distribution patterns.

        int bestBank = -1;
        int bestOffset = -1;
        int bestCount = 0;
        double bestScore = 0;

        for (int bankIdx = 0; bankIdx < rom.PrgBanks.Length; bankIdx++)
        {
            var bankData = rom.PrgBanks[bankIdx].Data;

            for (int count = 128; count >= 56; count--)
            {
                for (int offset = 0; offset + count * 4 <= bankData.Length; offset++)
                {
                    double score = ScoreMetatileTable(bankData, offset, count);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestBank = bankIdx;
                        bestOffset = offset;
                        bestCount = count;
                    }
                }
            }
        }

        if (bestBank >= 0 && bestScore > 50)
        {
            var bankData = rom.PrgBanks[bestBank].Data;
            int romBase = rom.PrgBanks[bestBank].RomOffset;

            for (int i = 0; i < bestCount; i++)
            {
                metatiles.Add(new Metatile
                {
                    TopLeft = bankData[bestOffset + i],
                    TopRight = bankData[bestOffset + bestCount + i],
                    BottomLeft = bankData[bestOffset + bestCount * 2 + i],
                    BottomRight = bankData[bestOffset + bestCount * 3 + i],
                    PaletteIndex = 0, // Palette comes from attribute table, set default
                    Collision = CollisionType.Walkable,
                    RomOffset = romBase + bestOffset + i,
                    RawBytes = new byte[]
                    {
                        bankData[bestOffset + i],
                        bankData[bestOffset + bestCount + i],
                        bankData[bestOffset + bestCount * 2 + i],
                        bankData[bestOffset + bestCount * 3 + i]
                    }
                });
            }
        }

        // Ensure we have at least 256 entries (pad with empty if needed)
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

    /// <summary>
    /// Scores a candidate metatile table region. Higher = more likely real metatile data.
    /// Good metatile tables have: diverse but not random values, some repeated patterns,
    /// and spatial coherence (adjacent metatiles share tiles).
    /// </summary>
    private static double ScoreMetatileTable(byte[] data, int offset, int count)
    {
        if (offset + count * 4 > data.Length) return 0;

        double score = 0;

        // Check all 4 arrays have reasonable value distributions
        for (int arr = 0; arr < 4; arr++)
        {
            int arrStart = offset + arr * count;
            var values = new HashSet<byte>();
            int zeroCount = 0;

            for (int i = 0; i < count; i++)
            {
                byte val = data[arrStart + i];
                values.Add(val);
                if (val == 0) zeroCount++;
            }

            int uniqueCount = values.Count;

            // Good: moderate number of unique values (not all same, not all different)
            if (uniqueCount >= 5 && uniqueCount <= count * 0.8)
                score += 10;

            // Good: some zeros but not too many
            if (zeroCount > 0 && zeroCount < count / 2)
                score += 5;

            // Bad: too many high values (likely code, not tile data)
            int highCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (data[arrStart + i] > 0xE0) highCount++;
            }
            if (highCount > count / 4) score -= 20;
        }

        // Bonus: spatial coherence between TL/TR and BL/BR
        // (adjacent tiles in a metatile are often numerically close)
        int coherentPairs = 0;
        for (int i = 0; i < count; i++)
        {
            int tl = data[offset + i];
            int tr = data[offset + count + i];
            int bl = data[offset + count * 2 + i];
            int br = data[offset + count * 3 + i];

            if (Math.Abs(tl - tr) <= 2) coherentPairs++;
            if (Math.Abs(bl - br) <= 2) coherentPairs++;
            if (Math.Abs(tl - bl) <= 16) coherentPairs++;
        }
        score += coherentPairs * 0.5;

        return score;
    }
}
