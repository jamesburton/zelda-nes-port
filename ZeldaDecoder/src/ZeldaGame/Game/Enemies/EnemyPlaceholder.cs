namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Represents a single enemy instance in the game world.
/// Static in Phase 2 (no AI movement -- AI is Phase 3).
/// </summary>
public sealed class EnemyInstance
{
    private static int _nextId;

    public int Id { get; } = _nextId++;
    public int X { get; set; }
    public int Y { get; set; }
    public int HP { get; set; }
    public int MaxHP { get; set; }
    public int ContactDamage { get; set; } = 1;
    public int SpriteId { get; set; }
    public bool IsAlive { get; set; } = true;

    /// <summary>Frames remaining of hit flash visual effect.</summary>
    public int HitFlashTimer { get; set; }

    /// <summary>Enemy hitbox width (16x16 like player).</summary>
    public const int HitboxSize = 16;
}
