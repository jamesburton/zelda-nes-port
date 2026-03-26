using ZeldaGame.Audio;
using ZeldaGame.Engine;
using ZeldaGame.Game.Save;

namespace ZeldaGame.Game.Title;

/// <summary>
/// File select screen showing 3 save slots with name, hearts, and death count.
/// Supports select mode (load/start game) and eliminate mode (delete save).
/// </summary>
public sealed class FileSelectScreen
{
    private readonly SaveManager _saveManager;
    private SaveData?[] _slots = new SaveData?[3];

    /// <summary>Current cursor position (0-2).</summary>
    public int CursorIndex { get; private set; }

    /// <summary>True when in eliminate (delete) mode.</summary>
    public bool IsEliminateMode { get; private set; }

    /// <summary>The save data selected for starting a game (non-null after selecting an occupied slot).</summary>
    public SaveData? SelectedSaveData { get; private set; }

    /// <summary>The slot index selected for name entry (1-3).</summary>
    public int SelectedSlotForEntry { get; private set; }

    // NES Zelda file select colors
    private static readonly (byte R, byte G, byte B) TextColor = (0xFF, 0xFF, 0xFF);
    private static readonly (byte R, byte G, byte B) CursorColor = (0xD2, 0x12, 0x69);
    private static readonly (byte R, byte G, byte B) BgColor = (0x00, 0x00, 0x00);
    private static readonly (byte R, byte G, byte B) HeartColor = (0xD2, 0x12, 0x69);

    public FileSelectScreen(SaveManager saveManager)
    {
        _saveManager = saveManager;
    }

    /// <summary>
    /// Called when entering the file select screen. Loads all save slots.
    /// </summary>
    public void Enter()
    {
        _slots = _saveManager.GetAllSlots();
        CursorIndex = 0;
        IsEliminateMode = false;
        SelectedSaveData = null;
    }

    /// <summary>
    /// Updates file select input. Returns next GameMode.
    /// </summary>
    public GameMode Update(InputState input)
    {
        // Navigate cursor
        if (input.IsButtonDown(NesButton.Up))
        {
            CursorIndex = CursorIndex == 0 ? 2 : CursorIndex - 1;
            AudioManager.Instance?.PlaySfx(SfxId.MenuCursor);
        }
        else if (input.IsButtonDown(NesButton.Down))
        {
            CursorIndex = CursorIndex == 2 ? 0 : CursorIndex + 1;
            AudioManager.Instance?.PlaySfx(SfxId.MenuCursor);
        }

        // Toggle Select/Eliminate mode
        if (input.IsButtonDown(NesButton.Select))
        {
            IsEliminateMode = !IsEliminateMode;
        }

        // A button: select or eliminate
        if (input.IsButtonDown(NesButton.A))
        {
            int slotNumber = CursorIndex + 1; // Slots are 1-indexed

            if (IsEliminateMode)
            {
                // Delete the slot
                _saveManager.DeleteSlot(slotNumber);
                _slots[CursorIndex] = null;
                return GameMode.FileSelect;
            }
            else
            {
                var slotData = _slots[CursorIndex];
                if (slotData != null)
                {
                    // Start game with existing save
                    SelectedSaveData = slotData;
                    return GameMode.Playing;
                }
                else
                {
                    // Empty slot -> name entry
                    SelectedSlotForEntry = slotNumber;
                    return GameMode.NameEntry;
                }
            }
        }

        // B button: back to title
        if (input.IsButtonDown(NesButton.B))
        {
            return GameMode.TitleScreen;
        }

        return GameMode.FileSelect;
    }

    /// <summary>
    /// Renders the file select screen.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        buffer.Clear(BgColor.R, BgColor.G, BgColor.B, 0xFF);

        // Header
        string header = IsEliminateMode ? "- ELIMINATION MODE -" : "- SELECT -";
        int headerX = (256 - header.Length * 8) / 2;
        DrawString(buffer, headerX, 24, header, TextColor.R, TextColor.G, TextColor.B);

        // Render 3 slots
        for (int i = 0; i < 3; i++)
        {
            int y = 64 + i * 48;
            RenderSlot(buffer, i, y);
        }
    }

    private void RenderSlot(PixelBuffer buffer, int index, int y)
    {
        var data = _slots[index];

        // Cursor indicator
        if (index == CursorIndex)
        {
            FillRect(buffer, 16, y, 8, 8, CursorColor.R, CursorColor.G, CursorColor.B);
        }

        // Slot number
        DrawString(buffer, 32, y, $"{index + 1}.", TextColor.R, TextColor.G, TextColor.B);

        if (data != null)
        {
            // Player name
            DrawString(buffer, 56, y, data.PlayerName, TextColor.R, TextColor.G, TextColor.B);

            // Heart display
            int maxHearts = data.MaxHP / 2;
            for (int h = 0; h < maxHearts; h++)
            {
                int hx = 56 + h * 9;
                int hy = y + 12;
                FillRect(buffer, hx, hy, 7, 7, HeartColor.R, HeartColor.G, HeartColor.B);
            }

            // Death count
            DrawString(buffer, 170, y, $"{data.DeathCount}", TextColor.R, TextColor.G, TextColor.B);
        }
        else
        {
            DrawString(buffer, 56, y, "EMPTY", TextColor.R, TextColor.G, TextColor.B);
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
