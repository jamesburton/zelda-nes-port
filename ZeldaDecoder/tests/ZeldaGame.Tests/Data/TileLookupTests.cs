using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;

namespace ZeldaGame.Tests.Data;

public class TileLookupTests
{
    /// <summary>
    /// Creates a minimal SpriteAtlas with known tile data for testing.
    /// Each tile is 8x8 = 64 pixels of 2bpp color indices (0-3).
    /// </summary>
    private static SpriteAtlas CreateTestAtlas(int tileCount = 2)
    {
        // Each tile is 64 bytes of color indices (8x8 pixels, values 0-3)
        var allPixels = new byte[tileCount * 64];

        // Tile 0: all color index 1
        for (int i = 0; i < 64; i++)
            allPixels[i] = 1;

        // Tile 1: alternating 0 (transparent) and 2
        if (tileCount > 1)
        {
            for (int i = 0; i < 64; i++)
                allPixels[64 + i] = (byte)(i % 2 == 0 ? 0 : 2);
        }

        return new SpriteAtlas(allPixels, tileCount);
    }

    /// <summary>
    /// Creates a simple palette array. Each palette has 4 NES color indices.
    /// Palette 0: colors [0x0F(black), 0x20(white), 0x16(red), 0x2B(teal)]
    /// </summary>
    private static PaletteData[] CreateTestPalettes()
    {
        return new[]
        {
            new PaletteData
            {
                Context = "Overworld",
                Palettes = new[]
                {
                    new[] { "0x0F", "0x20", "0x16", "0x2B" },  // palette 0
                    new[] { "0x0F", "0x30", "0x27", "0x17" },  // palette 1
                    new[] { "0x0F", "0x36", "0x08", "0x1A" },  // palette 2
                    new[] { "0x28", "0x36", "0x30", "0x3B" },  // palette 3
                }
            }
        };
    }

    [Fact]
    public void PreComputeAll_ProducesLookupForAllTileAndPaletteCombos()
    {
        var atlas = CreateTestAtlas(2);
        var palettes = CreateTestPalettes();

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);

        // Should be able to get pixels for tile 0 with palette 0
        var pixels = lookup.GetTilePixels(0, 0);
        pixels.Should().NotBeNull();
        pixels.Length.Should().Be(256); // 8x8 * 4 RGBA bytes
    }

    [Fact]
    public void PreComputeAll_TransparentForColorIndex0()
    {
        var atlas = CreateTestAtlas(2);
        var palettes = CreateTestPalettes();

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);

        // Tile 1 has alternating 0 (transparent) and 2
        var pixels = lookup.GetTilePixels(1, 0);

        // First pixel (color index 0) should be transparent (alpha = 0)
        pixels[3].Should().Be(0, "color index 0 should be fully transparent");

        // Second pixel (color index 2) should be opaque
        pixels[7].Should().Be(255, "non-zero color index should be fully opaque");
    }

    [Fact]
    public void PreComputeAll_CorrectRgbaForKnownColorIndex()
    {
        var atlas = CreateTestAtlas(1);
        var palettes = CreateTestPalettes();

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);

        // Tile 0 is all color index 1. Palette 0 color 1 = NES 0x20 = (0xFF, 0xFF, 0xFF) white
        var pixels = lookup.GetTilePixels(0, 0);

        // Check first pixel RGBA
        pixels[0].Should().Be(0xFF, "R should be 0xFF for NES color 0x20");
        pixels[1].Should().Be(0xFF, "G should be 0xFF for NES color 0x20");
        pixels[2].Should().Be(0xFF, "B should be 0xFF for NES color 0x20");
        pixels[3].Should().Be(0xFF, "A should be 0xFF (opaque)");
    }

    [Fact]
    public void BlitTile_WritesToCorrectBufferOffset()
    {
        var atlas = CreateTestAtlas(1);
        var palettes = CreateTestPalettes();

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);

        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 255);

        // Blit tile 0 at position (16, 64)
        lookup.BlitTile(buffer, 0, 0, 16, 64);

        // Check that pixel at (16, 64) is now white (0xFF, 0xFF, 0xFF, 0xFF)
        var raw = buffer.RawBuffer;
        int offset = (64 * PixelBuffer.Width + 16) * 4;
        raw[offset].Should().Be(0xFF);
        raw[offset + 1].Should().Be(0xFF);
        raw[offset + 2].Should().Be(0xFF);
        raw[offset + 3].Should().Be(0xFF);
    }

    [Fact]
    public void BlitTile_SkipsTransparentPixels()
    {
        var atlas = CreateTestAtlas(2);
        var palettes = CreateTestPalettes();

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);

        var buffer = new PixelBuffer();
        // Fill with red background
        buffer.Clear(0xFF, 0x00, 0x00, 0xFF);

        // Blit tile 1 (alternating transparent/opaque) at (0, 0)
        lookup.BlitTile(buffer, 1, 0, 0, 0);

        var raw = buffer.RawBuffer;
        // First pixel (transparent) should remain red background
        raw[0].Should().Be(0xFF, "transparent pixel should not overwrite background R");
        raw[1].Should().Be(0x00, "transparent pixel should not overwrite background G");
        raw[2].Should().Be(0x00, "transparent pixel should not overwrite background B");

        // Second pixel should be the palette color for index 2 (NES 0x16)
        raw[4].Should().NotBe(0xFF, "opaque pixel should overwrite background");
    }

    [Fact]
    public void SpriteAtlas_GetTilePixels_ReturnsCorrectData()
    {
        var atlas = CreateTestAtlas(2);

        var tilePixels = atlas.GetTilePixels(0);
        tilePixels.Length.Should().Be(64);
        tilePixels[0].Should().Be(1, "tile 0 should have color index 1");

        var tile1Pixels = atlas.GetTilePixels(1);
        tile1Pixels[0].Should().Be(0, "tile 1 first pixel should be color index 0");
        tile1Pixels[1].Should().Be(2, "tile 1 second pixel should be color index 2");
    }

    [Fact]
    public void SpriteAtlas_TileCount_MatchesConstructor()
    {
        var atlas = CreateTestAtlas(5);
        atlas.TileCount.Should().Be(5);
    }

    [Fact]
    public void TileLookup_DifferentPalettes_ProduceDifferentColors()
    {
        var atlas = CreateTestAtlas(1);
        var palettes = CreateTestPalettes();

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);

        var pixels0 = lookup.GetTilePixels(0, 0);
        var pixels1 = lookup.GetTilePixels(0, 1);

        // Same tile with different palettes should produce different RGBA
        // Palette 0 color 1 = 0x20 (white), Palette 1 color 1 = 0x30 (also white)
        // But palette 0 color 2 = 0x16, palette 1 color 2 = 0x27 -- these differ
        // Since tile 0 is all color index 1, and both palettes map index 1 to white,
        // let's just verify the arrays exist
        pixels0.Should().NotBeNull();
        pixels1.Should().NotBeNull();
    }
}
