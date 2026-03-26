using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.Save;
using ZeldaGame.Game.Title;

namespace ZeldaGame.Tests.Game.Title;

public class FileSelectTests
{
    private readonly Dictionary<int, string> _storage = new();

    private SaveManager CreateManager()
    {
        return new SaveManager(
            loadFn: slot => _storage.TryGetValue(slot, out var json) ? json : null,
            saveFn: (slot, json) => _storage[slot] = json,
            deleteFn: slot => _storage.Remove(slot)
        );
    }

    private static InputState CreateEmpty()
    {
        return new InputState(new bool[8], new bool[8]);
    }

    private static InputState CreateInput(NesButton button)
    {
        var current = new bool[8];
        var previous = new bool[8];
        current[(int)button] = true;
        return new InputState(current, previous);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void CursorWraps_AtBoundaries()
    {
        var manager = CreateManager();
        var screen = new FileSelectScreen(manager);
        screen.Enter();

        // Cursor starts at 0
        screen.CursorIndex.Should().Be(0);

        // Move up from 0 -> wraps to 2
        screen.Update(CreateInput(NesButton.Up));
        screen.CursorIndex.Should().Be(2);

        // Move down from 2 -> wraps to 0
        screen.Update(CreateInput(NesButton.Down));
        screen.CursorIndex.Should().Be(0);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AButton_OnEmptySlot_ReturnsNameEntry()
    {
        var manager = CreateManager();
        var screen = new FileSelectScreen(manager);
        screen.Enter();

        var result = screen.Update(CreateInput(NesButton.A));
        result.Should().Be(GameMode.NameEntry);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AButton_OnOccupiedSlot_ReturnsPlaying()
    {
        var manager = CreateManager();
        manager.SaveSlot(1, new SaveData { PlayerName = "LINK" });

        var screen = new FileSelectScreen(manager);
        screen.Enter();

        var result = screen.Update(CreateInput(NesButton.A));
        result.Should().Be(GameMode.Playing);
        screen.SelectedSaveData.Should().NotBeNull();
        screen.SelectedSaveData!.PlayerName.Should().Be("LINK");
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Eliminate_DeletesSlot()
    {
        var manager = CreateManager();
        manager.SaveSlot(1, new SaveData { PlayerName = "LINK" });

        var screen = new FileSelectScreen(manager);
        screen.Enter();

        // Toggle to Eliminate mode
        screen.Update(CreateInput(NesButton.Select));
        screen.IsEliminateMode.Should().BeTrue();

        // Press A to eliminate slot 1
        screen.Update(CreateInput(NesButton.A));

        // Verify slot deleted
        manager.LoadSlot(1).Should().BeNull();
    }
}
