using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Lanmola AI: Segmented worm enemy. Head moves in cardinal directions, changes periodically.
/// 4 body segments follow head position with 1-frame delay each (position history queue).
/// Only the head is vulnerable to damage. Body segments deal contact damage but are invulnerable.
/// </summary>
public sealed class LanmolaAI : EnemyBase
{
    private const int SegmentCount = 4;
    private const int DirectionChangeInterval = 40;
    private int _directionTimer;

    /// <summary>
    /// Position history for body segments. Each segment reads from N frames ago.
    /// Stores (X, Y) tuples -- newest at end, oldest at start.
    /// </summary>
    public Queue<(int X, int Y)> PositionHistory { get; } = new();

    /// <summary>Body segment positions (read from PositionHistory for rendering).</summary>
    public (int X, int Y)[] SegmentPositions { get; } = new (int, int)[SegmentCount];

    /// <summary>Number of body segments.</summary>
    public int Segments => SegmentCount;

    public LanmolaAI(EnemyInstance instance) : base(instance)
    {
        _directionTimer = DirectionChangeInterval;
        instance.Facing = RandomDirection();

        // Initialize position history with current position
        for (int i = 0; i < SegmentCount * 4 + 4; i++)
        {
            PositionHistory.Enqueue((instance.X, instance.Y));
        }

        // Initialize segment positions
        for (int i = 0; i < SegmentCount; i++)
        {
            SegmentPositions[i] = (instance.X, instance.Y);
        }
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        // Head direction change
        _directionTimer--;
        if (_directionTimer <= 0)
        {
            Instance.Facing = RandomDirection();
            _directionTimer = DirectionChangeInterval + Random.Shared.Next(20);
        }

        // Move head
        MoveHead();

        // Record position in history
        PositionHistory.Enqueue((Instance.X, Instance.Y));

        // Remove old positions to keep queue manageable
        while (PositionHistory.Count > SegmentCount * 4 + 4)
        {
            PositionHistory.Dequeue();
        }

        // Update segment positions from history
        UpdateSegments();

        // Bounce off room edges
        if (Instance.X < 16 || Instance.X > 224)
        {
            Instance.Facing = Instance.Facing == Direction.Left ? Direction.Right : Direction.Left;
            Instance.X = Math.Clamp(Instance.X, 16, 224);
        }
        if (Instance.Y < 16 || Instance.Y > 144)
        {
            Instance.Facing = Instance.Facing == Direction.Up ? Direction.Down : Direction.Up;
            Instance.Y = Math.Clamp(Instance.Y, 16, 144);
        }
    }

    private void MoveHead()
    {
        int speed = Instance.Speed;
        switch (Instance.Facing)
        {
            case Direction.Up:    Instance.Y -= speed; break;
            case Direction.Down:  Instance.Y += speed; break;
            case Direction.Left:  Instance.X -= speed; break;
            case Direction.Right: Instance.X += speed; break;
        }
        Instance.IsMoving = true;
    }

    private void UpdateSegments()
    {
        var history = PositionHistory.ToArray();
        for (int i = 0; i < SegmentCount; i++)
        {
            // Each segment is 4 frames behind the one ahead
            int historyIndex = history.Length - 1 - ((i + 1) * 4);
            if (historyIndex >= 0 && historyIndex < history.Length)
            {
                SegmentPositions[i] = history[historyIndex];
            }
        }
    }
}
