using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Player;

public class CollisionTests
{
    private static InputState CreateInput(Direction direction)
    {
        var current = new bool[8];
        var previous = new bool[8];

        switch (direction)
        {
            case Direction.Up: current[(int)NesButton.Up] = true; break;
            case Direction.Down: current[(int)NesButton.Down] = true; break;
            case Direction.Left: current[(int)NesButton.Left] = true; break;
            case Direction.Right: current[(int)NesButton.Right] = true; break;
        }

        return new InputState(current, previous);
    }

    private static CollisionMap CreateOpenMap()
    {
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);
        return map;
    }

    [Fact]
    public void MovingIntoSolidMetatile_StopsAtBoundary()
    {
        var map = CreateOpenMap();
        // Place a solid wall at metatile grid (5, 4) = pixel (80, 64)
        map[5, 4] = CollisionType.Solid;

        // Player at X=63 (just left of the solid metatile at X=80), moving right
        // With 16x16 hitbox, right edge at 63+15=78, next to solid at 80
        var player = new PlayerState { X = 63, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);

        // Move several frames to try to enter the solid tile
        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // Player's right edge (X + 15) should not reach into the solid metatile (X=80)
        (player.X + 15).Should().BeLessThan(80);
    }

    [Fact]
    public void MovingThroughWalkableMetatiles_MovesFreely()
    {
        var map = CreateOpenMap();
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);

        int startX = player.X;
        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        player.X.Should().BeGreaterThan(startX);
    }

    [Fact]
    public void MovingIntoWaterMetatile_StopsLikeSolid()
    {
        var map = CreateOpenMap();
        // Water at metatile grid (5, 4) = pixel (80, 64)
        map[5, 4] = CollisionType.Water;

        var player = new PlayerState { X = 63, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);

        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // Same as solid -- player cannot enter water
        (player.X + 15).Should().BeLessThan(80);
    }

    [Fact]
    public void AllFourCornersChecked_CannotClipThroughDiagonalWall()
    {
        var map = CreateOpenMap();
        // Create a diagonal wall scenario: solid at (3, 3) = pixel (48, 48)
        map[3, 3] = CollisionType.Solid;

        // Player moving down with right edge near the solid tile
        // Player at X=33, Y=31 (bottom edge at Y+15=46, just above solid at Y=48)
        // Right edge at 33+15=48 which is the start of metatile 3
        var player = new PlayerState { X = 33, Y = 31, Facing = Direction.Down };
        var input = CreateInput(Direction.Down);

        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // Bottom-right corner should not clip into the solid metatile
        (player.Y + 15).Should().BeLessThan(48);
    }

    [Fact]
    public void Knockback_StopsAtWall()
    {
        var map = CreateOpenMap();
        // Solid wall at metatile (2, 4) = pixel (32, 64)
        map[2, 4] = CollisionType.Solid;

        // Player at X=48, Y=64 being knocked back left toward wall at X=32
        var player = new PlayerState
        {
            X = 48, Y = 64,
            KnockbackTimer = 4,
            KnockbackDirection = Direction.Left,
            Facing = Direction.Right
        };

        var noInput = new InputState(new bool[8], new bool[8]);

        for (int i = 0; i < 4; i++)
            PlayerController.Update(player, noInput, map);

        // Player should not have been knocked into the solid tile
        player.X.Should().BeGreaterThanOrEqualTo(48); // Actually should stay >= solid boundary
        // The player's left edge (X) should not overlap the solid metatile
        // Solid metatile occupies pixels 32-47. Player should stop so X >= 48.
        player.X.Should().BeGreaterThanOrEqualTo(48);
    }

    [Fact]
    public void CollisionMap_OutOfBounds_ReturnsSolid()
    {
        var map = CreateOpenMap();

        map.IsSolid(-1, 0).Should().BeTrue();
        map.IsSolid(0, -1).Should().BeTrue();
        map.IsSolid(256, 0).Should().BeTrue();
        map.IsSolid(0, 176).Should().BeTrue();
    }

    [Fact]
    public void CollisionMap_IsBlocked_ChecksAllCorners()
    {
        var map = CreateOpenMap();
        // Place solid at (5, 0) = pixel (80, 0)
        map[5, 0] = CollisionType.Solid;

        // Hitbox overlapping only at top-right corner
        // X=65, width=16 -> right edge at 80 which is metatile 5
        // Y=0, height=16 -> top edge at 0 which is metatile 0
        map.IsBlocked(65, 0, 16, 16).Should().BeTrue();

        // Hitbox not overlapping
        map.IsBlocked(48, 16, 16, 16).Should().BeFalse();
    }
}
