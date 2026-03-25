using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Root wrapper for quest1.json / quest2.json deserialization.
/// </summary>
public sealed class QuestFile
{
    [JsonPropertyName("dungeons")]
    public DungeonEntry[] Dungeons { get; set; } = Array.Empty<DungeonEntry>();
}

/// <summary>
/// A single dungeon from quest JSON files.
/// </summary>
public sealed class DungeonEntry
{
    [JsonPropertyName("dungeonNumber")]
    public int DungeonNumber { get; set; }

    [JsonPropertyName("rooms")]
    public RoomEntry[] Rooms { get; set; } = Array.Empty<RoomEntry>();
}

/// <summary>
/// A single dungeon room.
/// </summary>
public sealed class RoomEntry
{
    [JsonPropertyName("position")]
    public int Position { get; set; }

    [JsonPropertyName("templateId")]
    public int TemplateId { get; set; }

    [JsonPropertyName("doorStates")]
    public DoorStates? DoorStates { get; set; }
}

/// <summary>
/// Door states for a dungeon room.
/// </summary>
public sealed class DoorStates
{
    [JsonPropertyName("North")]
    public string North { get; set; } = "Wall";

    [JsonPropertyName("South")]
    public string South { get; set; } = "Wall";

    [JsonPropertyName("East")]
    public string East { get; set; } = "Wall";

    [JsonPropertyName("West")]
    public string West { get; set; } = "Wall";
}
