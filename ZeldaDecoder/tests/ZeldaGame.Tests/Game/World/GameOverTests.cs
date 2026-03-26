using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.HUD;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

public class GameOverTests
{
    private static InputState MakeInput(params NesButton[] pressed)
    {
        var current = new bool[8];
        var previous = new bool[8];
        foreach (var b in pressed)
            current[(int)b] = true;
        return new InputState(current, previous);
    }

    // === HP Reset Tests ===

    [Fact]
    public void Continue_ResetsHP_To6_NotMaxHP()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.MaxHP = 16; // 8 hearts worth
        gs.GameOverScreen = new GameOverScreen();

        // Select Continue (default) and press A
        gs.Update(MakeInput(NesButton.A), 16.67);

        gs.Player.HP.Should().Be(6, "Continue always resets to 3 hearts (6 half-hearts)");
        gs.Player.MaxHP.Should().Be(16, "MaxHP should be preserved");
    }

    [Fact]
    public void Continue_PreservesMaxHP()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.MaxHP = 12;
        gs.GameOverScreen = new GameOverScreen();

        gs.Update(MakeInput(NesButton.A), 16.67);

        gs.Player.MaxHP.Should().Be(12);
    }

    // === Inventory Preservation Tests ===

    [Fact]
    public void Continue_PreservesPermanentItems_ResetsConsumables()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.Inventory.HasBoomerang = true;
        gs.Player.Inventory.HasBow = true;
        gs.Player.Inventory.HasBlueCandle = true;
        gs.Player.Inventory.HasWand = true;
        gs.Player.Inventory.SwordLevel = 2;
        gs.Player.Inventory.RupeeCount = 100;
        gs.Player.Inventory.BombCount = 5;
        gs.Player.Inventory.AddKey(1);
        gs.Player.Inventory.AddKey(1);
        gs.Player.Inventory.EquippedBItem = ItemId.Boomerang;

        gs.GameOverScreen = new GameOverScreen();
        gs.Update(MakeInput(NesButton.A), 16.67);

        // Permanent items preserved
        gs.Player.Inventory.HasBoomerang.Should().BeTrue();
        gs.Player.Inventory.HasBow.Should().BeTrue();
        gs.Player.Inventory.HasBlueCandle.Should().BeTrue();
        gs.Player.Inventory.HasWand.Should().BeTrue();
        gs.Player.Inventory.SwordLevel.Should().Be(2);
        gs.Player.Inventory.EquippedBItem.Should().Be(ItemId.Boomerang);

        // Consumables reset per NES-faithful behavior
        gs.Player.Inventory.RupeeCount.Should().Be(0, "rupees reset on continue");
        gs.Player.Inventory.BombCount.Should().Be(8, "bombs reset to starting count");
        gs.Player.Inventory.GetKeyCount(1).Should().Be(0, "keys reset on continue");
    }

    // === Retry Count Tests ===

    [Fact]
    public void Continue_IncrementsRetryCount()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.RetryCount = 0;
        gs.GameOverScreen = new GameOverScreen();

        gs.Update(MakeInput(NesButton.A), 16.67);

        gs.Player.RetryCount.Should().Be(1);
    }

    [Fact]
    public void Continue_IncrementsRetryCount_Multiple()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.RetryCount = 5;
        gs.GameOverScreen = new GameOverScreen();

        gs.Update(MakeInput(NesButton.A), 16.67);

        gs.Player.RetryCount.Should().Be(6);
    }

    // === Respawn Location Tests ===

    [Fact]
    public void Continue_OverworldDeath_RespawnsAtStartScreen()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.DiedInDungeon = false;
        gs.GameOverScreen = new GameOverScreen();

        gs.Update(MakeInput(NesButton.A), 16.67);

        // Starting screen is (7,7), center position
        gs.Player.X.Should().Be(120);
        gs.Player.Y.Should().Be(136);
    }

    [Fact]
    public void Continue_DungeonDeath_SetsDungeonRespawn()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.Player.DiedInDungeon = true;
        gs.Player.CurrentDungeonNumber = 3;
        gs.SceneManager = new SceneManager();
        gs.GameOverScreen = new GameOverScreen();

        gs.Update(MakeInput(NesButton.A), 16.67);

        // SceneManager should have entered dungeon 3
        gs.SceneManager.CurrentScene.Should().Be(SceneType.Dungeon);
    }

    // === Mode Transition Tests ===

    [Fact]
    public void PlayerDeath_TransitionsToDead()
    {
        var gs = new GameState { Mode = GameMode.Playing };
        gs.Player.HP = 0;

        var noInput = MakeInput();
        gs.Update(noInput, 16.67);

        gs.Mode.Should().Be(GameMode.Dead);
    }

    [Fact]
    public void DeadMode_AfterAnimation_TransitionsToGameOver()
    {
        var gs = new GameState { Mode = GameMode.Dead };
        var noInput = MakeInput();

        // Run 60 frames of death animation
        for (int i = 0; i < 60; i++)
            gs.Update(noInput, 16.67);

        gs.Mode.Should().Be(GameMode.GameOver);
        gs.GameOverScreen.Should().NotBeNull();
    }

    [Fact]
    public void Continue_ReturnsToPlayingMode()
    {
        var gs = new GameState { Mode = GameMode.GameOver };
        gs.Player.HP = 0;
        gs.GameOverScreen = new GameOverScreen();

        gs.Update(MakeInput(NesButton.A), 16.67);

        gs.Mode.Should().Be(GameMode.Playing);
    }

    // === GameOverScreen navigation ===

    [Fact]
    public void GameOverScreen_DefaultSelection_IsContinue()
    {
        var screen = new GameOverScreen();
        screen.SelectedOption.Should().Be(GameOverScreen.MenuOption.Continue);
    }

    [Fact]
    public void GameOverScreen_NavigateDown_ToSave()
    {
        var screen = new GameOverScreen();
        screen.Update(MakeInput(NesButton.Down));
        screen.SelectedOption.Should().Be(GameOverScreen.MenuOption.Save);
    }

    [Fact]
    public void GameOverScreen_NavigateDown_Wraps()
    {
        var screen = new GameOverScreen();
        // Down 3 times: Continue -> Save -> Retry -> Continue
        screen.Update(MakeInput(NesButton.Down));
        screen.Update(MakeInput(NesButton.Down));
        screen.Update(MakeInput(NesButton.Down));
        screen.SelectedOption.Should().Be(GameOverScreen.MenuOption.Continue);
    }

    [Fact]
    public void GameOverScreen_Render_DoesNotThrow()
    {
        var screen = new GameOverScreen();
        var buffer = new PixelBuffer();
        var act = () => screen.Render(buffer);
        act.Should().NotThrow();
    }
}
