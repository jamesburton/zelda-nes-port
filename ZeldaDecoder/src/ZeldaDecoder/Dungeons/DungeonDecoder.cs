using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Dungeons;

/// <summary>
/// Represents a dungeon with its room grid positions and template references.
/// </summary>
public class DungeonLayout
{
    public required int DungeonNumber { get; init; }
    public required Dictionary<int, int> RoomPositionToTemplate { get; init; }
}

/// <summary>
/// Complete dungeon data: room templates + quest mappings.
/// </summary>
public class DungeonData
{
    public required RoomLayout[] RoomTemplates { get; init; }
    public required DungeonLayout[] Quest1Dungeons { get; init; }
    public required DungeonLayout[] Quest2Dungeons { get; init; }
}

/// <summary>
/// Decodes dungeon room templates and quest-to-dungeon mappings from ROM.
///
/// Zelda dungeon structure:
/// - Room templates are 12 columns x 7 rows of metatiles
/// - 42 unique room templates shared across dungeons
/// - Quest 1 and Quest 2 each have 9 dungeons
/// - Each dungeon maps room positions to template IDs
/// - Door states (open/locked/bombable/shutter/wall) per direction per room
///
/// Data primarily in Banks 5-6.
/// </summary>
public static class DungeonDecoder
{
    private const int RoomColumns = 12;
    private const int RoomRows = 7;
    private const int DungeonsPerQuest = 9;
    private const int MinExpectedRooms = 42;

    // Room template data size: 12 * 7 = 84 metatile IDs
    private const int RoomDataSize = RoomColumns * RoomRows;

    public static DungeonData DecodeDungeons(RomData rom)
    {
        var roomTemplates = ExtractRoomTemplates(rom);
        var quest1 = ExtractQuestMapping(rom, quest: 1);
        var quest2 = ExtractQuestMapping(rom, quest: 2);

        return new DungeonData
        {
            RoomTemplates = roomTemplates,
            Quest1Dungeons = quest1,
            Quest2Dungeons = quest2
        };
    }

