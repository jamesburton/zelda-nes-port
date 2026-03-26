using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Aquamentus - Boss of Dungeon 1 (and D7 in Quest 2).
/// Moves back and forth on the right side of the room.
/// Fires 3 fireballs in a spread pattern (up-diagonal, straight, down-diagonal).
/// Vulnerable to sword, bombs, arrows, wand. Boomerang stuns only.
/// HP = 6 wooden sword hits.
/// </summary>
public sealed class AquamentusAI : BossBase
{
    private int _fireTimer;
    private const int FireInterval = 120;
    private const int MoveRangeLeft = 160;
    private const int MoveRangeRight = 224;
    private bool _movingLeft = true;

    public AquamentusAI(EnemyInstance instance, int dungeonNumber) : base(instance, dungeonNumber)
    {
        _fireTimer = FireInterval;
        Instance.Facing = Direction.Left;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;
        if (Instance.StunTimer > 0) { Instance.StunTimer--; return; }

        // Horizontal ping-pong movement on right third of room
        if (_movingLeft)
        {
            Instance.X -= 1;
            if (Instance.X <= MoveRangeLeft)
                _movingLeft = false;
        }
        else
        {
            Instance.X += 1;
            if (Instance.X >= MoveRangeRight)
                _movingLeft = true;
        }

        // Fire timer
        _fireTimer--;
        if (_fireTimer <= 0)
        {
            Fire3Spread();
            _fireTimer = FireInterval;
        }
    }

    /// <summary>
    /// Fires 3 fireballs in a spread: up-diagonal, straight left, down-diagonal.
    /// </summary>
    private void Fire3Spread()
    {
        int startX = Instance.X;
        int startY = Instance.Y + 8; // Center of sprite

        // Straight left
        PendingProjectiles.Add(new EnemyProjectile
        {
            X = startX,
            Y = startY,
            Direction = Direction.Left,
            Speed = 2,
            Damage = 1,
            ProjectileType = "fireball",
            IsActive = true
        });

        // Up-diagonal (using target-based homing for diagonal movement)
        PendingProjectiles.Add(new EnemyProjectile
        {
            X = startX,
            Y = startY,
            Direction = Direction.Left,
            Speed = 2,
            Damage = 1,
            ProjectileType = "fireball",
            IsActive = true,
            TargetX = startX - 200,
            TargetY = startY - 100
        });

        // Down-diagonal
        PendingProjectiles.Add(new EnemyProjectile
        {
            X = startX,
            Y = startY,
            Direction = Direction.Left,
            Speed = 2,
            Damage = 1,
            ProjectileType = "fireball",
            IsActive = true,
            TargetX = startX - 200,
            TargetY = startY + 100
        });
    }

    public override bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;

        // Boomerang stuns only, no damage
        if (weaponType == "Boomerang")
        {
            Instance.StunTimer = 60;
            return false;
        }

        return base.TakeDamage(damage, weaponType);
    }
}
