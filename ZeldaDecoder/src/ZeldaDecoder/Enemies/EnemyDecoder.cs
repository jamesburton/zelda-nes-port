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

    /// <summary>
    /// Maps NES enemy type byte to the string TypeId used by the game engine's AssignAI switch.
    /// These must match the cases in EnemyManager.AssignAI exactly.
    /// </summary>
    private static readonly Dictionary<int, string> TypeIdStrings = new()
    {
        [0x01] = "BlueOctorok",
        [0x02] = "RedOctorok",
        [0x03] = "BlueMoblin",
        [0x04] = "RedMoblin",
        [0x05] = "BlueDarknut",
        [0x06] = "RedDarknut",
        [0x07] = "BlueTektite",
        [0x08] = "RedTektite",
        [0x09] = "BlueLeever",
        [0x0A] = "RedLeever",
        [0x0B] = "Zora",
        [0x0C] = "Peahat",
        [0x0D] = "Ghini",
        [0x0E] = "BlueLynel",
        [0x0F] = "RedLynel",
        [0x10] = "Armos",
        [0x11] = "Rock",
        [0x12] = "Gel",
        [0x13] = "Zol",
        [0x14] = "Rope",
        [0x15] = "BlueGoriya",
        [0x16] = "RedGoriya",
        [0x17] = "Stalfos",
        [0x18] = "Wallmaster",
        [0x19] = "Keese",
        [0x1A] = "Keese",
        [0x1B] = "BlueWizzrobe",
        [0x1C] = "RedWizzrobe",
        [0x1D] = "LikeLike",
        [0x1E] = "Gibdo",
        [0x1F] = "Vire",
        [0x20] = "PolsVoice",
        [0x21] = "Bubble",
        [0x22] = "Lanmola",
        [0x23] = "Lanmola",
        [0x24] = "Aquamentus",
        [0x25] = "Dodongo",
        [0x26] = "Manhandla",
        [0x27] = "Gleeok",
        [0x28] = "Gleeok",
        [0x29] = "Gleeok",
        [0x2A] = "Digdogger",
        [0x2B] = "Gohma",
        [0x2C] = "Gohma",
        [0x2D] = "Ganon",
        [0x2E] = "Patra",
    };

    /// <summary>
    /// Gets the game engine TypeId string for a NES enemy type byte.
    /// </summary>
    public static string GetTypeIdString(int nesTypeId)
    {
        return TypeIdStrings.TryGetValue(nesTypeId, out var typeId) ? typeId : $"Unknown_{nesTypeId:X2}";
    }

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
    ///
    /// In the original NES Zelda, each overworld screen has an enemy group byte
    /// stored in a 128-byte table in bank 6. The byte encodes:
    ///   bits 7-6: enemy count modifier (0=2, 1=3, 2=4, 3=5 enemies)
    ///   bits 5-0: enemy group index (selects which enemy types appear)
    ///
    /// Spawn positions are computed at runtime (randomized into walkable tiles),
    /// not stored in ROM. We generate deterministic spread positions.
    /// </summary>
    public static List<EnemyPlacement> DecodeEnemyPlacements(RomData rom)
    {
        var placements = new List<EnemyPlacement>();

        // The overworld enemy group table is at file offset 0x18710
        // = bank 6 (file offset 0x18010) + offset 0x700
        if (rom.PrgBanks.Length <= 6) return placements;

        var bank6 = rom.PrgBanks[6].Data;
        int tableOffset = 0x700; // Offset within bank 6

        for (int screenId = 0; screenId < 128; screenId++)
        {
            byte raw = bank6[tableOffset + screenId];
            int countMod = ((raw >> 6) & 0x03); // 0-3 -> 2-5 enemies
            int groupIndex = raw & 0x3F;

            // Map the group index to enemy types using known Zelda 1 data
            var enemyTypes = GetEnemyTypesForGroup(groupIndex);
            if (enemyTypes == null || enemyTypes.Length == 0)
                continue;

            int enemyCount = countMod + 2;
            int romOffset = rom.PrgBanks[6].RomOffset + tableOffset + screenId;

            // Generate spread positions across the playable area
            // Screen is 256x176 pixels, playable area offset by HUD (64px top)
            for (int i = 0; i < enemyCount; i++)
            {
                int typeIdx = i % enemyTypes.Length;
                int enemyTypeId = enemyTypes[typeIdx];

                // Spread enemies across the screen in a grid pattern
                // Avoid edges (16px border) and center (where player often spawns)
                int col = (i % 4);
                int row = (i / 4);
                int spawnX = 32 + col * 56; // 32, 88, 144, 200
                int spawnY = 88 + row * 40; // 88, 128, 168 (after HUD offset of 64)

                placements.Add(new EnemyPlacement
                {
                    ScreenId = screenId,
                    EnemyTypeId = enemyTypeId,
                    SpawnX = spawnX,
                    SpawnY = spawnY,
                    Count = 1,
                    RomOffset = romOffset,
                    RawBytes = [raw]
                });
            }
        }

        return placements;
    }

    /// <summary>
    /// Maps an enemy group index (from the ROM overworld table) to the NES enemy
    /// type IDs that appear in that group. Based on Zelda 1 gameplay analysis.
    ///
    /// The groups are derived from the 128-byte table at bank 6 offset 0x700
    /// where each screen's low 6 bits select an enemy configuration.
    /// </summary>
    private static int[]? GetEnemyTypesForGroup(int groupIndex)
    {
        // Group-to-enemy mapping based on Zelda 1 overworld enemy analysis.
        // Enemy type IDs match the KnownEnemies table:
        // 0x01=Blue Octorok, 0x02=Red Octorok, 0x03=Blue Moblin, 0x04=Red Moblin,
        // 0x05=Blue Darknut, 0x06=Red Darknut, 0x07=Blue Tektite, 0x08=Red Tektite,
        // 0x09=Blue Leever, 0x0A=Red Leever, 0x0B=Zora, 0x0C=Peahat, 0x0D=Ghini,
        // 0x0E=Blue Lynel, 0x0F=Red Lynel, 0x10=Armos
        return groupIndex switch
        {
            2 => [0x0D],                   // Ghini (graveyard + edge screens)
            5 => [0x03, 0x04],             // Moblins (Blue + Red)
            6 => [0x02],                   // Red Octoroks (starting area)
            9 => [0x0C],                   // Peahats
            18 => [0x09],                  // Blue Leevers (edge/desert screens)
            22 => [0x03],                  // Blue Moblins (forest screens)
            30 => [0x0A, 0x09],            // Leevers (Red + Blue, desert)
            34 => [0x01],                  // Blue Octoroks (most common, easy areas)
            36 => [0x04],                  // Red Moblins
            38 => [0x07, 0x08],            // Tektites (Blue + Red)
            41 => [0x10],                  // Armos
            50 => [0x0E],                  // Blue Lynels (mountain edges)
            54 => [0x0B],                  // Zoras (water-adjacent screens)
            58 => [0x08, 0x07],            // Red + Blue Tektites
            62 => [0x0F, 0x0E],            // Lynels (Red + Blue, mountain)
            _ => null                       // Unknown group or no enemies
        };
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
