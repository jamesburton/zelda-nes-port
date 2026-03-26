using ZeldaGame.Audio;
using ZeldaGame.Engine;

namespace ZeldaGame.Game.HUD;

/// <summary>
/// Game over screen with Continue/Save/Retry options.
/// Displayed after the death animation completes.
/// </summary>
public sealed class GameOverScreen
{
    public enum MenuOption
    {
        Continue,
        Save,
        Retry
    }

    /// <summary>Currently highlighted menu option.</summary>
    public MenuOption SelectedOption { get; private set; } = MenuOption.Continue;

    /// <summary>True when Continue has been selected and confirmed.</summary>
    public bool ContinueSelected { get; private set; }

    /// <summary>True when Save has been selected and confirmed.</summary>
    public bool SaveSelected { get; private set; }

    // NES Zelda colors
    private static readonly (byte R, byte G, byte B) TextColor = (0xFF, 0xFF, 0xFF);
    private static readonly (byte R, byte G, byte B) CursorColor = (0xD2, 0x12, 0x69);
    private static readonly (byte R, byte G, byte B) BgColor = (0x00, 0x00, 0x00);

    /// <summary>
    /// Processes input for menu navigation and selection.
    /// </summary>
    public void Update(InputState input)
    {
        // Navigate up/down
        if (input.IsButtonDown(NesButton.Down))
        {
            SelectedOption = SelectedOption switch
            {
                MenuOption.Continue => MenuOption.Save,
                MenuOption.Save => MenuOption.Retry,
                MenuOption.Retry => MenuOption.Continue,
                _ => MenuOption.Continue
            };
            AudioManager.Instance?.PlaySfx(SfxId.MenuCursor);
        }
        else if (input.IsButtonDown(NesButton.Up))
        {
            SelectedOption = SelectedOption switch
            {
                MenuOption.Continue => MenuOption.Retry,
                MenuOption.Save => MenuOption.Continue,
                MenuOption.Retry => MenuOption.Save,
                _ => MenuOption.Continue
            };
            AudioManager.Instance?.PlaySfx(SfxId.MenuCursor);
        }

        // Confirm selection
        if (input.IsButtonDown(NesButton.A))
        {
            switch (SelectedOption)
            {
                case MenuOption.Continue:
                    ContinueSelected = true;
                    break;
                case MenuOption.Save:
                    SaveSelected = true;
                    break;
                case MenuOption.Retry:
                    // Retry = same as continue for now
                    ContinueSelected = true;
                    break;
            }
        }
    }

    /// <summary>
    /// Renders the game over screen.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        // Black background
        buffer.Clear(BgColor.R, BgColor.G, BgColor.B, 0xFF);

        // "GAME OVER" text (centered, white bar placeholder)
        FillRect(buffer, 80, 60, 96, 8, TextColor.R, TextColor.G, TextColor.B);

        // Menu options
        int menuX = 88;
        int menuY = 120;
        int menuSpacing = 24;

        // CONTINUE
        RenderMenuOption(buffer, menuX, menuY, SelectedOption == MenuOption.Continue);
        // SAVE
        RenderMenuOption(buffer, menuX, menuY + menuSpacing, SelectedOption == MenuOption.Save);
        // RETRY
        RenderMenuOption(buffer, menuX, menuY + menuSpacing * 2, SelectedOption == MenuOption.Retry);
    }

    private void RenderMenuOption(PixelBuffer buffer, int x, int y, bool selected)
    {
        // Option text (placeholder bar)
        FillRect(buffer, x, y, 80, 8, TextColor.R, TextColor.G, TextColor.B);

        // Cursor indicator (heart icon placeholder)
        if (selected)
        {
            FillRect(buffer, x - 16, y, 8, 8, CursorColor.R, CursorColor.G, CursorColor.B);
        }
    }

    private static void FillRect(PixelBuffer buffer, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                buffer.SetPixel(px, py, r, g, b, 0xFF);
    }
}
