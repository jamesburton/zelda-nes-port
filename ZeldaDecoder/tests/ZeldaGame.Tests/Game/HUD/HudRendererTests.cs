using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.HUD;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Tests.Game.HUD;

public class HudRendererTests
{
    [Fact]
    public void Render_OnlyWritesInTop56Pixels()
    {
        var buffer = new PixelBuffer();
        // Fill entire buffer with a known color
        buffer.Clear(0xAA, 0xBB, 0xCC, 0xFF);

        var player = new PlayerState();
        var renderer = new HudRenderer();

        renderer.Render(buffer, player, 7, 7, 0);

        // Below HUD (Y >= 56) should still be original color
        var raw = buffer.RawBuffer;
        int offset = (56 * PixelBuffer.Width + 128) * 4; // (128, 56) = first game area pixel
        raw[offset].Should().Be(0xAA, "game area should be untouched by HUD renderer");
        raw[offset + 1].Should().Be(0xBB);
    }

    [Fact]
    public void Render_WritesInHudArea()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xFF, 0xFF, 0xFF, 0xFF);

        var player = new PlayerState();
        var renderer = new HudRenderer();

        renderer.Render(buffer, player, 7, 7, 0);

        // HUD area should have been modified (not all white anymore)
        var raw = buffer.RawBuffer;
        // Check a pixel in the HUD area (Y=4, X=128) - center of HUD
        int offset = (4 * PixelBuffer.Width + 128) * 4;
        bool modified = raw[offset] != 0xFF || raw[offset + 1] != 0xFF || raw[offset + 2] != 0xFF;
        modified.Should().BeTrue("HUD should render something in the top 56 pixels");
    }

    [Fact]
    public void Render_HeartPositions_AreInTopRight()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        var player = new PlayerState { HP = 6, MaxHP = 6 }; // 3 full hearts
        var renderer = new HudRenderer();

        renderer.Render(buffer, player, 7, 7, 0);

        // Hearts should appear in the right portion of HUD (X > 176)
        // Check a pixel inside the heart shape (col=1, row=0 of heart glyph)
        var raw = buffer.RawBuffer;
        int heartY = HudRenderer.HeartsRow * 8;
        int heartX = HudRenderer.HeartsStartX + 1; // col 1 of heart glyph is filled
        int offset = (heartY * PixelBuffer.Width + heartX) * 4;
        bool hasRender = raw[offset] != 0 || raw[offset + 1] != 0 || raw[offset + 2] != 0;
        hasRender.Should().BeTrue("hearts should render in the expected area");
    }

    [Fact]
    public void Render_HalfHearts_RenderedCorrectly()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        var player = new PlayerState { HP = 5, MaxHP = 6 }; // 2.5 hearts
        var renderer = new HudRenderer();

        renderer.Render(buffer, player, 7, 7, 0);

        // Should not crash, should render something in HUD area
        // Check inside heart glyph (col=1 of first heart)
        var raw = buffer.RawBuffer;
        int heartY = HudRenderer.HeartsRow * 8;
        int heartX = HudRenderer.HeartsStartX + 1; // col 1 of heart glyph
        int offset = (heartY * PixelBuffer.Width + heartX) * 4;
        bool hasRender = raw[offset] != 0 || raw[offset + 1] != 0 || raw[offset + 2] != 0;
        hasRender.Should().BeTrue("heart display should render");
    }

    [Fact]
    public void Render_MinimapArea_IsInTopLeft()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 0xFF);

        var player = new PlayerState();
        var renderer = new HudRenderer();

        renderer.Render(buffer, player, 7, 7, 0);

        // Minimap area should be in top-left (X < 64, Y < 32)
        var raw = buffer.RawBuffer;
        int offset = (16 * PixelBuffer.Width + 16) * 4;
        bool hasRender = raw[offset] != 0 || raw[offset + 1] != 0 || raw[offset + 2] != 0;
        hasRender.Should().BeTrue("minimap area should have some rendering");
    }
}
