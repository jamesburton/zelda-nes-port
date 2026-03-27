using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Transitions;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

/// <summary>
/// Integration tests verifying that enemy spawning is wired into the game loop.
/// Covers: LoadForScreen called on transitions, UpdateAll/CleanupDead in UpdatePlaying,
/// and screen ID calculation for overworld and dungeon scenes.
/// </summary>
public class EnemySpawnIntegrationTests
{
    /// <summary>
    /// Creates a no-op InputState with valid backing arrays.
    /// </summary>
    private static InputState EmptyInput()
    {
        var buttons = new bool[8];
        return new InputState(buttons, buttons);
    }

    /// <summary>
    /// Helper: creates a GameState with minimal setup for testing.
    /// </summary>
    private static GameState CreateTestGameState()
    {
        var state = new GameState
        {
            Mode = GameMode.Playing,
            Player = new PlayerState { X = 120, Y = 80, HP = 6, MaxHP = 6 },
            EnemyManager = new EnemyManager()
        };
        return state;
    }

    [Fact]
    public void UpdatePlaying_CallsEnemyManagerUpdateAll()
    {
        // Arrange: Add a test enemy with known position
        var state = CreateTestGameState();
        state.EnemyManager.AddEnemy(100, 100, 2, 1);
        var enemy = state.EnemyManager.Enemies[0];
        enemy.StunTimer = 5; // Set stun timer so we can detect UpdateAll was called (it decrements stun)

        // Act: call Update in Playing mode
        state.Update(EmptyInput(), 16.67);

        // Assert: StunTimer should have been decremented by UpdateAll
        enemy.StunTimer.Should().Be(4, "UpdateAll should decrement stun timer each frame");
    }

    [Fact]
    public void UpdatePlaying_CallsCleanupDead()
    {
        // Arrange: Add a dead enemy
        var state = CreateTestGameState();
        state.EnemyManager.AddEnemy(100, 100, 0, 1);
        state.EnemyManager.Enemies[0].IsAlive = false;
        state.EnemyManager.Enemies.Count.Should().Be(1);

        // Act
        state.Update(EmptyInput(), 16.67);

        // Assert: dead enemy should have been cleaned up
        state.EnemyManager.Enemies.Count.Should().Be(0, "CleanupDead should remove dead enemies");
    }

    [Fact]
    public void CalculateCurrentScreenId_Overworld_ReturnsRowTimes16PlusCol()
    {
        // Arrange
        var state = CreateTestGameState();
        var map = new OverworldMap();
        state.OverworldMap = map;
        // Default position is row=7, col=7

        // Act
        var screenId = state.CalculateCurrentScreenId();

        // Assert: 7*16+7 = 119
        screenId.Should().Be(119, "row=7, col=7 -> 7*16+7 = 119");
    }

    [Fact]
    public void CalculateCurrentScreenId_WithSceneManagerOverworld_ReturnsRowTimes16PlusCol()
    {
        // Arrange
        var state = CreateTestGameState();
        var map = new OverworldMap();
        var sm = new SceneManager { Overworld = map };
        state.SceneManager = sm;

        // Act
        var screenId = state.CalculateCurrentScreenId();

        // Assert: 7*16+7 = 119
        screenId.Should().Be(119);
    }

    [Fact]
    public void ScrollTransitionComplete_CallsLoadForScreen()
    {
        // Arrange: set up a scroll transition that's about to complete
        var state = CreateTestGameState();
        var map = new OverworldMap();
        state.OverworldMap = map;

        // Add an enemy before transition to verify it gets cleared
        state.EnemyManager.AddEnemy(50, 50, 2, 1);
        state.EnemyManager.Enemies.Count.Should().Be(1);

        // Create a scroll transition and immediately complete it
        state.Mode = GameMode.ScrollTransition;
        var transition = new ScrollTransition(
            TransitionDirection.Right, 0, 0, 0, 1);
        // Fast-forward to completion
        for (int i = 0; i < 100; i++) transition.Update();
        state.ActiveScrollTransition = transition;

        // Act: UpdateScrollTransition should call LoadForScreen on completion
        state.Update(EmptyInput(), 16.67);

        // Assert: The previous enemies should be cleared (LoadForScreen clears and reloads)
        // Since there's no EnemyData, LoadForScreen will result in 0 enemies
        state.EnemyManager.Enemies.Count.Should().Be(0,
            "LoadForScreen should be called on scroll transition completion, clearing old enemies");
    }

    [Fact]
    public void CascadeWipeComplete_CallsLoadForScreen()
    {
        // Arrange
        var state = CreateTestGameState();
        var map = new OverworldMap();
        state.OverworldMap = map;

        // Add an enemy before wipe
        state.EnemyManager.AddEnemy(50, 50, 2, 1);

        // Create a cascade wipe and fast-forward to completion
        state.Mode = GameMode.CascadeWipe;
        var wipe = new CascadeWipe();
        for (int i = 0; i < 200; i++) wipe.Update();
        state.ActiveCascadeWipe = wipe;

        // Act
        state.Update(EmptyInput(), 16.67);

        // Assert: LoadForScreen called, clearing old enemies
        state.EnemyManager.Enemies.Count.Should().Be(0,
            "LoadForScreen should be called after cascade wipe completes");
    }
}
