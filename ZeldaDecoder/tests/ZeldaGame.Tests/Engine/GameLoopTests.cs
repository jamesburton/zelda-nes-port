using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;

namespace ZeldaGame.Tests.Engine;

public class GameLoopTests
{
    [Fact]
    public void TargetFrameTime_Is16Point67ms()
    {
        GameLoop.TargetFrameTime.Should().BeApproximately(1000.0 / 60.0, 0.01);
    }

    [Fact]
    public void Tick_WithOneFrameDelta_RunsOneUpdate()
    {
        var gameState = new GameState();
        var loop = new GameLoop(gameState);

        // First tick at 0ms to initialize
        loop.Tick(0);
        // Second tick at ~16.67ms
        loop.Tick(16.67);

        loop.UpdateCount.Should().Be(1);
    }

    [Fact]
    public void Tick_WithTwoFramesDelta_RunsTwoUpdates()
    {
        var gameState = new GameState();
        var loop = new GameLoop(gameState);

        loop.Tick(0);
        loop.Tick(33.34); // ~2 frames

        loop.UpdateCount.Should().Be(2);
    }

    [Fact]
    public void Tick_ClampsDeltaTo100ms()
    {
        var gameState = new GameState();
        var loop = new GameLoop(gameState);

        loop.Tick(0);
        loop.Tick(500); // 500ms delta should be clamped to 100ms

        // 100ms / 16.67ms = ~5.99 => 5 updates (accumulator pattern)
        loop.UpdateCount.Should().BeLessOrEqualTo(6);
        loop.UpdateCount.Should().BeGreaterOrEqualTo(5);
    }

    [Fact]
    public void Tick_RendersOncePerFrame()
    {
        var gameState = new GameState();
        var loop = new GameLoop(gameState);

        loop.Tick(0);
        loop.Tick(16.67);
        loop.Tick(33.34);

        loop.RenderCount.Should().Be(2); // Two ticks after init = two renders
    }
}
