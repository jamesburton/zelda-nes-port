namespace ZeldaDecoder.Dungeons;

public enum DoorState
{
    Wall,
    Open,
    Locked,
    Bombable,
    Shutter
}

/// <summary>
/// Represents a dungeon room template (12 columns x 7 rows of metatiles).
/// </summary>
public class RoomLayout
{
    /// <summary>Room template ID.</summary>
    public required int RoomTemplateId { get; init; }

    /// <summary>Metatile grid: 12 columns x 7 rows.</summary>
    public required int[,] Metatiles { get; init; }

    /// <summary>Door states: North, South, East, West.</summary>
    public required Dictionary<string, DoorState> DoorStates { get; init; }

    /// <summary>ROM offset where this room was read from.</summary>
    public required int RomOffset { get; init; }

    /// <summary>Raw bytes of this room's data.</summary>
    public required byte[] RawBytes { get; init; }
}
