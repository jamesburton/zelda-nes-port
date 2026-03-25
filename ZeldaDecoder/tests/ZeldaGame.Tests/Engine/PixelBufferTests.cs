using FluentAssertions;
using ZeldaGame.Engine;

namespace ZeldaGame.Tests.Engine;

public class PixelBufferTests
{
    [Fact]
    public void BufferSize_Is256x240x4()
    {
        var buffer = new PixelBuffer();
        buffer.BufferSize.Should().Be(245760);
    }

    [Fact]
    public void Width_Is256()
    {
        PixelBuffer.Width.Should().Be(256);
    }

    [Fact]
    public void Height_Is240()
    {
        PixelBuffer.Height.Should().Be(240);
    }

    [Fact]
    public void Clear_FillsEntireBufferWithColor()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xFF, 0x00, 0x80, 0xFF);

        var segment = buffer.AsSegment();
        // Check first pixel
        segment[0].Should().Be(0xFF); // R
        segment[1].Should().Be(0x00); // G
        segment[2].Should().Be(0x80); // B
        segment[3].Should().Be(0xFF); // A

        // Check last pixel
        int lastPixelOffset = (256 * 240 - 1) * 4;
        segment[lastPixelOffset].Should().Be(0xFF);
        segment[lastPixelOffset + 1].Should().Be(0x00);
        segment[lastPixelOffset + 2].Should().Be(0x80);
        segment[lastPixelOffset + 3].Should().Be(0xFF);
    }

    [Fact]
    public void SetPixel_SetsRgbaAtCorrectOffset()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0);
        buffer.SetPixel(10, 20, 0xAA, 0xBB, 0xCC, 0xDD);

        var segment = buffer.AsSegment();
        int offset = (20 * 256 + 10) * 4;
        segment[offset].Should().Be(0xAA);
        segment[offset + 1].Should().Be(0xBB);
        segment[offset + 2].Should().Be(0xCC);
        segment[offset + 3].Should().Be(0xDD);
    }

    [Fact]
    public void SetPixel_OutOfBounds_DoesNotThrow()
    {
        var buffer = new PixelBuffer();
        var act = () => buffer.SetPixel(256, 0, 0, 0, 0, 0);
        act.Should().NotThrow();

        act = () => buffer.SetPixel(0, 240, 0, 0, 0, 0);
        act.Should().NotThrow();

        act = () => buffer.SetPixel(-1, 0, 0, 0, 0, 0);
        act.Should().NotThrow();
    }

    [Fact]
    public void AsSegment_ReturnsCorrectLength()
    {
        var buffer = new PixelBuffer();
        buffer.AsSegment().Count.Should().Be(245760);
    }

    [Fact]
    public void BlitTile8x8_CopiesDataCorrectly()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        // Create a red 8x8 tile (8*8*4 = 256 bytes)
        byte[] tile = new byte[256];
        for (int i = 0; i < 256; i += 4)
        {
            tile[i] = 0xFF;     // R
            tile[i + 1] = 0x00; // G
            tile[i + 2] = 0x00; // B
            tile[i + 3] = 0xFF; // A
        }

        buffer.BlitTile8x8(tile, 0, 0);

        var segment = buffer.AsSegment();
        // First pixel of tile at (0,0)
        segment[0].Should().Be(0xFF);
        segment[1].Should().Be(0x00);
        segment[2].Should().Be(0x00);
        segment[3].Should().Be(0xFF);

        // Last row of tile (row 7, col 7)
        int offset = (7 * 256 + 7) * 4;
        segment[offset].Should().Be(0xFF);
    }

    [Fact]
    public void BlitTile8x8_ClipsAtBoundary()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        byte[] tile = new byte[256];
        for (int i = 0; i < 256; i += 4)
        {
            tile[i] = 0xFF;
            tile[i + 1] = 0x00;
            tile[i + 2] = 0x00;
            tile[i + 3] = 0xFF;
        }

        // Blit at bottom-right edge -- should not throw
        var act = () => buffer.BlitTile8x8(tile, 252, 236);
        act.Should().NotThrow();
    }
}
