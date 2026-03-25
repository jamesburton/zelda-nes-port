using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

public class ScreenRendererTests
{
    private static TileLookup CreateTestTileLookup()
    {
        // Create an atlas with 256 tiles, each all color index 1
        var pixelData = new byte[256 * 64];
        for (int t = 0; t < 256; t++)
        {
            for (int p = 0; p < 64; p++)
            {
                // Different tiles get different color indices for identification
                pixelData[t * 64 + p] = (byte)(1 + (t % 3));
            }
        }

        var atlas = new SpriteAtlas(pixelData, 256);
        var palettes = new[]
        {
            new PaletteData
            {
                Context = "Overworld",
                Palettes = new[]
                {
                    new[] { "0x0F", "0x20", "0x16", "0x2B" },
                    new[] { "0x0F", "0x30", "0x27", "0x17" },
                    new[] { "0x0F", "0x36", "0x08", "0x1A" },
                    new[] { "0x28", "0x36", "0x30", "0x3B" },
                }
            }
        };

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);
        return lookup;
    }

    private static ScreenEntry CreateTestScreen()
    {
        // Create a 16x11 metatile grid (column-major)
        var metatiles = new int[16][];
        for (int col = 0; col < 16; col++)
        {
            metatiles[col] = new int[11];
            for (int row = 0; row < 11; row++)
            {
                metatiles[col][row] = (col + row) % 64; // Known metatile IDs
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

    [Fact]
    public void RenderScreen_PlacesPixelsBelowHudHeight()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        var tileLookup = CreateTestTileLookup();
        var metatiles = MetatileData.CreateDefault();
        var screen = CreateTestScreen();

        ScreenRenderer.RenderScreen(buffer, screen, metatiles, tileLookup);

        // Pixel at (0, HUD_HEIGHT) should NOT be black (should have been rendered)
        var raw = buffer.RawBuffer;
        int offset = (ScreenRenderer.HudHeight * PixelBuffer.Width + 0) * 4;
        // At least one of the RGBA channels should differ from the clear color
        bool hasRender = raw[offset] != 0 || raw[offset + 1] != 0 || raw[offset + 2] != 0;
        hasRender.Should().BeTrue("pixels should be rendered at Y = HUD_HEIGHT");
    }

    [Fact]
    public void RenderScreen_DoesNotWriteAboveHudHeight()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xAA, 0xBB, 0xCC, 0xFF);

        var tileLookup = CreateTestTileLookup();
        var metatiles = MetatileData.CreateDefault();
        var screen = CreateTestScreen();

        ScreenRenderer.RenderScreen(buffer, screen, metatiles, tileLookup);

        // Pixel at (0, 0) should still be the clear color (HUD area untouched)
        var raw = buffer.RawBuffer;
        raw[0].Should().Be(0xAA, "ScreenRenderer should not write into HUD area (Y < 56)");
        raw[1].Should().Be(0xBB);
        raw[2].Should().Be(0xCC);
    }

    [Fact]
    public void RenderScreen_CoversEntireGameArea()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        var tileLookup = CreateTestTileLookup();
        var metatiles = MetatileData.CreateDefault();
        var screen = CreateTestScreen();

        ScreenRenderer.RenderScreen(buffer, screen, metatiles, tileLookup);

        // Check last pixel of game area (255, 231) = Y = 56 + 176 - 1 = 231
        var raw = buffer.RawBuffer;
        int lastOffset = (231 * PixelBuffer.Width + 255) * 4;
        bool hasRender = raw[lastOffset] != 0 || raw[lastOffset + 1] != 0 || raw[lastOffset + 2] != 0;
        hasRender.Should().BeTrue("bottom-right of game area should be rendered");
    }

    [Fact]
    public void RenderScreen_MetatileAtKnownPosition_HasCorrectOffset()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        var tileLookup = CreateTestTileLookup();
        var metatiles = MetatileData.CreateDefault();
        var screen = CreateTestScreen();

        ScreenRenderer.RenderScreen(buffer, screen, metatiles, tileLookup);

        // Metatile at (col=1, row=0) starts at pixel (16, 56)
        // It should have non-black pixels
        var raw = buffer.RawBuffer;
        int offset = (ScreenRenderer.HudHeight * PixelBuffer.Width + 16) * 4;
        bool hasRender = raw[offset] != 0 || raw[offset + 1] != 0 || raw[offset + 2] != 0;
        hasRender.Should().BeTrue("metatile at col=1 should render at X=16");
    }
}
