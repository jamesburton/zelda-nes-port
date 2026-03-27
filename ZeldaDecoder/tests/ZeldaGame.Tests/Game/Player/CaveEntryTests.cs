using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Player;

public class CaveEntryTests
{
    /// <summary>
    /// Test that LookupCaveForScreen returns the correct dungeon entrance for a mapped screen.
    /// </summary>
    [Fact]
    public void LookupCaveForScreen_DungeonEntrance_ReturnsCorrectEntry()
    {
        var gameState = CreateGameStateWithCaveData();

        // Screen 119 (row 7, col 7) should map to dungeon entrance with caveId=10
        var entry = gameState.LookupCaveForScreen(119);

        entry.Should().NotBeNull();
        entry!.CaveType.Should().Be("DungeonEntrance");
        entry.CaveId.Should().Be(10);
    }

    /// <summary>
    /// Test that LookupCaveForScreen returns the correct shop/cave for a mapped screen.
    /// </summary>
    [Fact]
    public void LookupCaveForScreen_ShopCave_ReturnsCorrectEntry()
    {
        var gameState = CreateGameStateWithCaveData();

        // Screen 7 (row 0, col 7) should map to shop cave with caveId=3
        var entry = gameState.LookupCaveForScreen(7);

        entry.Should().NotBeNull();
        entry!.CaveType.Should().Be("ItemShop");
        entry.CaveId.Should().Be(3);
    }

    /// <summary>
    /// Test that LookupCaveForScreen returns null for unmapped screens.
    /// </summary>
    [Fact]
    public void LookupCaveForScreen_NoData_ReturnsNull()
    {
        var gameState = CreateGameStateWithCaveData();

        // Screen 99 has no cave data
        var entry = gameState.LookupCaveForScreen(99);

        entry.Should().BeNull();
    }

    /// <summary>
    /// Test that DetectCaveEntry triggers CascadeWipe when player is on cave tile facing Up.
    /// </summary>
    [Fact]
    public void DetectCaveEntry_FacingUp_OnCaveTile_TriggersCascadeWipe()
    {
        var gameState = CreateGameStateWithCaveData();
        gameState.Mode = GameMode.Playing;

        // Set up SceneManager with overworld at screen 119 (row 7, col 7)
        var sceneManager = new SceneManager();
        var overworld = new OverworldMap();
        overworld.MoveToScreen(7, 7);
        sceneManager.Overworld = overworld;
        gameState.SceneManager = sceneManager;

        // Place cave tile and position player on it
        gameState.CollisionMap = new CollisionMap();
        gameState.CollisionMap.Fill(CollisionType.Walkable);
        gameState.CollisionMap[4, 4] = CollisionType.Stairs;
        gameState.Player.X = 56;
        gameState.Player.Y = 56;
        gameState.Player.Facing = Direction.Up;

        gameState.InvokeDetectCaveEntry();

        gameState.Mode.Should().Be(GameMode.CascadeWipe);
        gameState.ActiveCascadeWipe.Should().NotBeNull();
    }

    /// <summary>
    /// Test that DetectCaveEntry does NOT trigger when player is not facing Up.
    /// </summary>
    [Fact]
    public void DetectCaveEntry_NotFacingUp_DoesNotTrigger()
    {
        var gameState = CreateGameStateWithCaveData();
        gameState.Mode = GameMode.Playing;

        var sceneManager = new SceneManager();
        var overworld = new OverworldMap();
        overworld.MoveToScreen(7, 7);
        sceneManager.Overworld = overworld;
        gameState.SceneManager = sceneManager;

        gameState.CollisionMap = new CollisionMap();
        gameState.CollisionMap.Fill(CollisionType.Walkable);
        gameState.CollisionMap[4, 4] = CollisionType.Cave;
        gameState.Player.X = 56;
        gameState.Player.Y = 56;
        gameState.Player.Facing = Direction.Down;

        gameState.InvokeDetectCaveEntry();

        gameState.Mode.Should().Be(GameMode.Playing);
        gameState.ActiveCascadeWipe.Should().BeNull();
    }

    /// <summary>
    /// Test that DetectCaveEntry skips when no cave data for current screen.
    /// </summary>
    [Fact]
    public void DetectCaveEntry_NoCaveDataForScreen_SkipsEntry()
    {
        var gameState = CreateGameStateWithCaveData();
        gameState.Mode = GameMode.Playing;

        // Screen 99 (row 6, col 3) has no cave data
        var sceneManager = new SceneManager();
        var overworld = new OverworldMap();
        overworld.MoveToScreen(6, 3);
        sceneManager.Overworld = overworld;
        gameState.SceneManager = sceneManager;

        gameState.CollisionMap = new CollisionMap();
        gameState.CollisionMap.Fill(CollisionType.Walkable);
        gameState.CollisionMap[4, 4] = CollisionType.Cave;
        gameState.Player.X = 56;
        gameState.Player.Y = 56;
        gameState.Player.Facing = Direction.Up;

        gameState.InvokeDetectCaveEntry();

        // Should not start wipe when no cave data exists
        gameState.Mode.Should().Be(GameMode.Playing);
        gameState.ActiveCascadeWipe.Should().BeNull();
    }

    // --- Helper ---

    private static GameState CreateGameStateWithCaveData()
    {
        var gameState = new GameState();

        // Set up test cave data
        var caves = new CaveFileEntry[]
        {
            new CaveFileEntry { CaveId = 3, CaveType = "ItemShop", ScreenId = 7 },
            new CaveFileEntry { CaveId = 10, CaveType = "DungeonEntrance", ScreenId = 119 },
        };
        gameState.SetCaveData(caves);

        return gameState;
    }
}
