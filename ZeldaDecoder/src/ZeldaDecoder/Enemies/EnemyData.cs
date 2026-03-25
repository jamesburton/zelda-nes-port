namespace ZeldaDecoder.Enemies;

/// <summary>
/// Behavior categories for enemy types in Zelda.
/// </summary>
public enum BehaviorCategory
{
    Wanderer,
    Chaser,
    Shooter,
    Stationary,
    Boss
}

/// <summary>
/// Defines an enemy type with stats and behavior.
/// </summary>
public record EnemyType
{
    public required int TypeId { get; init; }
    public required string Name { get; init; }
    public required int Health { get; init; }
    public required int Damage { get; init; }
    public required int Speed { get; init; }
    public required BehaviorCategory BehaviorCategory { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}

/// <summary>
/// Defines where an enemy spawns on a given screen or room.
/// </summary>
public record EnemyPlacement
{
    public required int ScreenId { get; init; }
    public required int EnemyTypeId { get; init; }
    public required int SpawnX { get; init; }
    public required int SpawnY { get; init; }
    public required int Count { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}
