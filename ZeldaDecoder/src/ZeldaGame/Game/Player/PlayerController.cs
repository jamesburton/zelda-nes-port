using ZeldaGame.Engine;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Player;

/// <summary>
/// Handles player movement with NES-faithful subpixel precision and grid correction.
/// Stub -- to be implemented in TDD GREEN phase.
/// </summary>
public static class PlayerController
{
    public const int SubPixelSpeed = 96;  // 96/256 per tick
    public const int TicksPerFrame = 4;
    public const int GridSize = 8;

    /// <summary>
    /// Updates player movement for one frame.
    /// </summary>
    public static void Update(PlayerState player, InputState input, CollisionMap collision)
    {
        // Stub -- TDD RED phase, will fail tests
    }

    /// <summary>
    /// Updates knockback movement for one frame.
    /// </summary>
    public static void UpdateKnockback(PlayerState player, CollisionMap collision)
    {
        // Stub -- TDD RED phase, will fail tests
    }
}
