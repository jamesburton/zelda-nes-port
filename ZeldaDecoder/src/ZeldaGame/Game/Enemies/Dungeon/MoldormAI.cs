using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Moldorm AI: Similar segmented pattern to Lanmola but moves faster and more erratically.
/// 3 body segments. Changes direction more frequently. Only head takes damage.
/// </summary>
public sealed class MoldormAI : EnemyBase
{
    private const int SegmentCount = 3;
    private const int DirectionChangeInterval = 16; // Changes more often than Lanmola
    private int _directionTimer;

    /// <summary>Position history for body segment following.</summary>
    public Queue<(int X, int Y)> PositionHistory { get; } = new();

    /// <summary>Body segment positions for rendering.</summary>
    public (int X, int Y)[] SegmentPositions { get; } = new (int, int)[SegmentCount];

    /// <summary>Number of body segments.</summary>
    public int Segments => SegmentCount;

    public MoldormAI(EnemyInstance instance) : base(instance)
    {
        _directionTimer = DirectionChangeInterval;
        instance.Facing = RandomDirection();

        // Initialize position history
        for (int i = 0; i < SegmentCount * 4 + 4; i++)
        {
            PositionHistory.Enqueue((instance.X, instance.Y));
        }

        for (int i = 0; i < SegmentCount; i++)
        {
            SegmentPositions[i] = (instance.X, instance.Y);
        }
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        // More erratic direction changes
        _directionTimer--;
        if (_directionTimer <= 0)
        {
            Instance.Facing = RandomDirection();
            _directionTimer = DirectionChangeInterval + Random.Shared.Next(12);
        }

        // Move head (faster than Lanmola)
        MoveHead();

        // Record in history
        PositionHistory.Enqueue((Instance.X, Instance.Y));
        while (PositionHistory.Count > SegmentCount * 4 + 4)
        {
            PositionHistory.Dequeue();
        }

        UpdateSegments();

        // Bounce off edges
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
        int speed = Instance.Speed + 1; // Faster than normal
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
            int historyIndex = history.Length - 1 - ((i + 1) * 4);
            if (historyIndex >= 0 && historyIndex < history.Length)
            {
                SegmentPositions[i] = history[historyIndex];
            }
        }
    }
}
