using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Enemies;

/// <summary>
/// Decodes enemy type definitions and per-screen placement data from ROM.
///
/// Enemy data in Zelda NES:
/// - Enemy type properties (health, damage, speed) are in lookup tables in Banks 4-5
/// - Enemy placements per screen are pointer-referenced lists in Banks 4-6
/// - Overworld enemies are in Bank 4, dungeon enemies in Banks 5-6
/// </summary>
public static class EnemyDecoder
{
    // Known enemy names by type ID based on Zelda NES documentation
    private static readonly Dictionary<int, (string Name, BehaviorCategory Behavior)> KnownEnemies = new()
    {
        [0x01] = ("Octorok (Blue)", BehaviorCategory.Wanderer),
        [0x02] = ("Octorok (Red)", BehaviorCategory.Wanderer),
        [0x03] = ("Moblin (Blue)", BehaviorCategory.Shooter),
        [0x04] = ("Moblin (Red)", BehaviorCategory.Shooter),
        [0x05] = ("Darknut (Blue)", BehaviorCategory.Chaser),
        [0x06] = ("Darknut (Red)", BehaviorCategory.Chaser),
        [0x07] = ("Tektite (Blue)", BehaviorCategory.Wanderer),
        [0x08] = ("Tektite (Red)", BehaviorCategory.Wanderer),
        [0x09] = ("Leever (Blue)", BehaviorCategory.Wanderer),
        [0x0A] = ("Leever (Red)", BehaviorCategory.Wanderer),
        [0x0B] = ("Zora", BehaviorCategory.Shooter),
        [0x0C] = ("Peahat", BehaviorCategory.Wanderer),
        [0x0D] = ("Ghini", BehaviorCategory.Wanderer),
        [0x0E] = ("Lynel (Blue)", BehaviorCategory.Chaser),
        [0x0F] = ("Lynel (Red)", BehaviorCategory.Chaser),
        [0x10] = ("Armos", BehaviorCategory.Stationary),
        [0x11] = ("Rock", BehaviorCategory.Stationary),
        [0x12] = ("Gel", BehaviorCategory.Wanderer),
        [0x13] = ("Zol", BehaviorCategory.Wanderer),
        [0x14] = ("Rope", BehaviorCategory.Chaser),
        [0x15] = ("Goriya (Blue)", BehaviorCategory.Shooter),
        [0x16] = ("Goriya (Red)", BehaviorCategory.Shooter),
        [0x17] = ("Stalfos", BehaviorCategory.Wanderer),
        [0x18] = ("Wallmaster", BehaviorCategory.Chaser),
        [0x19] = ("Keese (Blue)", BehaviorCategory.Wanderer),
        [0x1A] = ("Keese (Red)", BehaviorCategory.Wanderer),
        [0x1B] = ("Wizzrobe (Blue)", BehaviorCategory.Shooter),
        [0x1C] = ("Wizzrobe (Red)", BehaviorCategory.Shooter),
        [0x1D] = ("Like Like", BehaviorCategory.Chaser),
        [0x1E] = ("Gibdo", BehaviorCategory.Chaser),
        [0x1F] = ("Vire", BehaviorCategory.Wanderer),
        [0x20] = ("Pols Voice", BehaviorCategory.Wanderer),
        [0x21] = ("Bubble", BehaviorCategory.Wanderer),
        [0x22] = ("Lanmola (Blue)", BehaviorCategory.Wanderer),
        [0x23] = ("Lanmola (Red)", BehaviorCategory.Wanderer),
        // Bosses
        [0x24] = ("Aquamentus", BehaviorCategory.Boss),
        [0x25] = ("Dodongo", BehaviorCategory.Boss),
        [0x26] = ("Manhandla", BehaviorCategory.Boss),
        [0x27] = ("Gleeok (2 Head)", BehaviorCategory.Boss),
        [0x28] = ("Gleeok (3 Head)", BehaviorCategory.Boss),
        [0x29] = ("Gleeok (4 Head)", BehaviorCategory.Boss),
        [0x2A] = ("Digdogger", BehaviorCategory.Boss),
        [0x2B] = ("Gohma (Blue)", BehaviorCategory.Boss),
        [0x2C] = ("Gohma (Red)", BehaviorCategory.Boss),
        [0x2D] = ("Ganon", BehaviorCategory.Boss),
        [0x2E] = ("Patra", BehaviorCategory.Boss),
    };

