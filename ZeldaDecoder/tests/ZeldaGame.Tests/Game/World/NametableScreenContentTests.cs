// ZeldaDecoder/tests/ZeldaGame.Tests/Game/World/NametableScreenContentTests.cs
using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Transitions;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

/// <summary>
/// Tests covering:
/// 1. NametableScreen data model (GetTileId / GetPaletteIndex helpers).
/// 2. Overworld screen transition triggering: player at edge → ScrollTransition begins.
/// 3. ScrollTransition completion: game state updates to new screen / falls back gracefully.
/// 4. NametableScreens lookup: transitions use nametable data when available, fall back when absent.
/// 5. Player movement reaches screen edge in a finite number of frames (open-map).
/// </summary>
public class NametableScreenContentTests
{
    // ─────────────────────────────────────────────────────────────────────────
    // 1. NametableScreen data model
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void NametableScreen_GetTileId_RowMajorIndexing()
    {
        var screen = new NametableScreen
        {
            TileIds = Enumerable.Range(0, 960).ToArray()
        };

        // Index = row * 32 + col
        screen.GetTileId(0, 0).Should().Be(0);
        screen.GetTileId(1, 0).Should().Be(1);
        screen.GetTileId(0, 1).Should().Be(32);
        screen.GetTileId(31, 29).Should().Be(959);
    }

    [Fact]
    public void NametableScreen_GetTileId_OutOfRange_ReturnsZero()
    {
        var screen = new NametableScreen
        {
            TileIds = new int[960]
        };

        screen.GetTileId(-1, 0).Should().Be(0);
        screen.GetTileId(32, 0).Should().Be(0);
        screen.GetTileId(0, 30).Should().Be(0);
    }

    [Fact]
    public void NametableScreen_GetPaletteIndex_DecodesAttributeTable()
    {
        // Build an attribute table where byte[0] = 0b11100100 = 0xE4
        // Covers tiles (col 0-3, row 0-3), divided into four 2x2 quadrants:
        //   bits 1:0 = top-left  quadrant (col 0-1, row 0-1) → palette 0
        //   bits 3:2 = top-right quadrant (col 2-3, row 0-1) → palette 1
        //   bits 5:4 = bot-left  quadrant (col 0-1, row 2-3) → palette 2
        //   bits 7:6 = bot-right quadrant (col 2-3, row 2-3) → palette 3
        var attrs = new int[64];
        attrs[0] = 0b11_10_01_00; // 0xE4

        var screen = new NametableScreen
        {
            TileIds = new int[960],
            Attributes = attrs
        };

        screen.GetPaletteIndex(0, 0).Should().Be(0, "top-left quadrant of attr[0] is bits 1:0");
        screen.GetPaletteIndex(2, 0).Should().Be(1, "top-right quadrant of attr[0] is bits 3:2");
        screen.GetPaletteIndex(0, 2).Should().Be(2, "bot-left quadrant of attr[0] is bits 5:4");
        screen.GetPaletteIndex(2, 2).Should().Be(3, "bot-right quadrant of attr[0] is bits 7:6");
    }

    [Fact]
    public void NametableScreen_GetPaletteIndex_EmptyAttributes_ReturnsZero()
    {
        var screen = new NametableScreen
        {
            TileIds = new int[960],
            Attributes = Array.Empty<int>()
        };

        screen.GetPaletteIndex(0, 0).Should().Be(0, "no attribute data → palette 0");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. Screen edge detection → scroll transition triggers
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void DetectScreenEdge_PlayerAtLeftEdge_FacingLeft_StartsScrollTransition()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);
        gameState.Player.X = 0;
        gameState.Player.Y = 80;
        gameState.Player.Facing = Direction.Left;

