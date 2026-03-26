using System.Drawing;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Abstract base class for all weapon projectiles.
/// Provides position, direction, damage, hitbox, and lifecycle management.
/// </summary>
public abstract class Projectile
{
    public int X { get; set; }
    public int Y { get; set; }
    public bool IsActive { get; set; } = true;
    public Direction Direction { get; set; }
    public int Damage { get; set; }

    /// <summary>Hitbox size in pixels (default 8x8 for projectiles).</summary>
    public virtual int HitboxWidth => 8;
    public virtual int HitboxHeight => 8;

    public Rectangle GetHitbox() => new(X, Y, HitboxWidth, HitboxHeight);

    /// <summary>
    /// Update projectile state for one frame: move, check collisions, deal damage.
    /// </summary>
    public abstract void Update(List<EnemyInstance> enemies, CollisionMap collision);

    /// <summary>
    /// Checks if this projectile is off-screen and deactivates if so.
    /// Screen area: 0-255 X, 0-175 Y (game area below HUD).
    /// </summary>
    protected void CheckOffScreen()
    {
        if (X < -16 || X > 272 || Y < -16 || Y > 192)
            IsActive = false;
    }

    /// <summary>
    /// Checks hitbox overlap with alive enemies and applies damage/effects.
    /// Returns true if any enemy was hit.
    /// </summary>
    protected bool CheckEnemyHits(List<EnemyInstance> enemies)
    {
        var myRect = GetHitbox();
        bool hitAny = false;

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;

            var enemyRect = new Rectangle(enemy.X, enemy.Y, EnemyInstance.HitboxSize, EnemyInstance.HitboxSize);
            if (myRect.IntersectsWith(enemyRect))
            {
                OnEnemyHit(enemy);
                hitAny = true;
            }
        }

        return hitAny;
    }

    /// <summary>
    /// Called when this projectile hits an enemy. Default: deal damage and flash.
    /// Subclasses override for special behavior (e.g., boomerang stun).
    /// </summary>
    protected virtual void OnEnemyHit(EnemyInstance enemy)
    {
        enemy.HP -= Damage;
        if (enemy.HP <= 0)
            enemy.IsAlive = false;
        enemy.HitFlashTimer = 8;
    }

    /// <summary>
    /// Moves the projectile by speed in its facing direction.
    /// </summary>
    protected void MoveInDirection(int speed)
    {
        switch (Direction)
        {
            case Engine.Direction.Right: X += speed; break;
            case Engine.Direction.Left:  X -= speed; break;
            case Engine.Direction.Down:  Y += speed; break;
            case Engine.Direction.Up:    Y -= speed; break;
        }
    }
}