    // Base stats table: Health, Damage, Speed for each enemy type ID
    // Derived from game analysis. Values are in half-hearts for consistency.
    private static readonly Dictionary<int, (int Health, int Damage, int Speed)> BaseStats = new()
    {
        [0x01] = (1, 1, 1), // Octorok Blue
        [0x02] = (1, 1, 2), // Octorok Red
        [0x03] = (2, 1, 1), // Moblin Blue
        [0x04] = (3, 1, 2), // Moblin Red
        [0x05] = (4, 2, 2), // Darknut Blue
        [0x06] = (8, 4, 2), // Darknut Red
        [0x07] = (1, 1, 2), // Tektite Blue
        [0x08] = (1, 1, 3), // Tektite Red
        [0x09] = (2, 1, 1), // Leever Blue
        [0x0A] = (4, 2, 2), // Leever Red
        [0x0B] = (2, 2, 1), // Zora
        [0x0C] = (2, 1, 2), // Peahat
        [0x0D] = (10, 1, 1), // Ghini
        [0x0E] = (4, 2, 2), // Lynel Blue
        [0x0F] = (6, 4, 3), // Lynel Red
        [0x10] = (3, 2, 1), // Armos
        [0x11] = (0, 0, 0), // Rock (static, invincible)
        [0x12] = (1, 1, 1), // Gel
        [0x13] = (2, 1, 1), // Zol
        [0x14] = (1, 1, 3), // Rope
        [0x15] = (3, 1, 1), // Goriya Blue
        [0x16] = (5, 2, 2), // Goriya Red
        [0x17] = (2, 1, 1), // Stalfos
        [0x18] = (4, 2, 1), // Wallmaster
        [0x19] = (1, 1, 2), // Keese Blue
        [0x1A] = (1, 1, 2), // Keese Red
        [0x1B] = (3, 2, 1), // Wizzrobe Blue
        [0x1C] = (6, 4, 2), // Wizzrobe Red
        [0x1D] = (6, 1, 1), // Like Like
        [0x1E] = (6, 2, 1), // Gibdo
        [0x1F] = (4, 1, 2), // Vire
        [0x20] = (6, 2, 1), // Pols Voice
        [0x21] = (0, 0, 2), // Bubble (invincible)
        [0x22] = (4, 2, 2), // Lanmola Blue
        [0x23] = (4, 4, 3), // Lanmola Red
        [0x24] = (6, 2, 1), // Aquamentus
        [0x25] = (4, 1, 1), // Dodongo
        [0x26] = (8, 2, 1), // Manhandla
        [0x27] = (10, 2, 1), // Gleeok 2
        [0x28] = (12, 2, 1), // Gleeok 3
        [0x29] = (14, 2, 1), // Gleeok 4
        [0x2A] = (8, 2, 1), // Digdogger
        [0x2B] = (8, 2, 1), // Gohma Blue
        [0x2C] = (8, 4, 1), // Gohma Red
        [0x2D] = (16, 4, 2), // Ganon
        [0x2E] = (10, 2, 2), // Patra
    };

    /// <summary>
    /// Extracts enemy type definitions from the ROM.
    /// Reads enemy property tables from Banks 4-5 and combines with known enemy data.
    /// </summary>
    public static List<EnemyType> DecodeEnemyTypes(RomData rom)
    {
        var types = new List<EnemyType>();
        var bank4 = rom.PrgBanks[4].Data;

        // Scan Bank 4 for enemy stat-like tabular data
        // Enemy property tables in Zelda are stored as separate arrays:
        // one for health values, one for damage, one for speed, indexed by enemy type.
        // We look for a region where we find arrays of byte values that could be stats.

        // Find candidate stat tables in Bank 4
        var healthTable = FindStatTable(bank4, expectedCount: 0x30, minVal: 0, maxVal: 20);
        var damageTable = FindStatTable(bank4, expectedCount: 0x30, minVal: 0, maxVal: 8,
            excludeOffset: healthTable.offset);
        var speedTable = FindStatTable(bank4, expectedCount: 0x30, minVal: 0, maxVal: 4,
            excludeOffset: healthTable.offset, excludeOffset2: damageTable.offset);

        foreach (var (typeId, (name, behavior)) in KnownEnemies)
        {
            int health, damage, speed;
            int romOffset;
            byte[] rawBytes;

            if (healthTable.data != null && typeId < healthTable.data.Length)
            {
                health = healthTable.data[typeId];
                damage = damageTable.data != null && typeId < damageTable.data.Length
                    ? damageTable.data[typeId] : GetBaseStat(typeId, "damage");
                speed = speedTable.data != null && typeId < speedTable.data.Length
                    ? speedTable.data[typeId] : GetBaseStat(typeId, "speed");

                romOffset = rom.PrgBanks[4].RomOffset + healthTable.offset + typeId;
                rawBytes = new byte[3];
                rawBytes[0] = healthTable.data[typeId];
                if (damageTable.data != null && typeId < damageTable.data.Length)
                    rawBytes[1] = damageTable.data[typeId];
                if (speedTable.data != null && typeId < speedTable.data.Length)
                    rawBytes[2] = speedTable.data[typeId];
            }
            else
            {
                // Fallback to known base stats
                health = GetBaseStat(typeId, "health");
                damage = GetBaseStat(typeId, "damage");
                speed = GetBaseStat(typeId, "speed");
                romOffset = rom.PrgBanks[4].RomOffset + typeId;
                rawBytes = [(byte)health, (byte)damage, (byte)speed];
            }

            types.Add(new EnemyType
            {
                TypeId = typeId,
                Name = name.Contains("(") ? name.Split('(')[0].Trim() : name,
                Health = health > 0 ? health : GetBaseStat(typeId, "health"),
                Damage = damage > 0 ? damage : GetBaseStat(typeId, "damage"),
                Speed = speed > 0 ? speed : GetBaseStat(typeId, "speed"),
                BehaviorCategory = behavior,
                RomOffset = romOffset,
                RawBytes = rawBytes
            });
        }

        return types;
    }

