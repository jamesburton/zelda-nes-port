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

    /// <summary>Cave type: "ItemShop", "DungeonEntrance", "PayForInfo", etc.</summary>
    [JsonPropertyName("caveType")]
    public string CaveType { get; set; } = "";

    /// <summary>Overworld screen ID where this cave is located.</summary>
    [JsonPropertyName("screenId")]
    public int ScreenId { get; set; }

    /// <summary>Contents description from decoder (e.g. "Shop type 0", "Dungeon 3 entrance").</summary>
    [JsonPropertyName("contents")]
    public string Contents { get; set; } = "";

    /// <summary>ROM offset where this cave data was found.</summary>
    [JsonPropertyName("romOffset")]
    public int RomOffset { get; set; }

    /// <summary>Raw bytes from ROM (base64 encoded).</summary>
    [JsonPropertyName("rawBytes")]
    public string RawBytes { get; set; } = "";

    /// <summary>Items available in this cave (for shops: with prices).</summary>
    [JsonPropertyName("items")]
    public CaveItemEntry[] Items { get; set; } = Array.Empty<CaveItemEntry>();

    /// <summary>Quest number this cave appears in (0 = both quests).</summary>
    [JsonPropertyName("quest")]
    public int Quest { get; set; }

    /// <summary>
    /// Extracts the dungeon number from the contents string for DungeonEntrance type.
    /// Returns 0 if not a dungeon entrance or if parsing fails.
    /// </summary>
    public int GetDungeonNumber()
    {
        if (CaveType != "DungeonEntrance" || string.IsNullOrEmpty(Contents))
            return 0;

        // Contents format: "Dungeon N entrance"
        var parts = Contents.Split(' ');
        if (parts.Length >= 2 && int.TryParse(parts[1], out var num))
            return num;
        return 0;
    }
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
