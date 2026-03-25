using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Tests.Game.Player;

public class PlayerRendererTests
{
    private const int HudHeight = 56;

    /// <summary>
    /// Creates a solid-colored 8x8 tile (256 bytes RGBA) for testing.
    /// </summary>
    private static byte[] CreateTestTile(byte r, byte g, byte b, byte a = 255)
    {
        var tile = new byte[256];
        for (int i = 0; i < 256; i += 4)
        {
            tile[i] = r;
            tile[i + 1] = g;
            tile[i + 2] = b;
            tile[i + 3] = a;
        }
        return tile;
    }

    [Fact]
    public void Render_PlacesPlayerAtCorrectScreenPosition_WithHudOffset()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 255);

        var player = new PlayerState { X = 32, Y = 16 };
        var renderer = new PlayerRenderer();

        // Create test tile data: green tiles for Link
        var greenTile = CreateTestTile(0, 255, 0);
        renderer.SetTestTiles(greenTile); // Helper for testing

        renderer.Render(buffer, player);

        // Player should render at screen Y = player.Y + HudHeight = 16 + 56 = 72
        // Check that pixel at (32, 72) is green (rendered)
        int idx = (72 * PixelBuffer.Width + 32) * 4;
        buffer.RawBuffer[idx + 1].Should().Be(255, "Green channel should be 255 at player position with HUD offset");
    }

    [Fact]
    public void Render_DuringInvincibility_SkipsOnOddFrames()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0, 0, 0, 255);

        var player = new PlayerState { X = 32, Y = 16, InvincibilityTimer = 10 };
        var renderer = new PlayerRenderer();
        var greenTile = CreateTestTile(0, 255, 0);
        renderer.SetTestTiles(greenTile);

        // Odd timer value = skip rendering (flash)
        // InvincibilityTimer=10 is even -> render
        renderer.Render(buffer, player);
        int idx = (72 * PixelBuffer.Width + 32) * 4;
        buffer.RawBuffer[idx + 1].Should().Be(255, "Even invincibility frame should render");

        // Now test odd frame
        buffer.Clear(0, 0, 0, 255);
        player.InvincibilityTimer = 9; // Odd -> skip
        renderer.Render(buffer, player);
        buffer.RawBuffer[idx + 1].Should().Be(0, "Odd invincibility frame should NOT render (blink)");
    }

    [Fact]
    public void Render_SelectsCorrectSpriteForEachDirection()
    {
        var renderer = new PlayerRenderer();

        // Test that sprite frame index changes with direction
        var frameDown = renderer.GetSpriteFrameIndex(Direction.Down, 0, false);
        var frameUp = renderer.GetSpriteFrameIndex(Direction.Up, 0, false);
        var frameLeft = renderer.GetSpriteFrameIndex(Direction.Left, 0, false);
        var frameRight = renderer.GetSpriteFrameIndex(Direction.Right, 0, false);

        // All four directions should produce different sprite frames
        var frames = new[] { frameDown, frameUp, frameLeft, frameRight };
        frames.Should().OnlyHaveUniqueItems("Each direction should have a unique sprite frame");
    }

    [Fact]
    public void Render_WalkingAnimation_SelectsDifferentFrames()
    {
        var renderer = new PlayerRenderer();

        var idle = renderer.GetSpriteFrameIndex(Direction.Down, 0, false);
        var walk0 = renderer.GetSpriteFrameIndex(Direction.Down, 0, true);
        var walk1 = renderer.GetSpriteFrameIndex(Direction.Down, 1, true);

        // Walking frame 0 and frame 1 should differ
        walk0.Should().NotBe(walk1, "Walking frames 0 and 1 should be different");
    }

    [Fact]
    public void Render_DuringSwordAttack_UsesSwordSprite()
    {
        var renderer = new PlayerRenderer();

        var normalFrame = renderer.GetSpriteFrameIndex(Direction.Down, 0, false);
        var attackFrame = renderer.GetSpriteFrameIndex(Direction.Down, 0, false, isAttacking: true);

        // Attack frame should differ from normal idle
        attackFrame.Should().NotBe(normalFrame, "Attack sprite should differ from idle");
    }
}
