using System.Text.Json.Serialization;

namespace ZeldaGame.Data;

/// <summary>
/// Root model for enemies.json deserialization.
/// Contains enemy placement data extracted by the decoder.
/// </summary>
public sealed class EnemiesFile
{
    [JsonPropertyName("screens")]
    public EnemyScreenData[] Screens { get; set; } = Array.Empty<EnemyScreenData>();
}

/// <summary>
/// Enemy placement data for a single screen.
/// </summary>
public sealed class EnemyScreenData
{
    [JsonPropertyName("screenId")]
    public int ScreenId { get; set; }

    [JsonPropertyName("enemies")]
    public EnemyPlacement[] Enemies { get; set; } = Array.Empty<EnemyPlacement>();
}

/// <summary>
/// Individual enemy placement from decoder data.
/// </summary>
public sealed class EnemyPlacement
{
    [JsonPropertyName("typeId")]
    public string TypeId { get; set; } = "";

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; } = 1;

    /// <summary>Raw NES type byte from ROM. Used for type identification.</summary>
    [JsonPropertyName("rawType")]
    public int RawType { get; set; }
}
