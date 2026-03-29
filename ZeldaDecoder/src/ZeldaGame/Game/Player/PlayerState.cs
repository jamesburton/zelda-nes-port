using ZeldaGame.Engine;
using ZeldaGame.Game.Items;

namespace ZeldaGame.Game.Player;

/// <summary>
/// Stores all mutable player state: position, direction, health, animation, and combat state.
/// Position is in game-area coordinates (relative to HUD bottom edge).
/// </summary>
public sealed class PlayerState
{
    // --- Position (pixel + subpixel) ---
    public int X { get; set; } = 120;
    public int Y { get; set; } = 88;  // NES Zelda starts Link near center of starting screen (grid-aligned to 8px)

    /// <summary>Subpixel accumulator for X (0-255 range, 256 = 1 full pixel).</summary>
    public int SubX { get; set; }

    /// <summary>Subpixel accumulator for Y (0-255 range, 256 = 1 full pixel).</summary>
    public int SubY { get; set; }

    // --- Direction and movement ---
    public Direction Facing { get; set; } = Direction.Up;
    public bool IsMoving { get; set; }

    // --- Health ---
    /// <summary>HP in half-hearts. 6 = 3 full hearts.</summary>
    public int HP { get; set; } = 6;
    public int MaxHP { get; set; } = 6;

    // --- Combat ---
    public bool IsAttacking { get; set; }

    /// <summary>Frame counter for current sword attack (0-11).</summary>
    public int AttackFrame { get; set; }

    /// <summary>Tracks which enemies have been hit during the current sword swing.</summary>
    public HashSet<int> HitEnemiesThisSwing { get; set; } = new();

    // --- Animation ---
    /// <summary>0 or 1 for walking animation frame.</summary>
    public int AnimationFrame { get; set; }

    /// <summary>Pixel distance counter, toggles AnimationFrame every 8px.</summary>
    public int AnimationCounter { get; set; }

    // --- Invincibility and Knockback ---
    /// <summary>Frames remaining of invincibility after taking damage (0 = vulnerable).</summary>
    public int InvincibilityTimer { get; set; }

    /// <summary>Frames remaining of knockback movement.</summary>
    public int KnockbackTimer { get; set; }

    /// <summary>Direction of knockback push.</summary>
    public Direction KnockbackDirection { get; set; } = Direction.None;

    // --- Inventory ---
    /// <summary>Player's inventory tracking all collected items and equipped B-weapon.</summary>
    public Inventory Inventory { get; set; } = new();

    // --- Status effects ---
    /// <summary>Frames remaining of sword disabled (from Bubble contact). 0 = sword usable.</summary>
    public int SwordDisabledTimer { get; set; }

    // --- Death/Continue ---
    /// <summary>Number of times player has continued after death.</summary>
    public int RetryCount { get; set; }

    /// <summary>True if the player died while in a dungeon.</summary>
    public bool DiedInDungeon { get; set; }

    /// <summary>The dungeon number where the player died (1-9).</summary>
    public int CurrentDungeonNumber { get; set; }
}
