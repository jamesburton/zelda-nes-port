using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.Title;

namespace ZeldaGame.Tests.Game.Title;

public class NameEntryTests
{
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
    public void LetterAppends_OnAPress()
    {
        var screen = new NameEntryScreen(1);

        // Press A to select letter at cursor position (0,0 = 'A')
        screen.Update(CreateInput(NesButton.A));
        screen.CurrentName.Should().Be("A");
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void BButton_DeletesLastChar()
    {
        var screen = new NameEntryScreen(1);

        screen.Update(CreateInput(NesButton.A)); // 'A'
        screen.CurrentName.Should().Be("A");

        screen.Update(CreateInput(NesButton.B));
        screen.CurrentName.Should().Be("");
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Max8Chars_Enforced()
    {
        var screen = new NameEntryScreen(1);

        // Type 9 letters by pressing A 9 times (all 'A' since cursor stays at 0,0)
        for (int i = 0; i < 9; i++)
            screen.Update(CreateInput(NesButton.A));

        screen.CurrentName.Length.Should().Be(8);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void End_Finalizes_Name()
    {
        var screen = new NameEntryScreen(1);

        // Navigate to END position (row 3, col 8 in the grid)
        // Move cursor to END: Down 3 times, Right 8 times
        for (int i = 0; i < 3; i++) screen.Update(CreateInput(NesButton.Down));
        for (int i = 0; i < 8; i++) screen.Update(CreateInput(NesButton.Right));

        // Press A to finalize
        var result = screen.Update(CreateInput(NesButton.A));
        result.Should().Be(GameMode.Playing);
        screen.IsFinalized.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void ZELDA_Name_TriggersSecondQuest()
    {
        var screen = new NameEntryScreen(1);

        // We need to type "ZELDA" via the letter grid
        // Grid layout: A-J on row 0, K-T on row 1, U-Z on row 2, special on row 3
        // Z = row 2, col 5
        // E = row 0, col 4
        // L = row 1, col 1
        // D = row 0, col 3
        // A = row 0, col 0

        // Use the TypeLetter helper to navigate and select each letter
        screen.TypeLetter('Z'); // nav to Z and press A
        screen.TypeLetter('E'); // nav to E and press A
        screen.TypeLetter('L'); // nav to L and press A
        screen.TypeLetter('D'); // nav to D and press A
        screen.TypeLetter('A'); // nav to A and press A

        screen.CurrentName.Should().Be("ZELDA");
        screen.IsSecondQuestTriggered.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void SelectedSaveSlot_PreservedFromConstruction()
    {
        var screen = new NameEntryScreen(2);
        screen.SelectedSaveSlot.Should().Be(2);
    }
}