        // Provide adjacent screen so the transition is valid
        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7), // current
            MakeScreen(7, 6), // left neighbor (col-1)
        });

        var input = CreateNoInput();
        gameState.Update(input, 16.0);

        gameState.Mode.Should().Be(GameMode.ScrollTransition,
            "walking into the left edge should trigger a scroll transition");
        gameState.ActiveScrollTransition.Should().NotBeNull();
        gameState.ActiveScrollTransition!.Direction.Should().Be(TransitionDirection.Left);
    }

    [Fact]
    public void DetectScreenEdge_PlayerAtRightEdge_FacingRight_StartsScrollTransition()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);
        gameState.Player.X = 256 - 16; // right edge: GameAreaWidth - 16
        gameState.Player.Y = 80;
        gameState.Player.Facing = Direction.Right;

        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(7, 8), // right neighbor
        });

        var input = CreateNoInput();
        gameState.Update(input, 16.0);

        gameState.Mode.Should().Be(GameMode.ScrollTransition);
        gameState.ActiveScrollTransition!.Direction.Should().Be(TransitionDirection.Right);
    }

    [Fact]
    public void DetectScreenEdge_PlayerAtTopEdge_FacingUp_StartsScrollTransition()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);
        gameState.Player.X = 120;
        gameState.Player.Y = 0; // top edge
        gameState.Player.Facing = Direction.Up;

        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(6, 7), // above (row-1)
        });

        var input = CreateNoInput();
        gameState.Update(input, 16.0);

        gameState.Mode.Should().Be(GameMode.ScrollTransition);
        gameState.ActiveScrollTransition!.Direction.Should().Be(TransitionDirection.Up);
        gameState.ActiveScrollTransition.NewRow.Should().Be(6);
        gameState.ActiveScrollTransition.NewCol.Should().Be(7);
    }

    [Fact]
    public void DetectScreenEdge_PlayerAtBottomEdge_FacingDown_StartsScrollTransition()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);
        gameState.Player.X = 120;
        gameState.Player.Y = 176 - 16; // bottom edge: GameAreaHeight - 16
        gameState.Player.Facing = Direction.Down;

        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(8, 7), // below (row+1) — but row 8 is out of bounds for 8-row grid
            // use row 6 and col 7 adjusted so it's in-bounds:
        });
        // Actually overworld is only 8 rows (0-7); row 8 is OOB.
        // Test at row 3 going down to row 4:
        gameState.OverworldMap.MoveToScreen(3, 7);
        gameState.OverworldMap.Initialize(new[]
        {
            MakeScreen(3, 7),
            MakeScreen(4, 7),
        });

        var input = CreateNoInput();
        gameState.Update(input, 16.0);

        gameState.Mode.Should().Be(GameMode.ScrollTransition);
        gameState.ActiveScrollTransition!.Direction.Should().Be(TransitionDirection.Down);
    }

    [Fact]
    public void DetectScreenEdge_NoAdjacentScreen_DoesNotTransition()
    {
        // Overworld grid edge: col 0, going left — no screen to the left.
        var gameState = CreatePlayingGameState(row: 7, col: 0);
        gameState.Player.X = 0;
        gameState.Player.Y = 80;
        gameState.Player.Facing = Direction.Left;

        // No left neighbor provided — transition should not start.
        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 0)
        });

        var input = CreateNoInput();
        gameState.Update(input, 16.0);

        // Should remain Playing when there's no adjacent screen
        gameState.Mode.Should().Be(GameMode.Playing,
            "no adjacent screen means no scroll transition should be triggered");
        gameState.ActiveScrollTransition.Should().BeNull();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. ScrollTransition completion → screen update
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ScrollTransitionComplete_MovesOverworldMapToNewScreen()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);

        // Manually start a scroll transition (as the game would)
        gameState.Mode = GameMode.ScrollTransition;
        gameState.ActiveScrollTransition = new ScrollTransition(
            TransitionDirection.Left, oldRow: 7, oldCol: 7, newRow: 7, newCol: 6);
        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(7, 6),
        });

        // Run 16 updates to complete the transition
        var noInput = CreateNoInput();
        for (int i = 0; i < 16; i++)
            gameState.Update(noInput, 16.0);

        gameState.Mode.Should().Be(GameMode.Playing,
            "scroll transition should complete after 16 frames and return to Playing");
        gameState.OverworldMap.CurrentRow.Should().Be(7,
            "row should not change for a left/right transition");
        gameState.OverworldMap.CurrentCol.Should().Be(6,
            "column should advance to 6 (the new screen)");
        gameState.ActiveScrollTransition.Should().BeNull("transition should be cleared after completion");
    }

    [Fact]
    public void ScrollTransitionComplete_UpTransition_UpdatesRow()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);

        gameState.Mode = GameMode.ScrollTransition;
        gameState.ActiveScrollTransition = new ScrollTransition(
            TransitionDirection.Up, oldRow: 7, oldCol: 7, newRow: 6, newCol: 7);
        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(6, 7),
        });

        var noInput = CreateNoInput();
        for (int i = 0; i < 16; i++)
            gameState.Update(noInput, 16.0);

        gameState.Mode.Should().Be(GameMode.Playing);
        gameState.OverworldMap.CurrentRow.Should().Be(6,
            "row should decrease by 1 after scrolling up");
        gameState.OverworldMap.CurrentCol.Should().Be(7);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. NametableScreens lookup during transitions
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ScrollTransitionComplete_NewScreenHasNametable_SetsNametableStartScreen()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);

        // Screen 118 (row 7, col 6) has nametable data
        var nametable118 = new NametableScreen
        {
            ScreenId = 118,
            TileIds = new int[960],
            Attributes = new int[64],
            Palette = new int[32],
            PatternTableIndex = 1
        };

        gameState.NametableScreens = new Dictionary<int, NametableScreen>
        {
            [118] = nametable118
        };

        gameState.Mode = GameMode.ScrollTransition;
        gameState.ActiveScrollTransition = new ScrollTransition(
            TransitionDirection.Left, oldRow: 7, oldCol: 7, newRow: 7, newCol: 6);
        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(7, 6),
        });

        var noInput = CreateNoInput();
        for (int i = 0; i < 16; i++)
            gameState.Update(noInput, 16.0);

        gameState.NametableStartScreen.Should().NotBeNull(
            "transitioning to screen 118 should load its nametable data");
        gameState.NametableStartScreen!.ScreenId.Should().Be(118);
    }

    [Fact]
    public void ScrollTransitionComplete_NewScreenLacksNametable_ClearsNametableStartScreen()
    {
        var gameState = CreatePlayingGameState(row: 7, col: 7);

        // Set the current screen to have nametable data
        gameState.NametableStartScreen = new NametableScreen { ScreenId = 119 };
        // But no nametable for the neighbor
        gameState.NametableScreens = new Dictionary<int, NametableScreen>();

        gameState.Mode = GameMode.ScrollTransition;
        gameState.ActiveScrollTransition = new ScrollTransition(
            TransitionDirection.Left, oldRow: 7, oldCol: 7, newRow: 7, newCol: 6);
        gameState.OverworldMap!.Initialize(new[]
        {
            MakeScreen(7, 7),
            MakeScreen(7, 6),
        });

        var noInput = CreateNoInput();
        for (int i = 0; i < 16; i++)
            gameState.Update(noInput, 16.0);

        gameState.NametableStartScreen.Should().BeNull(
            "transitioning to a screen without nametable data should clear NametableStartScreen, " +
            "causing the engine to fall back to metatile rendering");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. Player movement reaches screen edge in finite frames
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Player_MovingLeft_ReachesLeftEdge_Within300Frames()
    {
        var player = new PlayerState { X = 120, Y = 80, Facing = Direction.Left };
        var map = CreateOpenMap();
        var input = CreateDirectionInput(Direction.Left);

        int frames = 0;
        while (player.X > 0 && frames < 300)
        {
            PlayerController.Update(player, input, map);
            frames++;
        }

        player.X.Should().BeLessThanOrEqualTo(0,
            $"player should reach the left edge within 300 frames (took {frames} frames). " +
            "At 1.5px/frame, crossing 120px takes ~80 frames.");
        frames.Should().BeLessThan(300, "should not need the full 300-frame budget");
    }

    [Fact]
    public void Player_MovingUp_ReachesTopEdge_Within300Frames()
    {
        var player = new PlayerState { X = 120, Y = 136, Facing = Direction.Up };
        var map = CreateOpenMap();
        var input = CreateDirectionInput(Direction.Up);

        int frames = 0;
        while (player.Y > 0 && frames < 300)
        {
            PlayerController.Update(player, input, map);
            frames++;
        }

        player.Y.Should().BeLessThanOrEqualTo(0,
            $"player should reach the top edge within 300 frames. " +
            "At 1.5px/frame, crossing ~136px takes ~91 frames.");
        frames.Should().BeLessThan(300);
    }

    [Fact]
    public void Player_MovingRight_ReachesRightEdge_Within300Frames()
    {
        const int rightEdge = 256 - 16; // 240
        var player = new PlayerState { X = 120, Y = 80, Facing = Direction.Right };
        var map = CreateOpenMap();
        var input = CreateDirectionInput(Direction.Right);

        int frames = 0;
        while (player.X < rightEdge && frames < 300)
        {
            PlayerController.Update(player, input, map);
            frames++;
        }

        player.X.Should().BeGreaterThanOrEqualTo(rightEdge,
            $"player should reach the right edge within 300 frames (took {frames}).");
        frames.Should().BeLessThan(300);
    }

    [Fact]
    public void Player_MovingDown_ReachesBottomEdge_Within300Frames()
    {
        const int bottomEdge = 176 - 16; // 160
        var player = new PlayerState { X = 120, Y = 80, Facing = Direction.Down };
        var map = CreateOpenMap();
        var input = CreateDirectionInput(Direction.Down);

        int frames = 0;
        while (player.Y < bottomEdge && frames < 300)
        {
            PlayerController.Update(player, input, map);
            frames++;
        }

        player.Y.Should().BeGreaterThanOrEqualTo(bottomEdge,
            $"player should reach the bottom edge within 300 frames (took {frames}).");
        frames.Should().BeLessThan(300);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 6. OverworldMap neighbor resolution (screen 119 = row 7, col 7)
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void OverworldMap_Screen119_UpperNeighbor_IsScreen103()
    {
        // Screen IDs: row * 16 + col.
        // Screen 119 = 7*16+7. Screen above = row 6, col 7 = 6*16+7 = 103.
        var map = new OverworldMap();
        map.Initialize(new[]
        {
            MakeScreen(7, 7), // 119
            MakeScreen(6, 7), // 103
        });
        map.MoveToScreen(7, 7);

        var above = map.GetAdjacentScreen(TransitionDirection.Up);
        above.Should().NotBeNull("screen above 119 is screen 103 (row 6, col 7)");
        above!.Row.Should().Be(6);
        above.Col.Should().Be(7);

        int expectedId = 6 * 16 + 7; // 103
        expectedId.Should().Be(103);
    }

    [Fact]
    public void OverworldMap_Screen119_LeftNeighbor_IsScreen118()
    {
        // Screen 118 = row 7, col 6
        var map = new OverworldMap();
        map.Initialize(new[]
        {
            MakeScreen(7, 7), // 119
            MakeScreen(7, 6), // 118
        });
        map.MoveToScreen(7, 7);

        var left = map.GetAdjacentScreen(TransitionDirection.Left);
        left.Should().NotBeNull();
        int leftId = left!.Row * 16 + left.Col;
        leftId.Should().Be(118);
    }

    [Fact]
    public void OverworldMap_CurrentScreenId_Calculation()
    {
        // Verify row*16+col formula used throughout GameState.CalculateCurrentScreenId
        var map = new OverworldMap();
        map.Initialize(new[] { MakeScreen(7, 7) });
        map.MoveToScreen(7, 7);

        int screenId = map.CurrentRow * 16 + map.CurrentCol;
        screenId.Should().Be(119, "7*16+7 = 119");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static InputState CreateNoInput()
        => new InputState(new bool[8], new bool[8]);

    private static InputState CreateDirectionInput(Direction direction)
    {
        var current = new bool[8];
        switch (direction)
        {
            case Direction.Up: current[(int)NesButton.Up] = true; break;
            case Direction.Down: current[(int)NesButton.Down] = true; break;
            case Direction.Left: current[(int)NesButton.Left] = true; break;
            case Direction.Right: current[(int)NesButton.Right] = true; break;
        }
        return new InputState(current, new bool[8]);
    }

    private static CollisionMap CreateOpenMap()
    {
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);
        return map;
    }

    /// <summary>
    /// Creates a minimal ScreenEntry for a given (row, col) position.
    /// </summary>
    private static ScreenEntry MakeScreen(int row, int col)
    {
        int screenId = row * 16 + col;
        var metatiles = new int[16][];
        for (int c = 0; c < 16; c++)
            metatiles[c] = new int[11];

        return new ScreenEntry
        {
            ScreenId = screenId,
            Row = row,
            Col = col,
            ColumnIds = new int[16],
            Metatiles = metatiles
        };
    }

    /// <summary>
    /// Creates a GameState in Playing mode on a given (row, col) overworld screen,
    /// with an open collision map so the player can move freely.
    /// </summary>
    private static GameState CreatePlayingGameState(int row, int col)
    {
        var gameState = new GameState();
        gameState.Mode = GameMode.Playing;

        var map = new OverworldMap();
        gameState.OverworldMap = map;
        map.MoveToScreen(row, col);

        gameState.CollisionMap = CreateOpenMap();

        // Place player in the middle of the screen
        gameState.Player.X = 120;
        gameState.Player.Y = 80;
        gameState.Player.Facing = Direction.Up;

        return gameState;
    }
}
