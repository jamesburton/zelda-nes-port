using ZeldaGame.Engine;

namespace ZeldaGame.Game.Title;

/// <summary>
/// Name entry screen with 4x10 letter grid. Entering "ZELDA" starts Second Quest.
/// Player navigates grid with D-pad, A selects letter, B deletes, END finalizes.
/// </summary>
public sealed class NameEntryScreen
{
    // Letter grid layout: 4 rows x 10 cols
    // Row 0: A B C D E F G H I J
    // Row 1: K L M N O P Q R S T
    // Row 2: U V W X Y Z . , - '
    // Row 3: (space x8) END END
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

    /// <summary>The save slot this name entry is for (1-3).</summary>
    public int SelectedSaveSlot { get; }

    /// <summary>The current name being typed.</summary>
    public string CurrentName => _name;

    /// <summary>True when the name has been finalized (END selected).</summary>
    public bool IsFinalized { get; private set; }

    /// <summary>True if the entered name is "ZELDA" (triggers Second Quest).</summary>
    public bool IsSecondQuestTriggered => string.Equals(_name, "ZELDA", StringComparison.OrdinalIgnoreCase);

    // NES colors
    private static readonly (byte R, byte G, byte B) TextColor = (0xFF, 0xFF, 0xFF);
    private static readonly (byte R, byte G, byte B) HighlightColor = (0xD2, 0x12, 0x69);
    private static readonly (byte R, byte G, byte B) BgColor = (0x00, 0x00, 0x00);
    private static readonly (byte R, byte G, byte B) NameColor = (0xDA, 0xA5, 0x20);

    public NameEntryScreen(int saveSlot)
    {
        SelectedSaveSlot = saveSlot;
    }

    /// <summary>
    /// Navigate to a letter position and select it (helper for tests).
    /// </summary>
    public void TypeLetter(char letter)
    {
        for (int row = 0; row < LetterGrid.Length; row++)
        {
            for (int col = 0; col < LetterGrid[row].Length; col++)
            {
                if (LetterGrid[row][col] == letter)
                {
                    _cursorRow = row;
                    _cursorCol = col;
                    if (_name.Length < 8)
                        _name += letter;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Updates name entry input. Returns GameMode.Playing when finalized,
    /// otherwise returns GameMode.NameEntry.
    /// </summary>
    public GameMode Update(InputState input)
    {
        if (input.IsButtonDown(NesButton.Up))
        {
            _cursorRow = (_cursorRow - 1 + LetterGrid.Length) % LetterGrid.Length;
            return GameMode.NameEntry;
        }

        if (input.IsButtonDown(NesButton.Down))
        {
            _cursorRow = (_cursorRow + 1) % LetterGrid.Length;
            return GameMode.NameEntry;
        }

        if (input.IsButtonDown(NesButton.Left))
        {
            _cursorCol = (_cursorCol - 1 + LetterGrid[_cursorRow].Length) % LetterGrid[_cursorRow].Length;
            return GameMode.NameEntry;
        }

        if (input.IsButtonDown(NesButton.Right))
        {
            _cursorCol = (_cursorCol + 1) % LetterGrid[_cursorRow].Length;
            return GameMode.NameEntry;
        }

        if (input.IsButtonDown(NesButton.B))
        {
            // Delete last character
            if (_name.Length > 0)
                _name = _name[..^1];
            return GameMode.NameEntry;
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
            return GameMode.NameEntry;
        }

        return GameMode.NameEntry;
    }

    /// <summary>
    /// Renders the name entry screen with letter grid.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        buffer.Clear(BgColor.R, BgColor.G, BgColor.B, 0xFF);

        // "YOUR NAME:" prompt
        DrawString(buffer, 72, 24, "YOUR NAME:", TextColor.R, TextColor.G, TextColor.B);

        // Current name with cursor
        int nameX = 80;
        int nameY = 48;
        for (int i = 0; i < 8; i++)
        {
            if (i < _name.Length)
            {
                DrawChar(buffer, nameX + i * 12, nameY, _name[i], NameColor.R, NameColor.G, NameColor.B);
            }
            else
            {
                // Underscore for empty positions
                FillRect(buffer, nameX + i * 12, nameY + 8, 8, 1, TextColor.R, TextColor.G, TextColor.B);
            }
        }

        // Letter grid
        int gridX = 48;
        int gridY = 80;
        int cellW = 16;
        int cellH = 20;

        for (int row = 0; row < LetterGrid.Length; row++)
        {
            for (int col = 0; col < LetterGrid[row].Length; col++)
            {
                int cx = gridX + col * cellW;
                int cy = gridY + row * cellH;

                char c = LetterGrid[row][col];

                // Highlight current cursor position
                if (row == _cursorRow && col == _cursorCol)
                {
                    FillRect(buffer, cx - 1, cy - 1, 10, 10,
                             HighlightColor.R, HighlightColor.G, HighlightColor.B);
                }

                if (c == '\0')
                {
                    // Draw "END" text
                    if (col == 8) // Only draw END once at first \0 position
                    {
                        DrawString(buffer, cx, cy, "END", TextColor.R, TextColor.G, TextColor.B);
                    }
                }
                else if (c != ' ' || row < 3)
                {
                    DrawChar(buffer, cx, cy, c, TextColor.R, TextColor.G, TextColor.B);
                }
            }
        }
    }

    // --- Drawing helpers (reuse TitleScreen glyph data) ---

    private static void DrawString(PixelBuffer buffer, int x, int y, string text, byte r, byte g, byte b)
    {
        for (int i = 0; i < text.Length; i++)
        {
            DrawChar(buffer, x + i * 8, y, text[i], r, g, b);
        }
    }

    private static void DrawChar(PixelBuffer buffer, int x, int y, char c, byte r, byte g, byte b)
    {
        var glyph = TitleScreen.GetGlyph(c);
        if (glyph == null) return;

        for (int row = 0; row < 7; row++)
        {
            for (int col = 0; col < 5; col++)
            {
                if (((glyph[row] >> (4 - col)) & 1) == 1)
                {
                    buffer.SetPixel(x + col, y + row, r, g, b, 0xFF);
                }
            }
        }
    }

    private static void FillRect(PixelBuffer buffer, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                buffer.SetPixel(px, py, r, g, b, 0xFF);
    }
}
