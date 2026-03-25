namespace ZeldaDecoder.Items;

/// <summary>
/// Types of caves in the overworld.
/// </summary>
public enum CaveType
{
    ItemShop,
    PotionShop,
    HintCave,
    ItemPickup,
    PayForInfo,
    MoneyMaking,
    DungeonEntrance,
    Other
}

/// <summary>
/// An item available for purchase in a shop.
/// </summary>
public record ShopItem
{
    public required int ItemId { get; init; }
    public required int Price { get; init; }
}

/// <summary>
/// Shop data with items and prices.
/// </summary>
public record ShopData
{
    public required int ShopId { get; init; }
    public required List<ShopItem> Items { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}

/// <summary>
/// Cave data with type, contents, and overworld screen reference.
/// </summary>
public record CaveData
{
    public required int CaveId { get; init; }
    public required CaveType CaveType { get; init; }
    public required int ScreenId { get; init; }
    public required string Contents { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}

/// <summary>
/// Dungeon item location: which item is in which dungeon room.
/// </summary>
public record DungeonItem
{
    public required int DungeonNumber { get; init; }
    public required int RoomId { get; init; }
    public required int ItemId { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}

/// <summary>
/// Aggregated item data from the ROM.
/// </summary>
public record ItemDataCollection
{
    public required List<ShopData> Shops { get; init; }
    public required List<CaveData> Caves { get; init; }
    public required List<DungeonItem> DungeonItems { get; init; }
}
