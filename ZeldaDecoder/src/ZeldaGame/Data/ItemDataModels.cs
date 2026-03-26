using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Root model for items.json deserialization.
/// Contains item placement data for overworld and dungeon rooms.
/// </summary>
public sealed class ItemsFile
{
    [JsonPropertyName("items")]
    public ItemEntry[] Items { get; set; } = Array.Empty<ItemEntry>();
}

/// <summary>
/// A single item placement entry from items.json.
/// </summary>
public sealed class ItemEntry
{
    /// <summary>Item type identifier matching ItemId enum.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    /// <summary>Screen or room ID where this item is located.</summary>
    [JsonPropertyName("locationId")]
    public int LocationId { get; set; }

    /// <summary>Grid X position within the screen/room.</summary>
    [JsonPropertyName("gridX")]
    public int GridX { get; set; }

    /// <summary>Grid Y position within the screen/room.</summary>
    [JsonPropertyName("gridY")]
    public int GridY { get; set; }

    /// <summary>Optional cave ID this item belongs to (0 = not in cave).</summary>
    [JsonPropertyName("caveId")]
    public int CaveId { get; set; }

    /// <summary>Quest number this item appears in (0 = both quests).</summary>
    [JsonPropertyName("quest")]
    public int Quest { get; set; }

    /// <summary>Price in rupees (for shop items, 0 = free/not a shop).</summary>
    [JsonPropertyName("price")]
    public int Price { get; set; }

    /// <summary>Additional parameter (dungeon number for keys/maps/compass).</summary>
    [JsonPropertyName("parameter")]
    public int Parameter { get; set; }
}
