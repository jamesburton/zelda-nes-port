using System.Drawing;
using ZeldaGame.Engine;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Projectile fired by an enemy (rocks, arrows, fireballs, sword beams).
/// Moves in a direction and deals contact damage to the player on overlap.
/// </summary>
public sealed class EnemyProjectile
{
    public int X { get; set; }
    public int Y { get; set; }
    public Direction Direction { get; set; }
    public int Speed { get; set; }
    public int Damage { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public string ProjectileType { get; set; } = "rock";

    /// <summary>For homing projectiles: target X position.</summary>
    public int? TargetX { get; set; }

    /// <summary>For homing projectiles: target Y position.</summary>
    public int? TargetY { get; set; }

    public const int HitboxSize = 8;

    public Rectangle GetHitbox() => new(X + 4, Y + 4, HitboxSize, HitboxSize);

    /// <summary>
    /// Update projectile position for one frame.
    /// </summary>
    public void Update()
    {
        if (!IsActive) return;

        if (TargetX.HasValue && TargetY.HasValue)
        {
            // Homing: move toward target
            int dx = TargetX.Value - X;
            int dy = TargetY.Value - Y;
            if (dx != 0) X += dx > 0 ? Math.Min(Speed, dx) : Math.Max(-Speed, dx);
            if (dy != 0) Y += dy > 0 ? Math.Min(Speed, dy) : Math.Max(-Speed, dy);

            // Deactivate when reaching target
            if (Math.Abs(dx) <= Speed && Math.Abs(dy) <= Speed)
                IsActive = false;
        }
        else
        {
            // Directional movement
            switch (Direction)
            {
                case Engine.Direction.Right: X += Speed; break;
                case Engine.Direction.Left:  X -= Speed; break;
                case Engine.Direction.Down:  Y += Speed; break;
                case Engine.Direction.Up:    Y -= Speed; break;
            }
        }

        // Off-screen check
        if (X < -16 || X > 272 || Y < -16 || Y > 192)
            IsActive = false;
    }
}
