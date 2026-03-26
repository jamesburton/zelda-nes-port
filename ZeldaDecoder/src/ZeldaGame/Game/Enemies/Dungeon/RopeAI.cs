using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Rope AI: Walks randomly. When aligned horizontally or vertically with player
/// (within 2 tiles = 32px), charges at high speed toward player.
/// Snake-like dungeon enemy.
/// </summary>
public sealed class RopeAI : EnemyBase
{
    private const int AlignmentThreshold = 32; // 2 tiles
    private const int ChargeSpeed = 3;

    /// <summary>True when the Rope is charging toward the player.</summary>
    public bool IsCharging { get; private set; }

    private Direction _chargeDirection;

    public RopeAI(EnemyInstance instance) : base(instance)
    {
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsCharging)
        {
            UpdateCharge(collision);
            return;
        }

        // Check alignment with player
        int dx = player.X - Instance.X;
        int dy = player.Y - Instance.Y;

        if (Math.Abs(dy) <= AlignmentThreshold / 2 && Math.Abs(dx) > 8)
        {
            // Horizontally aligned -- charge left/right
            IsCharging = true;
            _chargeDirection = dx > 0 ? Direction.Right : Direction.Left;
            Instance.Facing = _chargeDirection;
            return;
        }

        if (Math.Abs(dx) <= AlignmentThreshold / 2 && Math.Abs(dy) > 8)
        {
            // Vertically aligned -- charge up/down
            IsCharging = true;
            _chargeDirection = dy > 0 ? Direction.Down : Direction.Up;
            Instance.Facing = _chargeDirection;
            return;
        }

        // Not aligned -- wander normally
        Wander(collision);
    }

    private void UpdateCharge(CollisionMap collision)
    {
        int prevX = Instance.X;
        int prevY = Instance.Y;

        // Override speed for charging
        int savedSpeed = Instance.Speed;
        Instance.Speed = ChargeSpeed;
        MoveInFacing(collision);
        Instance.Speed = savedSpeed;

        // Stop charging if hit a wall
        if (Instance.X == prevX && Instance.Y == prevY)
        {
            IsCharging = false;
        }

        // Stop charging if off-screen
        if (Instance.X < 8 || Instance.X > 232 || Instance.Y < 8 || Instance.Y > 152)
        {
            IsCharging = false;
        }
    }
}
