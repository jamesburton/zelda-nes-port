using ZeldaGame.Engine;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Represents a single enemy instance in the game world.
/// Extended in Phase 3 with AI, type info, subpixel movement, and combat state.
/// </summary>
public sealed class EnemyInstance
{
    private static int _nextId;

    public int Id { get; } = _nextId++;

    // --- Position (pixel + subpixel) ---
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Subpixel accumulator for X (0-255 range, 256 = 1 full pixel).</summary>
    public int SubX { get; set; }

    /// <summary>Subpixel accumulator for Y (0-255 range, 256 = 1 full pixel).</summary>
    public int SubY { get; set; }

    // --- Type and identity ---
    /// <summary>Enemy type identifier (e.g., "RedOctorok", "BlueDarknut").</summary>
    public string TypeId { get; set; } = "";

    /// <summary>Direction the enemy is currently facing.</summary>
    public Direction Facing { get; set; } = Direction.Down;

    // --- Health and combat ---
    public int HP { get; set; }
    public int MaxHP { get; set; }
    public int ContactDamage { get; set; } = 1;
    public int Speed { get; set; } = 1;
    public bool IsAlive { get; set; } = true;

    /// <summary>Drop group for the deterministic drop counter.</summary>
    public EnemyDropGroup DropGroup { get; set; } = EnemyDropGroup.X;

    /// <summary>Bitmask for weapon immunities (e.g., shield blocks from front).</summary>
    public int ImmunityFlags { get; set; }

    // --- Timers ---
    /// <summary>Frames remaining of hit flash visual effect.</summary>
    public int HitFlashTimer { get; set; }

    /// <summary>Frames remaining of stun (from boomerang etc.).</summary>
    public int StunTimer { get; set; }

    /// <summary>General-purpose timer for AI state machines.</summary>
    public int ObjectTimer { get; set; }

    // --- Movement and animation ---
    public bool IsMoving { get; set; }

    /// <summary>0 or 1 for walking animation frame.</summary>
    public int AnimationFrame { get; set; }

    /// <summary>Counter for animation frame timing.</summary>
    public int AnimationTimer { get; set; }

    // --- AI ---
    /// <summary>AI behavior controller. Null for passive/static enemies.</summary>
    public EnemyBase? AI { get; set; }

    // --- Sprite ---
    public int SpriteId { get; set; }

    /// <summary>Enemy hitbox width (16x16 like player).</summary>
    public const int HitboxSize = 16;

    /// <summary>
    /// Applies stats from the curated EnemyStats table for the given type.
    /// </summary>
    public void ApplyStats(string typeId)
    {
        TypeId = typeId;
        var stat = EnemyStats.Get(typeId);
        HP = stat.HP;
        MaxHP = stat.HP;
        ContactDamage = stat.ContactDamage;
        Speed = stat.Speed;
        DropGroup = stat.DropGroup;
        ImmunityFlags = stat.ImmunityFlags;
    }
}
