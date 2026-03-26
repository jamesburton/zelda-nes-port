using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Root model for caves.json deserialization.
/// </summary>
public sealed class CavesFile
{
    [JsonPropertyName("caves")]
    public CaveFileEntry[] Caves { get; set; } = Array.Empty<CaveFileEntry>();
}

/// <summary>
/// A single cave entry from caves.json.
/// </summary>
public sealed class CaveFileEntry
{
    /// <summary>Unique cave identifier.</summary>
    [JsonPropertyName("caveId")]
    public int CaveId { get; set; }

    /// <summary>Cave type: "item", "shop", "hint", "sword".</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    /// <summary>Overworld screen ID where this cave is located.</summary>
    [JsonPropertyName("screenId")]
    public int ScreenId { get; set; }

    /// <summary>NPC text message displayed in the cave.</summary>
    [JsonPropertyName("npcText")]
    public string NpcText { get; set; } = "";

    /// <summary>Items available in this cave (for shops: with prices).</summary>
    [JsonPropertyName("items")]
    public CaveItemEntry[] Items { get; set; } = Array.Empty<CaveItemEntry>();

    /// <summary>Quest number this cave appears in (0 = both quests).</summary>
    [JsonPropertyName("quest")]
    public int Quest { get; set; }
}

/// <summary>
/// An item within a cave entry.
/// </summary>
public sealed class CaveItemEntry
{
    /// <summary>Item type identifier.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    /// <summary>Price in rupees (0 = free, for item caves/sword caves).</summary>
    [JsonPropertyName("price")]
    public int Price { get; set; }

    /// <summary>Additional parameter (dungeon number for keys, etc.).</summary>
    [JsonPropertyName("parameter")]
    public int Parameter { get; set; }
}
