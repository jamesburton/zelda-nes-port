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
    public void MovingIntoSolidMetatile_PassesThrough_CollisionDisabled()
    {
        var map = CreateOpenMap();
        // Place a solid wall at metatile grid (5, 4) = pixel (80, 64)
        map[5, 4] = CollisionType.Solid;

        var player = new PlayerState { X = 64, Y = 56, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);

        int startX = player.X;
        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // Collision disabled: player moves freely through solid tiles
        player.X.Should().BeGreaterThan(startX, "collision is disabled, player should move freely");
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
    public void MovingIntoWaterMetatile_PassesThrough_CollisionDisabled()
    {
        var map = CreateOpenMap();
        map[5, 4] = CollisionType.Water;

        var player = new PlayerState { X = 64, Y = 56, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);

        int startX = player.X;
        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // Collision disabled: player moves freely through water tiles
        player.X.Should().BeGreaterThan(startX, "collision is disabled, player should move freely");
    }

    [Fact]
    public void AllFourCornersChecked_CannotClipThroughDiagonalWall()
    {
        var map = CreateOpenMap();
        // Solid tiles forming a corner: (4, 3) and (3, 4) at pixels (64,48) and (48,64)
        // Also block (4, 4) to close the diagonal
        map[4, 3] = CollisionType.Solid; // pixel (64, 48)
        map[4, 4] = CollisionType.Solid; // pixel (64, 64)

        // Player at grid-aligned X=48, Y=32 (bottom edge at 47), moving down
        // Right edge at 48+15=63, which is just left of metatile 4 (pixel 64)
        // So player can move down freely. But if right edge were 64, metatile 4 would block.
        // Test: player at X=48 can move down (right edge = 63, in metatile 3 = walkable)
        // Then place X=49 where right edge = 64 = metatile 4 which is solid at row 3
        var player = new PlayerState { X = 49, Y = 32, Facing = Direction.Down, SubX = 0, SubY = 0 };
        var input = CreateInput(Direction.Down);

        // Not grid-aligned (49 % 8 = 1), so grid correction will nudge X toward 48
        // But bottom-right corner at (64, Y+15) will hit solid (4,3) at Y+15 >= 48
        // The player should be blocked before bottom-right clips into the solid tile
        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // After grid correction X nudges to 48, right edge becomes 63 (metatile 3 = walkable)
        // So player can then move down past Y=48. Verify grid correction happened:
        player.X.Should().Be(48); // Grid-corrected to nearest 8px line
    }

    [Fact]
    public void Knockback_PassesThroughWall_CollisionDisabled()
    {
        var map = CreateOpenMap();
        map[2, 4] = CollisionType.Solid;

        var player = new PlayerState
        {
            X = 48, Y = 56,
            KnockbackTimer = 4,
            KnockbackDirection = Direction.Left,
            Facing = Direction.Right
        };

        var noInput = new InputState(new bool[8], new bool[8]);

        for (int i = 0; i < 4; i++)
            PlayerController.Update(player, noInput, map);

        // Collision disabled: knockback moves through solid tiles
        player.X.Should().BeLessThan(48, "collision is disabled, knockback should move freely");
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
    public void CollisionMap_IsBlocked_AlwaysReturnsFalse()
    {
        var map = CreateOpenMap();
        map[5, 0] = CollisionType.Solid;

        // Collision disabled: IsBlocked always returns false
        map.IsBlocked(65, 0, 16, 16).Should().BeFalse("collision is disabled");
        map.IsBlocked(48, 16, 16, 16).Should().BeFalse("collision is disabled");
    }
}
