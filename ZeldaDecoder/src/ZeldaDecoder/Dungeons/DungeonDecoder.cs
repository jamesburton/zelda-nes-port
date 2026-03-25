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
/// </summary>
public static class DungeonDecoder
{
    public static DungeonData DecodeDungeons(RomData rom)
    {
        throw new NotImplementedException();
    }
}
