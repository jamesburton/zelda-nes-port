using ZeldaGame.Engine;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Player;

/// <summary>
/// Handles player movement with NES-faithful subpixel precision and grid correction.
/// Movement speed: 4 ticks/frame * 96 subpixels/tick = 384 subpixels/frame = 1.5 pixels/frame.
/// Grid alignment: direction changes only at 8px boundaries. Perpendicular axis auto-corrects.
/// </summary>
public static class PlayerController
{
    public const int SubPixelSpeed = 96;  // 96/256 per tick (~0.375 pixels)
    public const int TicksPerFrame = 4;
    public const int GridSize = 8;
    public const int CollisionWidth = 8;   // NES-accurate 8x8 collision hitbox
    public const int CollisionHeight = 8;
    public const int CollisionOffsetX = 4; // Centered horizontally in 16px sprite
    public const int CollisionOffsetY = 8; // Bottom half of 16px sprite
    private const int KnockbackPixelsPerFrame = 4;

    /// <summary>
    /// Updates player movement for one frame.
    /// </summary>
    public static void Update(PlayerState player, InputState input, CollisionMap collision)
    {
        // Knockback overrides normal movement
        if (player.KnockbackTimer > 0)
        {
            UpdateKnockback(player, collision);
            return;
        }

        // Attacking prevents movement
        if (player.IsAttacking)
            return;

        var desiredDirection = input.GetDirection();

        // Determine if player is grid-aligned
        bool gridAligned = (player.X % GridSize == 0) && (player.Y % GridSize == 0);

        // Direction change only when grid-aligned
        if (desiredDirection != Direction.None && gridAligned)
        {
            player.Facing = desiredDirection;
        }

        // Move if input is in the current facing direction (or any direction when grid-aligned and just changed)
        bool wantsToMove = desiredDirection != Direction.None &&
                           (desiredDirection == player.Facing || gridAligned);

        if (wantsToMove)
        {
            int pixelsMoved = 0;

            for (int tick = 0; tick < TicksPerFrame; tick++)
            {
                // Calculate subpixel movement
                int dx = 0, dy = 0;
                int subAxis;

                switch (player.Facing)
                {
                    case Direction.Right:
                        subAxis = player.SubX + SubPixelSpeed;
                        dx = subAxis >> 8; // divide by 256
                        player.SubX = subAxis & 0xFF; // remainder
                        break;
                    case Direction.Left:
                        subAxis = player.SubX + SubPixelSpeed;
                        dx = -(subAxis >> 8);
                        player.SubX = subAxis & 0xFF;
                        break;
                    case Direction.Down:
                        subAxis = player.SubY + SubPixelSpeed;
                        dy = subAxis >> 8;
                        player.SubY = subAxis & 0xFF;
                        break;
                    case Direction.Up:
                        subAxis = player.SubY + SubPixelSpeed;
                        dy = -(subAxis >> 8);
                        player.SubY = subAxis & 0xFF;
                        break;
                }

                // Try to move pixel by pixel
                if (dx != 0)
                {
                    int newX = player.X + dx;
                    if (!collision.IsBlocked(newX + CollisionOffsetX, player.Y + CollisionOffsetY, CollisionWidth, CollisionHeight))
                    {
                        player.X = newX;
                        pixelsMoved += Math.Abs(dx);
                    }
                    else
                    {
                        player.SubX = 0; // Reset subpixel on collision
                    }

                    // Grid correction on perpendicular axis (Y) while moving horizontally
                    ApplyGridCorrection(player, collision, isHorizontal: true);
                }
                else if (dy != 0)
                {
                    int newY = player.Y + dy;
                    if (!collision.IsBlocked(player.X + CollisionOffsetX, newY + CollisionOffsetY, CollisionWidth, CollisionHeight))
                    {
                        player.Y = newY;
                        pixelsMoved += Math.Abs(dy);
                    }
                    else
                    {
                        player.SubY = 0; // Reset subpixel on collision
                    }

                    // Grid correction on perpendicular axis (X) while moving vertically
                    ApplyGridCorrection(player, collision, isHorizontal: false);
                }
            }

            player.IsMoving = true;

            // Update animation counter
            player.AnimationCounter += pixelsMoved;
            if (player.AnimationCounter >= GridSize)
            {
                player.AnimationFrame = 1 - player.AnimationFrame; // Toggle 0 <-> 1
                player.AnimationCounter -= GridSize;
            }
        }
        else
        {
            player.IsMoving = false;
            player.AnimationCounter = 0;
        }

        // Decrement invincibility
        if (player.InvincibilityTimer > 0)
            player.InvincibilityTimer--;
    }

    /// <summary>
    /// Updates knockback movement for one frame. Moves player in knockback direction,
    /// respecting collision. Decrements timer.
    /// </summary>
    public static void UpdateKnockback(PlayerState player, CollisionMap collision)
    {
        if (player.KnockbackTimer <= 0) return;

        int dx = 0, dy = 0;
        switch (player.KnockbackDirection)
        {
            case Direction.Right: dx = KnockbackPixelsPerFrame; break;
            case Direction.Left: dx = -KnockbackPixelsPerFrame; break;
            case Direction.Down: dy = KnockbackPixelsPerFrame; break;
            case Direction.Up: dy = -KnockbackPixelsPerFrame; break;
        }

        // Move pixel by pixel for knockback to handle collision precisely
        int absDx = Math.Abs(dx);
        int absDy = Math.Abs(dy);
        int stepX = dx != 0 ? Math.Sign(dx) : 0;
        int stepY = dy != 0 ? Math.Sign(dy) : 0;
        int steps = Math.Max(absDx, absDy);

        for (int i = 0; i < steps; i++)
        {
            int newX = player.X + stepX;
            int newY = player.Y + stepY;

            if (!collision.IsBlocked(newX + CollisionOffsetX, newY + CollisionOffsetY, CollisionWidth, CollisionHeight))
            {
                player.X = newX;
                player.Y = newY;
            }
            else
            {
                break; // Stop knockback at wall
            }
        }

        player.KnockbackTimer--;
    }

    /// <summary>
    /// Nudges the perpendicular axis toward the nearest grid line by 1px per tick.
    /// When moving horizontally, corrects Y. When moving vertically, corrects X.
    /// </summary>
    private static void ApplyGridCorrection(PlayerState player, CollisionMap collision, bool isHorizontal)
    {
        if (isHorizontal)
        {
            int remainder = player.Y % GridSize;
            if (remainder == 0) return;

            // Determine correction direction: toward nearest grid line
            int nudge;
            if (remainder <= GridSize / 2)
                nudge = -1; // Nudge down toward lower grid line
            else
                nudge = 1;  // Nudge up toward higher grid line

            int newY = player.Y + nudge;
            if (!collision.IsBlocked(player.X + CollisionOffsetX, newY + CollisionOffsetY, CollisionWidth, CollisionHeight))
            {
                player.Y = newY;
            }
        }
        else
        {
            int remainder = player.X % GridSize;
            if (remainder == 0) return;

            int nudge;
            if (remainder <= GridSize / 2)
                nudge = -1;
            else
                nudge = 1;

            int newX = player.X + nudge;
            if (!collision.IsBlocked(newX + CollisionOffsetX, player.Y + CollisionOffsetY, CollisionWidth, CollisionHeight))
            {
                player.X = newX;
            }
        }
    }
}
