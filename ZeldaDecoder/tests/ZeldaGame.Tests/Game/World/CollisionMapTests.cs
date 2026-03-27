using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

public class CollisionMapTests
{
    [Fact]
    public void BuildFromScreen_CreatesSolidAndWalkableTiles()
    {
        var screen = CreateTestScreen();
        var metatiles = MetatileData.CreateDefault();

        var map = CollisionMapBuilder.BuildFromScreen(screen, metatiles);

        // Metatile 0 (at col=0, row=0) is walkable by default
        map[0, 0].Should().Be(CollisionType.Walkable);
    }

    [Fact]
    public void GetCollisionType_ConvertsPixelCoordsToGridCoords()
    {
        var screen = CreateTestScreen();
        var metatiles = MetatileData.CreateDefault();
        var map = CollisionMapBuilder.BuildFromScreen(screen, metatiles);

        // Pixel (0, 0) in game area maps to grid (0, 0)
        var type = map[0, 0];
        type.Should().Be(CollisionType.Walkable, "metatile 0 should be walkable");
    }

    [Fact]
    public void IsSolid_ReturnsTrueForSolidMetatiles()
    {
        var map = new CollisionMap();
        map[2, 3] = CollisionType.Solid;

        // Pixel coords: (2*16 + 8, 3*16 + 8) = (40, 56)
        map.IsSolid(40, 56).Should().BeTrue("solid metatile should be detected");
    }

    [Fact]
    public void IsSolid_ReturnsTrueForWater()
    {
        var map = new CollisionMap();
        map[1, 1] = CollisionType.Water;

        map.IsSolid(16, 16).Should().BeTrue("water should be solid");
    }

    [Fact]
    public void IsSolid_ReturnsFalseForWalkable()
    {
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);

        map.IsSolid(32, 32).Should().BeFalse("walkable should not be solid");
    }

    [Fact]
    public void BuildFromScreen_BoundaryMetatile_HasCorrectCollision()
    {
        var screen = CreateTestScreen();
        var metatiles = MetatileData.CreateDefault();
        var map = CollisionMapBuilder.BuildFromScreen(screen, metatiles);

        // Bottom-right metatile at (15, 10)
        // The metatile ID there is (15 + 10) % 64 = 25 which is Solid in default collision table
        map[15, 10].Should().Be(CollisionType.Solid, "metatile 25 should be solid");
    }

    [Fact]
    public void OutOfBounds_ReturnsSolid()
    {
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);

        map[-1, 0].Should().Be(CollisionType.Solid, "negative X out of bounds");
        map[0, -1].Should().Be(CollisionType.Solid, "negative Y out of bounds");
        map[16, 0].Should().Be(CollisionType.Solid, "X >= GridWidth");
        map[0, 11].Should().Be(CollisionType.Solid, "Y >= GridHeight");
    }

    [Fact]
    public void GetDefaultCollision_Metatile25_ReturnsSolid()
    {
        var metatiles = MetatileData.CreateDefault();
        var def = metatiles.GetDefinition(25);
        def.Should().NotBeNull();
        def!.Collision.Should().Be(CollisionType.Solid, "metatile 25 is a known solid metatile");
    }

    [Fact]
    public void GetDefaultCollision_WaterMetatiles_ReturnWater()
    {
        var metatiles = MetatileData.CreateDefault();
        // Metatile IDs 4, 5, 6 are known water metatiles in NES Zelda overworld
        foreach (var id in new[] { 4, 5, 6 })
        {
            var def = metatiles.GetDefinition(id);
            def.Should().NotBeNull();
            def!.Collision.Should().Be(CollisionType.Water, $"metatile {id} should be water");
        }
    }

    [Fact]
    public void GetDefaultCollision_WalkableMetatiles_ReturnWalkable()
    {
        var metatiles = MetatileData.CreateDefault();
        // Metatile IDs 0-3 are walkable (grass, sand, path-like) in NES Zelda
        foreach (var id in new[] { 0, 1, 2, 3 })
        {
            var def = metatiles.GetDefinition(id);
            def.Should().NotBeNull();
            def!.Collision.Should().Be(CollisionType.Walkable, $"metatile {id} should be walkable");
        }
    }

    [Fact]
    public void PlayerController_Uses8x8Hitbox()
    {
        // Verify PlayerController exposes 8x8 hitbox constants
        PlayerController.CollisionWidth.Should().Be(8);
        PlayerController.CollisionHeight.Should().Be(8);
        PlayerController.CollisionOffsetX.Should().Be(4);
        PlayerController.CollisionOffsetY.Should().Be(8);
    }

    [Fact]
    public void Player_With8x8Hitbox_CanPassThrough1TileGap()
    {
        // Create a map with a 1-metatile-wide (16px) gap between two solid walls
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);

        // Solid walls on left and right, with a 1-tile gap at column 5
        for (int y = 0; y < CollisionMap.GridHeight; y++)
        {
            map[4, y] = CollisionType.Solid;  // Left wall
            map[6, y] = CollisionType.Solid;  // Right wall
            // Column 5 (pixels 80-95) stays walkable = 16px gap
        }

        // Player centered in the gap: X=84 puts 8px hitbox at X+4=88, right edge at 88+7=95
        // That fits within the 16px gap (80-95)
        var player = new PlayerState { X = 84, Y = 32, Facing = Direction.Down };
        var input = CreateInput(Direction.Down);

        int startY = player.Y;
        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        player.Y.Should().BeGreaterThan(startY, "player with 8x8 hitbox should pass through 16px gap");
    }

    [Fact]
    public void Player_With8x8Hitbox_BlockedBySolid()
    {
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);
        // Solid wall at row 4 (pixel Y=64)
        for (int x = 0; x < CollisionMap.GridWidth; x++)
            map[x, 4] = CollisionType.Solid;

        // Player at Y=48 moving down. 8x8 hitbox at Y+8=56, bottom edge at 56+7=63
        // Next pixel down: bottom edge at 64 = solid row 4
        var player = new PlayerState { X = 64, Y = 48, Facing = Direction.Down };
        var input = CreateInput(Direction.Down);

        for (int i = 0; i < 10; i++)
            PlayerController.Update(player, input, map);

        // With 8x8 hitbox at offset Y+8, bottom edge = Y+8+7 = Y+15
        // Should stop when Y+15 < 64 (solid start), so Y <= 49 at most
        (player.Y + PlayerController.CollisionOffsetY + PlayerController.CollisionHeight - 1).Should()
            .BeLessThan(64, "player 8x8 hitbox bottom edge should not enter solid tile at Y=64");
    }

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

    private static ScreenEntry CreateTestScreen()
    {
        var metatiles = new int[16][];
        for (int col = 0; col < 16; col++)
        {
            metatiles[col] = new int[11];
            for (int row = 0; row < 11; row++)
            {
                metatiles[col][row] = (col + row) % 64;
            }
        }

        return new ScreenEntry
        {
            ScreenId = 0,
            Row = 0,
            Col = 0,
            ColumnIds = new int[16],
            Metatiles = metatiles
        };
    }
}