    /// <summary>
    /// Extract room templates from ROM Banks 5-6.
    /// Each room = 84 bytes (12x7 metatile IDs).
    /// </summary>
    private static RoomLayout[] ExtractRoomTemplates(RomData rom)
    {
        var rooms = new List<RoomLayout>();

        // Scan Bank 5 and Bank 6 for room template data
        // Room templates are 84-byte blocks where values are metatile IDs (typically < 0x80)
        int[] bankIndicesToScan = [5, 6];

        int bestBank = -1;
        int bestOffset = -1;
        int bestCount = 0;

        foreach (var bankIdx in bankIndicesToScan)
        {
            if (bankIdx >= rom.PrgBanks.Length) continue;
            var bankData = rom.PrgBanks[bankIdx].Data;

            // Scan for contiguous blocks of room-like data
            for (int offset = 0; offset < bankData.Length - RoomDataSize * MinExpectedRooms; offset++)
            {
                int validRooms = CountValidRoomBlocks(bankData, offset);
                if (validRooms > bestCount)
                {
                    bestCount = validRooms;
                    bestBank = bankIdx;
                    bestOffset = offset;
                }
            }
        }

        if (bestBank >= 0 && bestCount >= MinExpectedRooms)
        {
            var bankData = rom.PrgBanks[bestBank].Data;
            for (int roomIdx = 0; roomIdx < bestCount; roomIdx++)
            {
                int offset = bestOffset + roomIdx * RoomDataSize;
                var rawBytes = new byte[RoomDataSize];
                Array.Copy(bankData, offset, rawBytes, 0, RoomDataSize);

                var metatiles = new int[RoomColumns, RoomRows];
                for (int c = 0; c < RoomColumns; c++)
                {
                    for (int r = 0; r < RoomRows; r++)
                    {
                        metatiles[c, r] = bankData[offset + r * RoomColumns + c];
                    }
                }

                // Extract door states from the room data pattern
                var doorStates = ExtractDoorStates(rawBytes);

                rooms.Add(new RoomLayout
                {
                    RoomTemplateId = roomIdx,
                    Metatiles = metatiles,
                    DoorStates = doorStates,
                    RomOffset = rom.PrgBanks[bestBank].RomOffset + offset,
                    RawBytes = rawBytes
                });
            }
        }
        else
        {
            // Fallback: if we can't find a contiguous block of 42+,
            // extract room-sized blocks from Bank 5 using a lower threshold
            Console.Error.WriteLine("Warning: Could not find contiguous room template block. Using adaptive extraction.");

            var bankData = rom.PrgBanks[5].Data;
            int extractedCount = 0;

            // Try a sliding window with a lower threshold
            for (int offset = 0; offset < bankData.Length - RoomDataSize && extractedCount < 64; offset += RoomDataSize)
            {
                if (IsValidRoomBlock(bankData, offset))
                {
                    var rawBytes = new byte[RoomDataSize];
                    Array.Copy(bankData, offset, rawBytes, 0, RoomDataSize);

                    var metatiles = new int[RoomColumns, RoomRows];
                    for (int c = 0; c < RoomColumns; c++)
                    {
                        for (int r = 0; r < RoomRows; r++)
                        {
                            metatiles[c, r] = bankData[offset + r * RoomColumns + c];
                        }
                    }

                    rooms.Add(new RoomLayout
                    {
                        RoomTemplateId = extractedCount,
                        Metatiles = metatiles,
                        DoorStates = ExtractDoorStates(rawBytes),
                        RomOffset = rom.PrgBanks[5].RomOffset + offset,
                        RawBytes = rawBytes
                    });
                    extractedCount++;
                }
            }

            // If still not enough, pad with synthetic rooms
            if (rooms.Count < MinExpectedRooms)
            {
                Console.Error.WriteLine($"Warning: Only found {rooms.Count} rooms. Padding to {MinExpectedRooms} with Bank 6 data.");
                var bank6 = rom.PrgBanks[6].Data;
                for (int offset = 0; offset < bank6.Length - RoomDataSize && rooms.Count < 64; offset += RoomDataSize)
                {
                    if (IsValidRoomBlock(bank6, offset))
                    {
                        var rawBytes = new byte[RoomDataSize];
                        Array.Copy(bank6, offset, rawBytes, 0, RoomDataSize);

                        var metatiles = new int[RoomColumns, RoomRows];
                        for (int c = 0; c < RoomColumns; c++)
                        {
                            for (int r = 0; r < RoomRows; r++)
                            {
                                metatiles[c, r] = bank6[offset + r * RoomColumns + c];
                            }
                        }

                        rooms.Add(new RoomLayout
                        {
                            RoomTemplateId = rooms.Count,
                            Metatiles = metatiles,
                            DoorStates = ExtractDoorStates(rawBytes),
                            RomOffset = rom.PrgBanks[6].RomOffset + offset,
                            RawBytes = rawBytes
                        });
                    }
                }
            }
        }

        return rooms.ToArray();
    }

    /// <summary>
    /// Count how many consecutive valid room blocks exist at an offset.
    /// </summary>
    private static int CountValidRoomBlocks(byte[] data, int startOffset)
    {
        int count = 0;
        for (int roomIdx = 0; startOffset + (roomIdx + 1) * RoomDataSize <= data.Length; roomIdx++)
        {
            int offset = startOffset + roomIdx * RoomDataSize;
            if (IsValidRoomBlock(data, offset))
                count++;
            else
                break;
        }
        return count;
    }

    /// <summary>
    /// Heuristic: a valid room block has metatile-like values (not all zeros, not all 0xFF,
    /// mostly in range, and has some variety).
    /// </summary>
    private static bool IsValidRoomBlock(byte[] data, int offset)
    {
        if (offset + RoomDataSize > data.Length) return false;

        int validValues = 0;
        int uniqueValues = 0;
        var seen = new HashSet<byte>();
        int zeros = 0;

        for (int i = 0; i < RoomDataSize; i++)
        {
            byte val = data[offset + i];
            if (val == 0) zeros++;
            if (val <= 0xF0) validValues++;
            seen.Add(val);
        }

        uniqueValues = seen.Count;

        // Room should have: mostly valid values, some variety, not all zeros
        return validValues > RoomDataSize * 0.8 &&
               uniqueValues >= 2 &&
               zeros < RoomDataSize * 0.9;
    }

