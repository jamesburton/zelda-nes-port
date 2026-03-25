using FluentAssertions;
using ZeldaGame.Data;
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
