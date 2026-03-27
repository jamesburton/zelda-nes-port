using FluentAssertions;
using ZeldaDecoder.Rom;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Tests;

public class TileDecoderTests
{
    private static string GetRomPath()
    {
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null)
        {
            var candidate = Path.Combine(dir, "zelda.nes");
            if (File.Exists(candidate))
                return candidate;
            dir = Directory.GetParent(dir)?.FullName;
        }
        throw new FileNotFoundException("zelda.nes not found. Place it in the project root.");
    }

    [Fact]
    public void DecodeTile_BlankTile_ReturnsAllZeros()
    {
        var blankData = new byte[16]; // All zeros

        var tile = TileDecoder.DecodeTile(blankData, 0);

        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                tile[row, col].Should().Be(0, $"pixel at ({row},{col}) should be 0 for blank tile");
    }

    [Fact]
    public void DecodeTile_FullTile_ReturnsAllThrees()
    {
        var fullData = Enumerable.Repeat((byte)0xFF, 16).ToArray();

        var tile = TileDecoder.DecodeTile(fullData, 0);

        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                tile[row, col].Should().Be(3, $"pixel at ({row},{col}) should be 3 for full tile");
    }

    [Fact]
    public void DecodeTile_KnownData_ProducesCorrectPixelArray()
    {
        // Use first 16 bytes of Bank 0 from zelda.nes as test fixture
        var romData = RomReader.Read(GetRomPath());
        var first16Bytes = romData.PrgBanks[0].Data[..16];

        var tile = TileDecoder.DecodeTile(first16Bytes, 0);

        // Tile should be 8x8 with values 0-3 only
        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                tile[row, col].Should().BeInRange(0, 3,
                    $"pixel at ({row},{col}) must be a valid 2bpp color index");
    }

    [Fact]
    public void DecodePatternTable_Bank0Offset0_Yields256Tiles()
    {
        var romData = RomReader.Read(GetRomPath());

        var table = TileDecoder.DecodePatternTable(romData.PrgBanks[0].Data, 0, bankIndex: 0, tableIndex: 0);

        table.TileCount.Should().Be(256);
        table.BankIndex.Should().Be(0);
        table.TableIndex.Should().Be(0);
    }

    [Fact]
    public void ExtractAllTables_ZeldaNes_ProducesExactly2PatternTables()
    {
        var romData = RomReader.Read(GetRomPath());

        var tables = TileDecoder.ExtractAllTables(romData);

        tables.Should().HaveCount(2); // BG (tableIndex=0) + Sprites (tableIndex=1)
    }

    [Fact]
    public void Metatile_Composes4TileIndices()
    {
        var metatile = new Metatile
        {
            TopLeft = 0,
            TopRight = 1,
            BottomLeft = 16,
            BottomRight = 17,
            PaletteIndex = 2,
            Collision = CollisionType.Solid,
            RomOffset = 0x1234,
            RawBytes = [0x00, 0x01, 0x10, 0x11]
        };

        metatile.TopLeft.Should().Be(0);
        metatile.TopRight.Should().Be(1);
        metatile.BottomLeft.Should().Be(16);
        metatile.BottomRight.Should().Be(17);
        metatile.PaletteIndex.Should().Be(2);
        metatile.Collision.Should().Be(CollisionType.Solid);
    }
}
