using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.HUD;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Tests.Game.HUD;

public class InventoryScreenTests
{
    // --- Helper to create InputState ---
    private static InputState MakeInput(params NesButton[] pressed)
    {
        var current = new bool[8];
        var previous = new bool[8];
        foreach (var b in pressed)
            current[(int)b] = true;
        return new InputState(current, previous);
    }

    private static InputState MakeInputWithPrevious(NesButton[] current, NesButton[] previous)
    {
        var cur = new bool[8];
        var prev = new bool[8];
        foreach (var b in current) cur[(int)b] = true;
        foreach (var b in previous) prev[(int)b] = true;
        return new InputState(cur, prev);
    }

    // === InventoryTransition tests ===

    [Fact]
    public void Transition_Opening_CompleteAfter16Frames()
    {
        var transition = new InventoryTransition(InventoryTransitionDirection.Opening);

        for (int i = 0; i < 15; i++)
        {
            transition.IsComplete.Should().BeFalse($"frame {i} should not be complete");
            transition.Update();
        }

        transition.Update(); // frame 16
        transition.IsComplete.Should().BeTrue();
    }

    [Fact]
    public void Transition_Closing_CompleteAfter16Frames()
    {
        var transition = new InventoryTransition(InventoryTransitionDirection.Closing);

        for (int i = 0; i < 16; i++)
            transition.Update();

        transition.IsComplete.Should().BeTrue();
    }

    [Fact]
    public void Transition_Opening_ScrollOffsetProgresses()
    {
        var transition = new InventoryTransition(InventoryTransitionDirection.Opening);

        transition.ScrollOffset.Should().Be(0);

        transition.Update(); // frame 1
        transition.ScrollOffset.Should().BeGreaterThan(0);

        // After 16 frames, should reach target (176 pixels)
        for (int i = 1; i < 16; i++)
            transition.Update();

        transition.ScrollOffset.Should().Be(176);
    }

    [Fact]
    public void Transition_Closing_ScrollOffsetReturnsToZero()
    {
        var transition = new InventoryTransition(InventoryTransitionDirection.Closing);

        transition.ScrollOffset.Should().Be(176);

        for (int i = 0; i < 16; i++)
            transition.Update();

        transition.ScrollOffset.Should().Be(0);
    }

    // === InventoryScreen tests ===

    [Fact]
    public void Cursor_InitialPosition_TopLeftSlot()
    {
        var screen = new InventoryScreen();
        screen.CursorRow.Should().Be(0);
        screen.CursorCol.Should().Be(0);
    }

    [Fact]
    public void Cursor_MoveRight_WrapsAround()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();

        // Move right 4 times (4 columns, should wrap)
        for (int i = 0; i < 4; i++)
            screen.Update(MakeInput(NesButton.Right), player);

        screen.CursorCol.Should().Be(0, "should wrap around after 4 columns");
    }

    [Fact]
    public void Cursor_MoveDown_WrapsAround()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();

        // Move down 2 times (2 rows, should wrap)
        for (int i = 0; i < 2; i++)
            screen.Update(MakeInput(NesButton.Down), player);

        screen.CursorRow.Should().Be(0, "should wrap around after 2 rows");
    }

    [Fact]
    public void Cursor_MoveLeft_WrapsToEnd()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();

        screen.Update(MakeInput(NesButton.Left), player);
        screen.CursorCol.Should().Be(3, "should wrap to rightmost column");
    }

    [Fact]
    public void Cursor_MoveUp_WrapsToBottom()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();

        screen.Update(MakeInput(NesButton.Up), player);
        screen.CursorRow.Should().Be(1, "should wrap to bottom row");
    }

    [Fact]
    public void SelectItem_WithA_EquipsCollectedItem()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();
        player.Inventory.HasBoomerang = true;

        // Cursor at (0,0) = Boomerang slot
        screen.Update(MakeInput(NesButton.A), player);

        player.Inventory.EquippedBItem.Should().Be(ItemId.Boomerang);
    }

    [Fact]
    public void SelectItem_WithB_EquipsCollectedItem()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();
        player.Inventory.HasBoomerang = true;

        screen.Update(MakeInput(NesButton.B), player);

        player.Inventory.EquippedBItem.Should().Be(ItemId.Boomerang);
    }

    [Fact]
    public void SelectItem_UncollectedItem_DoesNotEquip()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();
        // Boomerang NOT collected

        screen.Update(MakeInput(NesButton.A), player);

        player.Inventory.EquippedBItem.Should().Be(ItemId.None);
    }

    [Fact]
    public void SelectItem_Bomb_EquipsWhenCollected()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();
        player.Inventory.BombCount = 4;

        // Move cursor to Bomb slot (row 0, col 1)
        screen.Update(MakeInput(NesButton.Right), player);
        screen.Update(MakeInput(NesButton.A), player);

        player.Inventory.EquippedBItem.Should().Be(ItemId.Bomb);
    }

    [Fact]
    public void Render_DoesNotThrow()
    {
        var screen = new InventoryScreen();
        var player = new PlayerState();
        var buffer = new PixelBuffer();

        var act = () => screen.Render(buffer, player);
        act.Should().NotThrow();
    }

    // === GameState inventory integration tests ===

    [Fact]
    public void GameState_StartButton_InPlaying_BeginsInventoryTransition()
    {
        var gs = new GameState { Mode = GameMode.Playing };
        var input = MakeInput(NesButton.Start);

        gs.Update(input, 16.67);

        gs.Mode.Should().Be(GameMode.InventoryTransition);
    }

    [Fact]
    public void GameState_InventoryTransition_CompletesToInventory()
    {
        var gs = new GameState { Mode = GameMode.InventoryTransition };
        gs.ActiveInventoryTransition = new InventoryTransition(InventoryTransitionDirection.Opening);

        var noInput = MakeInput();
        // Run 16 frames to complete transition
        for (int i = 0; i < 16; i++)
            gs.Update(noInput, 16.67);

        gs.Mode.Should().Be(GameMode.Inventory);
    }

    [Fact]
    public void GameState_StartButton_InInventory_BeginsClosingTransition()
    {
        var gs = new GameState { Mode = GameMode.Inventory };
        var input = MakeInput(NesButton.Start);

        gs.Update(input, 16.67);

        gs.Mode.Should().Be(GameMode.InventoryTransition);
    }

    [Fact]
    public void GameState_ClosingTransition_ReturnsToPlaying()
    {
        var gs = new GameState { Mode = GameMode.InventoryTransition };
        gs.ActiveInventoryTransition = new InventoryTransition(InventoryTransitionDirection.Closing);

        var noInput = MakeInput();
        for (int i = 0; i < 16; i++)
            gs.Update(noInput, 16.67);

        gs.Mode.Should().Be(GameMode.Playing);
    }
}