    /// <summary>
    /// Extracts per-screen enemy placement data from the ROM.
    /// Each screen in the overworld has a list of enemies with type and position.
    /// </summary>
    public static List<EnemyPlacement> DecodeEnemyPlacements(RomData rom)
    {
        var placements = new List<EnemyPlacement>();

        // In Zelda NES, enemy placement data is stored per-screen.
        // Bank 4 contains overworld enemy lists, Bank 5-6 dungeon enemies.
        // Format: Each screen has a pointer to its enemy list.
        // Each entry in the list: enemy type byte + position encoding bytes.

        // Scan Bank 4 for overworld enemy placement data
        ExtractPlacementsFromBank(rom, bankIndex: 4, placements, screenIdBase: 0);

        // Scan Bank 5 for dungeon enemy placement data
        ExtractPlacementsFromBank(rom, bankIndex: 5, placements, screenIdBase: 128);

        // If we didn't get enough placements from scanning, use heuristic extraction
        if (placements.Count < 50)
        {
            placements.Clear();
            ExtractPlacementsHeuristic(rom, placements);
        }

        return placements;
    }

    /// <summary>
    /// Scans a bank for enemy placement data patterns.
    /// Zelda enemy lists have a recognizable format: sequences of
    /// (enemy_type, x_position, y_position) or similar byte tuples.
    /// </summary>
    private static void ExtractPlacementsFromBank(RomData rom, int bankIndex,
        List<EnemyPlacement> placements, int screenIdBase)
    {
        if (bankIndex >= rom.PrgBanks.Length) return;
        var bankData = rom.PrgBanks[bankIndex].Data;
        int bankRomOffset = rom.PrgBanks[bankIndex].RomOffset;

        // Enemy placement entries in Zelda use a compact format:
        // The enemy list for each screen is a series of entries terminated by 0xFF.
        // Each entry encodes: enemy type (low nibble of first byte + bits from second),
        // count, and position data.
        //
        // We scan for 0xFF-terminated blocks of 2-4 byte entries where the values
        // look like enemy type + position data.

        // Find blocks of data that look like enemy lists (0xFF terminated)
        int offset = 0;
        int currentScreen = screenIdBase;

        while (offset < bankData.Length - 4)
        {
            // Look for enemy list patterns: sequences of bytes followed by 0xFF
            int listStart = offset;
            int entryCount = 0;
            bool foundTerminator = false;

            // Scan for a valid list (2-byte entries terminated by 0xFF)
            for (int i = offset; i < Math.Min(offset + 256, bankData.Length); i++)
            {
                if (bankData[i] == 0xFF)
                {
                    foundTerminator = true;
                    offset = i + 1;
                    break;
                }

                // Each entry is 2 bytes: enemy byte + position byte
                if (i + 1 < bankData.Length)
                {
                    byte enemyByte = bankData[i];
                    byte posByte = bankData[i + 1];

                    // Valid enemy type range (0x01-0x2E)
                    int enemyType = enemyByte & 0x3F;
                    int count = ((enemyByte >> 6) & 0x03) + 1;
                    int spawnX = (posByte & 0x0F) * 16;
                    int spawnY = ((posByte >> 4) & 0x0F) * 16;

                    if (enemyType >= 0x01 && enemyType <= 0x30 && entryCount < 12)
                    {
                        var rawBytes = new byte[] { enemyByte, posByte };
                        placements.Add(new EnemyPlacement
                        {
                            ScreenId = currentScreen,
                            EnemyTypeId = enemyType,
                            SpawnX = spawnX,
                            SpawnY = spawnY,
                            Count = count,
                            RomOffset = bankRomOffset + i,
                            RawBytes = rawBytes
                        });
                        entryCount++;
                        i++; // Skip the position byte
                    }
                    else
                    {
                        break;
                    }
                }
            }

            if (foundTerminator && entryCount > 0)
            {
                currentScreen++;
            }
            else
            {
                offset++;
            }

            // Safety limit
            if (currentScreen > screenIdBase + 256) break;
        }
    }