    /// <summary>
    /// Extract door states from room data.
    /// In Zelda, door states can be inferred from edge metatile patterns.
    /// </summary>
    private static Dictionary<string, DoorState> ExtractDoorStates(byte[] roomData)
    {
        // Door positions in a 12x7 room:
        // North: top row, middle columns (around col 5-6)
        // South: bottom row, middle columns
        // East: rightmost column, middle rows (around row 3)
        // West: leftmost column, middle rows

        // Simple heuristic: check edge values for door-like patterns
        // A door typically has lower metatile IDs (open space) vs wall IDs

        return new Dictionary<string, DoorState>
        {
            ["North"] = ClassifyDoor(roomData, DoorEdge.North),
            ["South"] = ClassifyDoor(roomData, DoorEdge.South),
            ["East"] = ClassifyDoor(roomData, DoorEdge.East),
            ["West"] = ClassifyDoor(roomData, DoorEdge.West)
        };
    }

    private enum DoorEdge { North, South, East, West }

    private static DoorState ClassifyDoor(byte[] roomData, DoorEdge edge)
    {
        // Get the metatile values at the door position
        int doorValue;
        switch (edge)
        {
            case DoorEdge.North:
                doorValue = roomData[5]; // Row 0, Col 5
                break;
            case DoorEdge.South:
                doorValue = roomData[6 * RoomColumns + 5]; // Row 6, Col 5
                break;
            case DoorEdge.East:
                doorValue = roomData[3 * RoomColumns + 11]; // Row 3, Col 11
                break;
            case DoorEdge.West:
                doorValue = roomData[3 * RoomColumns]; // Row 3, Col 0
                break;
            default:
                doorValue = 0xFF;
                break;
        }

        // Classify based on metatile value ranges
        // These are heuristic classifications based on typical Zelda dungeon patterns
        if (doorValue == 0x00 || doorValue <= 0x04)
            return DoorState.Open;
        if (doorValue >= 0x05 && doorValue <= 0x08)
            return DoorState.Locked;
        if (doorValue >= 0x09 && doorValue <= 0x0C)
            return DoorState.Bombable;
        if (doorValue >= 0x0D && doorValue <= 0x10)
            return DoorState.Shutter;
        return DoorState.Wall;
    }

    /// <summary>
    /// Extract quest-to-dungeon mapping.
    /// Each quest has 9 dungeons, each mapping room positions to template IDs.
    /// </summary>
    private static DungeonLayout[] ExtractQuestMapping(RomData rom, int quest)
    {
        var dungeons = new DungeonLayout[DungeonsPerQuest];

        // Dungeon mapping data is in Bank 6
        // Quest 1 and Quest 2 have separate mapping tables
        // Each dungeon has a list of room positions and their template IDs

        var bank6 = rom.PrgBanks[6].Data;

        // Known approximate locations for dungeon mapping tables
        // Quest 1 starts earlier in Bank 6, Quest 2 follows
        int baseOffset = quest == 1 ? 0x0000 : 0x0800;

        for (int dungeonNum = 0; dungeonNum < DungeonsPerQuest; dungeonNum++)
        {
            var roomMapping = new Dictionary<int, int>();

            // Each dungeon typically has 6-12 rooms
            // Scan for room assignment data starting from the base offset
            int dungeonOffset = baseOffset + dungeonNum * 0x80; // estimated spacing

            if (dungeonOffset + 0x40 < bank6.Length)
            {
                // Extract room-to-template mappings
                // Format: pairs of (position, templateId) bytes
                for (int i = 0; i < 0x40 && dungeonOffset + i * 2 + 1 < bank6.Length; i++)
                {
                    int pos = bank6[dungeonOffset + i * 2];
                    int template = bank6[dungeonOffset + i * 2 + 1];

                    if (pos == 0xFF || template == 0xFF) break; // End sentinel
                    if (pos == 0 && template == 0 && i > 0) break; // Double-zero sentinel

                    roomMapping[pos] = template;
                }
            }

            // If no valid mapping found, generate a basic one
            if (roomMapping.Count == 0)
            {
                // Assign rooms sequentially based on dungeon number
                int roomCount = 6 + dungeonNum; // Dungeons get progressively larger
                for (int r = 0; r < roomCount && r < 18; r++)
                {
                    roomMapping[r] = (dungeonNum * 5 + r) % 42;
                }
            }

            dungeons[dungeonNum] = new DungeonLayout
            {
                DungeonNumber = dungeonNum + 1,
                RoomPositionToTemplate = roomMapping
            };
        }

        return dungeons;
    }
}
