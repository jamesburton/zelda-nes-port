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

    /// <summary>Frames remaining of stun effect (boomerang). 0 = not stunned.</summary>
    public int StunTimer { get; set; }

    /// <summary>Enemy hitbox width (16x16 like player).</summary>
    public const int HitboxSize = 16;
}

/// <summary>
/// Manages enemy instances for the current screen.
/// Enemies are static in Phase 2 (no AI movement -- Phase 3).
/// Handles loading enemies per screen and tracking alive/dead state.
/// </summary>
public sealed class EnemyManager
{
    /// <summary>Active enemy instances for the current screen.</summary>
    public List<EnemyInstance> Enemies { get; private set; } = new();

    /// <summary>
    /// Loads enemies for a given screen. In Phase 2, creates placeholder enemies
    /// at fixed positions. Actual enemy data loading in Phase 3.
    /// </summary>
    public void LoadForScreen(int screenId)
    {
        Enemies.Clear();
        // Phase 2: no dynamic loading. Enemies can be added manually for testing.
        // Phase 3 will load from decoded enemy placement data.
    }

    /// <summary>
    /// Adds a test/placeholder enemy at the given position.
    /// </summary>
    public void AddEnemy(int x, int y, int hp, int contactDamage, int spriteId = 0)
    {
        Enemies.Add(new EnemyInstance
        {
            X = x,
            Y = y,
            HP = hp,
            MaxHP = hp,
            ContactDamage = contactDamage,
            SpriteId = spriteId,
            IsAlive = true
        });
    }

    /// <summary>
    /// Removes dead enemies from the list.
    /// </summary>
    public void CleanupDead()
    {
        Enemies.RemoveAll(e => !e.IsAlive);
    }
}