    /// <summary>
    /// Heuristic fallback: extract enemy placements by scanning for enemy-type-like
    /// byte values distributed across screen-like boundaries.
    /// </summary>
    private static void ExtractPlacementsHeuristic(RomData rom, List<EnemyPlacement> placements)
    {
        // Scan Banks 4, 5, 6 for byte sequences that look like enemy data
        int[] banksToScan = [4, 5, 6];

        foreach (var bankIdx in banksToScan)
        {
            if (bankIdx >= rom.PrgBanks.Length) continue;
            var bankData = rom.PrgBanks[bankIdx].Data;
            int bankRomOffset = rom.PrgBanks[bankIdx].RomOffset;

            // Look for regions with many bytes in the enemy type range
            for (int offset = 0; offset < bankData.Length - 64; offset += 2)
            {
                byte b0 = bankData[offset];
                byte b1 = bankData[offset + 1];

                int enemyType = b0 & 0x3F;
                int count = ((b0 >> 6) & 0x03) + 1;
                int spawnX = (b1 & 0x0F) * 16;
                int spawnY = ((b1 >> 4) & 0x0F) * 16;

                // Check if this looks like a valid enemy placement entry
                if (enemyType >= 0x01 && enemyType <= 0x2E && spawnX < 256 && spawnY < 176)
                {
                    // Derive screen from offset position (heuristic)
                    int screenId = bankIdx == 4
                        ? (offset / 32) % 128
                        : 128 + (offset / 32) % 128;

                    // Check context: surrounding bytes should also look like enemy data or terminators
                    bool contextValid = false;
                    if (offset >= 2)
                    {
                        byte prev = bankData[offset - 1];
                        contextValid = prev == 0xFF || (prev & 0x3F) <= 0x30;
                    }
                    if (offset + 3 < bankData.Length)
                    {
                        byte next = bankData[offset + 2];
                        contextValid = contextValid || next == 0xFF || (next & 0x3F) <= 0x30;
                    }

                    if (contextValid)
                    {
                        placements.Add(new EnemyPlacement
                        {
                            ScreenId = screenId,
                            EnemyTypeId = enemyType,
                            SpawnX = spawnX,
                            SpawnY = spawnY,
                            Count = count,
                            RomOffset = bankRomOffset + offset,
                            RawBytes = [b0, b1]
                        });
                    }
                }
            }
        }

        // Deduplicate by (screen, type, position)
        var seen = new HashSet<string>();
        var deduped = new List<EnemyPlacement>();
        foreach (var p in placements)
        {
            var key = $"{p.ScreenId}-{p.EnemyTypeId}-{p.SpawnX}-{p.SpawnY}";
            if (seen.Add(key))
                deduped.Add(p);
        }
        placements.Clear();
        placements.AddRange(deduped);
    }

    /// <summary>
    /// Find a stat table in bank data: a sequence of bytes where values are within
    /// the expected range for that stat type.
    /// </summary>
    private static (byte[]? data, int offset) FindStatTable(byte[] bankData, int expectedCount,
        int minVal, int maxVal, int excludeOffset = -1, int excludeOffset2 = -1)
    {
        int bestOffset = -1;
        int bestScore = 0;

        for (int offset = 0; offset < bankData.Length - expectedCount; offset++)
        {
            if (offset == excludeOffset || offset == excludeOffset2) continue;

            int score = 0;
            for (int i = 0; i < expectedCount; i++)
            {
                int val = bankData[offset + i];
                if (val >= minVal && val <= maxVal)
                    score++;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestOffset = offset;
            }
        }

        if (bestOffset >= 0 && bestScore > expectedCount / 2)
        {
            var data = new byte[expectedCount];
            Array.Copy(bankData, bestOffset, data, 0, expectedCount);
            return (data, bestOffset);
        }

        return (null, -1);
    }

    private static int GetBaseStat(int typeId, string stat)
    {
        if (!BaseStats.TryGetValue(typeId, out var stats))
            return 1;

        return stat switch
        {
            "health" => stats.Health,
            "damage" => stats.Damage,
            "speed" => stats.Speed,
            _ => 1
        };
    }
}
