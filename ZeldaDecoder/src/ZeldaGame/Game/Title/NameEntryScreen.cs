using ZeldaGame.Engine;

namespace ZeldaGame.Game.Title;

/// <summary>
/// Name entry screen with letter grid. Entering "ZELDA" starts Second Quest.
/// Stub implementation for compilation; full implementation in Plan 03.
/// </summary>
public class NameEntryScreen
{
    // Letter grid layout: 4 rows
    // Row 0: A B C D E F G H I J
    // Row 1: K L M N O P Q R S T
    // Row 2: U V W X Y Z . , - '
    // Row 3: (space) (space) ... END
    private static readonly char[][] LetterGrid = new[]
    {
        new[] { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J' },
        new[] { 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T' },
        new[] { 'U', 'V', 'W', 'X', 'Y', 'Z', '.', ',', '-', '\'' },
        new[] { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', '\0', '\0' } // \0 = END position
    };

    private int _cursorRow;
    private int _cursorCol;
    private string _name = "";

    public int SelectedSaveSlot { get; }
    public string CurrentName => _name;
    public bool IsFinalized { get; private set; }
    public bool IsSecondQuestTriggered => _name == "ZELDA";

    public NameEntryScreen(int saveSlot)
    {
        SelectedSaveSlot = saveSlot;
    }

    /// <summary>
    /// Navigate to a letter position and select it (helper for tests).
    /// </summary>
    public void TypeLetter(char letter)
    {
        // Find letter position in grid
        for (int row = 0; row < LetterGrid.Length; row++)
        {
            for (int col = 0; col < LetterGrid[row].Length; col++)
            {
                if (LetterGrid[row][col] == letter)
                {
                    _cursorRow = row;
                    _cursorCol = col;
                    // Simulate A press
                    if (_name.Length < 8)
                        _name += letter;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Update name entry screen. Returns GameMode.Playing when finalized.
    /// </summary>
    public GameMode? Update(InputState input)
    {
        if (input.IsButtonDown(NesButton.Up))
        {
            _cursorRow = (_cursorRow - 1 + LetterGrid.Length) % LetterGrid.Length;
            return null;
        }

        if (input.IsButtonDown(NesButton.Down))
        {
            _cursorRow = (_cursorRow + 1) % LetterGrid.Length;
            return null;
        }

        if (input.IsButtonDown(NesButton.Left))
        {
            _cursorCol = (_cursorCol - 1 + LetterGrid[_cursorRow].Length) % LetterGrid[_cursorRow].Length;
            return null;
        }

        if (input.IsButtonDown(NesButton.Right))
        {
            _cursorCol = (_cursorCol + 1) % LetterGrid[_cursorRow].Length;
            return null;
        }

        if (input.IsButtonDown(NesButton.B))
        {
            // Delete last character
            if (_name.Length > 0)
                _name = _name[..^1];
            return null;
        }

        if (input.IsButtonDown(NesButton.A))
        {
            char selected = LetterGrid[_cursorRow][_cursorCol];

            if (selected == '\0')
            {
                // END selected
                IsFinalized = true;
                return GameMode.Playing;
            }

            if (_name.Length < 8)
                _name += selected;
            return null;
        }

        return null;
    }

    /// <summary>
    /// Render the name entry screen.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        // Stub: full rendering in Plan 03
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);
    }
}
