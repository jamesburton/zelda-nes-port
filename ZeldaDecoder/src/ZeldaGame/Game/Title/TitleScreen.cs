using ZeldaGame.Engine;

namespace ZeldaGame.Game.Title;

/// <summary>
/// Title screen phases in sequence.
/// </summary>
public enum TitlePhase
{
    Black,
    LogoFadeIn,
    WaterfallLoop,
    StoryScroll,
    DemoMode
}

/// <summary>
/// Title screen state machine cycling through logo, waterfall, story text, and demo mode.
/// Pressing Start at any point transitions to file select.
/// </summary>
public sealed class TitleScreen
{
    // Phase durations in frames
    private const int BlackFrames = 30;
    private const int LogoFadeInFrames = 30;
    private const int WaterfallLoopFrames = 120;
    private const int StoryScrollFrames = 180;
    private const int DemoModeFrames = 300;

    public TitlePhase CurrentPhase { get; private set; } = TitlePhase.Black;
    private int _frameCount;
    private readonly DemoPlayback _demoPlayback = new();

    // NES Zelda title colors (fallback when no framebuffer)
    private static readonly (byte R, byte G, byte B) TitleGold = (0xDA, 0xA5, 0x20);
    private static readonly (byte R, byte G, byte B) WaterfallBlue = (0x38, 0x70, 0xD8);
    private static readonly (byte R, byte G, byte B) TextWhite = (0xFF, 0xFF, 0xFF);
    private static readonly (byte R, byte G, byte B) TextOrange = (0xDA, 0x70, 0x20);

    /// <summary>
    /// Pre-rendered title screen framebuffer (256*240*4 RGBA bytes) captured from the emulator.
    /// When set, Render blits this directly instead of drawing programmatic text.
    /// </summary>
    public byte[]? FrameBuffer { get; set; }

    /// <summary>
    /// Updates the title screen state. Returns GameMode.FileSelect if Start pressed,
    /// otherwise returns GameMode.TitleScreen to stay.
    /// </summary>
    public GameMode Update(InputState input)
    {
        // Start button goes to file select from any phase
        if (input.IsButtonDown(NesButton.Start))
            return GameMode.FileSelect;

        _frameCount++;

        switch (CurrentPhase)
        {
            case TitlePhase.Black:
                if (_frameCount >= BlackFrames)
                {
                    CurrentPhase = TitlePhase.LogoFadeIn;
                    _frameCount = 0;
                }
                break;

            case TitlePhase.LogoFadeIn:
                if (_frameCount >= LogoFadeInFrames)
                {
                    CurrentPhase = TitlePhase.WaterfallLoop;
                    _frameCount = 0;
                }
                break;

            case TitlePhase.WaterfallLoop:
                if (_frameCount >= WaterfallLoopFrames)
                {
                    CurrentPhase = TitlePhase.StoryScroll;
                    _frameCount = 0;
                }
                break;

            case TitlePhase.StoryScroll:
                if (_frameCount >= StoryScrollFrames)
                {
                    CurrentPhase = TitlePhase.DemoMode;
                    _frameCount = 0;
                    _demoPlayback.Reset();
                }
                break;

            case TitlePhase.DemoMode:
                _demoPlayback.Tick();
                if (_frameCount >= DemoModeFrames || _demoPlayback.IsComplete)
                {
                    CurrentPhase = TitlePhase.LogoFadeIn;
                    _frameCount = 0;
                }
                break;
        }

        return GameMode.TitleScreen;
    }

    /// <summary>
    /// Renders the title screen to the pixel buffer.
    /// When a pre-rendered FrameBuffer is available, blits it directly for NES-accurate output.
    /// Falls back to programmatic rendering otherwise.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        if (FrameBuffer != null && FrameBuffer.Length == 256 * 240 * 4)
        {
            RenderFromFrameBuffer(buffer);
            return;
        }

        switch (CurrentPhase)
        {
            case TitlePhase.Black:
                buffer.Clear(0x00, 0x00, 0x00, 0xFF);
                break;

            case TitlePhase.LogoFadeIn:
                RenderLogo(buffer);
                break;

            case TitlePhase.WaterfallLoop:
                RenderLogo(buffer);
                RenderWaterfall(buffer);
                break;

            case TitlePhase.StoryScroll:
                RenderStoryScroll(buffer);
                break;

            case TitlePhase.DemoMode:
                // During demo, game would render overworld -- placeholder: dark screen
                buffer.Clear(0x10, 0x20, 0x10, 0xFF);
                break;
        }
    }

    /// <summary>
    /// Renders the title screen from the emulator-captured framebuffer.
    /// Overlays a blinking "PRESS START BUTTON" prompt during appropriate phases.
    /// </summary>
    private void RenderFromFrameBuffer(PixelBuffer buffer)
    {
        // Blit the pre-rendered framebuffer
        for (int y = 0; y < 240; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                int offset = (y * 256 + x) * 4;
                buffer.SetPixel(x, y, FrameBuffer![offset], FrameBuffer[offset + 1],
                    FrameBuffer[offset + 2], FrameBuffer[offset + 3]);
            }
        }
    }

    private void RenderLogo(PixelBuffer buffer)
    {
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        // "THE LEGEND OF" text (centered at top)
        DrawString(buffer, 64, 40, "THE LEGEND OF", TextWhite.R, TextWhite.G, TextWhite.B);

        // "ZELDA" large text (centered, gold)
        DrawLargeString(buffer, 72, 70, "ZELDA", TitleGold.R, TitleGold.G, TitleGold.B);

        // Copyright notice
        DrawString(buffer, 56, 200, "TM AND (C) 1986 NINTENDO", TextWhite.R, TextWhite.G, TextWhite.B);

        // "PRESS START BUTTON" prompt (blinking)
        if ((_frameCount / 15) % 2 == 0)
        {
            DrawString(buffer, 56, 170, "PRESS START BUTTON", TextOrange.R, TextOrange.G, TextOrange.B);
        }
    }

    private void RenderWaterfall(PixelBuffer buffer)
    {
        // Simple waterfall animation: scrolling blue columns below the logo
        int scrollOffset = _frameCount * 2;
        for (int x = 100; x < 156; x++)
        {
            for (int y = 100; y < 150; y++)
            {
                int animY = (y + scrollOffset) % 8;
                if (animY < 4)
                {
                    buffer.SetPixel(x, y, WaterfallBlue.R, WaterfallBlue.G, WaterfallBlue.B, 0xFF);
                }
                else
                {
                    buffer.SetPixel(x, y, (byte)(WaterfallBlue.R / 2), (byte)(WaterfallBlue.G / 2), (byte)(WaterfallBlue.B / 2), 0xFF);
                }
            }
        }
    }

    private void RenderStoryScroll(PixelBuffer buffer)
    {
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        string[] storyLines = new[]
        {
            "MANY YEARS AGO PRINCE",
            "DARKNESS GANNON STOLE",
            "ONE OF THE TRIFORCE",
            "WITH POWER. PRINCESS",
            "ZELDA HAD ONE OF THE",
            "TRIFORCE WITH WISDOM.",
            "SHE DIVIDED IT INTO 8",
            "UNITS TO HIDE IT FROM",
            "GANNON BEFORE SHE WAS",
            "CAPTURED. GO FIND THE",
            "8 UNITS LINK TO SAVE",
            "HER."
        };

        int scrollY = 240 - (_frameCount * 240 / StoryScrollFrames);

        for (int i = 0; i < storyLines.Length; i++)
        {
            int lineY = scrollY + i * 16;
            if (lineY >= -8 && lineY < 240)
            {
                DrawString(buffer, 16, lineY, storyLines[i], TextOrange.R, TextOrange.G, TextOrange.B);
            }
        }
    }

    // --- Text drawing helpers (matching HudRenderer pattern) ---

    private static void DrawString(PixelBuffer buffer, int x, int y, string text, byte r, byte g, byte b)
    {
        for (int i = 0; i < text.Length; i++)
        {
            DrawChar(buffer, x + i * 8, y, text[i], r, g, b);
        }
    }

    private static void DrawLargeString(PixelBuffer buffer, int x, int y, string text, byte r, byte g, byte b)
    {
        for (int i = 0; i < text.Length; i++)
        {
            DrawLargeChar(buffer, x + i * 16, y, text[i], r, g, b);
        }
    }

    private static void DrawChar(PixelBuffer buffer, int x, int y, char c, byte r, byte g, byte b)
    {
        // Simple 5x7 pixel font for A-Z, 0-9, space, basic punctuation
        var glyph = GetGlyph(c);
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

    private static void DrawLargeChar(PixelBuffer buffer, int x, int y, char c, byte r, byte g, byte b)
    {
        // Double-size character (10x14 pixels)
        var glyph = GetGlyph(c);
        if (glyph == null) return;

        for (int row = 0; row < 7; row++)
        {
            for (int col = 0; col < 5; col++)
            {
                if (((glyph[row] >> (4 - col)) & 1) == 1)
                {
                    int px = x + col * 2;
                    int py = y + row * 2;
                    buffer.SetPixel(px, py, r, g, b, 0xFF);
                    buffer.SetPixel(px + 1, py, r, g, b, 0xFF);
                    buffer.SetPixel(px, py + 1, r, g, b, 0xFF);
                    buffer.SetPixel(px + 1, py + 1, r, g, b, 0xFF);
                }
            }
        }
    }

    /// <summary>
    /// Returns a 7-row bitmask array for the given character (5 bits wide each).
    /// </summary>
    internal static byte[]? GetGlyph(char c)
    {
        return c switch
        {
            'A' => new byte[] { 0b01110, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 },
            'B' => new byte[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10001, 0b10001, 0b11110 },
            'C' => new byte[] { 0b01110, 0b10001, 0b10000, 0b10000, 0b10000, 0b10001, 0b01110 },
            'D' => new byte[] { 0b11100, 0b10010, 0b10001, 0b10001, 0b10001, 0b10010, 0b11100 },
            'E' => new byte[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b11111 },
            'F' => new byte[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b10000 },
            'G' => new byte[] { 0b01110, 0b10001, 0b10000, 0b10111, 0b10001, 0b10001, 0b01110 },
            'H' => new byte[] { 0b10001, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 },
            'I' => new byte[] { 0b01110, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110 },
            'J' => new byte[] { 0b00111, 0b00010, 0b00010, 0b00010, 0b00010, 0b10010, 0b01100 },
            'K' => new byte[] { 0b10001, 0b10010, 0b10100, 0b11000, 0b10100, 0b10010, 0b10001 },
            'L' => new byte[] { 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b11111 },
            'M' => new byte[] { 0b10001, 0b11011, 0b10101, 0b10101, 0b10001, 0b10001, 0b10001 },
            'N' => new byte[] { 0b10001, 0b11001, 0b10101, 0b10011, 0b10001, 0b10001, 0b10001 },
            'O' => new byte[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
            'P' => new byte[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000, 0b10000 },
            'Q' => new byte[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10101, 0b10010, 0b01101 },
            'R' => new byte[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10100, 0b10010, 0b10001 },
            'S' => new byte[] { 0b01111, 0b10000, 0b10000, 0b01110, 0b00001, 0b00001, 0b11110 },
            'T' => new byte[] { 0b11111, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100 },
            'U' => new byte[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
            'V' => new byte[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01010, 0b00100 },
            'W' => new byte[] { 0b10001, 0b10001, 0b10001, 0b10101, 0b10101, 0b11011, 0b10001 },
            'X' => new byte[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b01010, 0b10001, 0b10001 },
            'Y' => new byte[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b00100, 0b00100, 0b00100 },
            'Z' => new byte[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b10000, 0b11111 },
            '0' => new byte[] { 0b01110, 0b10001, 0b10011, 0b10101, 0b11001, 0b10001, 0b01110 },
            '1' => new byte[] { 0b00100, 0b01100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110 },
            '2' => new byte[] { 0b01110, 0b10001, 0b00001, 0b00010, 0b00100, 0b01000, 0b11111 },
            '3' => new byte[] { 0b11111, 0b00010, 0b00100, 0b00010, 0b00001, 0b10001, 0b01110 },
            '4' => new byte[] { 0b00010, 0b00110, 0b01010, 0b10010, 0b11111, 0b00010, 0b00010 },
            '5' => new byte[] { 0b11111, 0b10000, 0b11110, 0b00001, 0b00001, 0b10001, 0b01110 },
            '6' => new byte[] { 0b00110, 0b01000, 0b10000, 0b11110, 0b10001, 0b10001, 0b01110 },
            '7' => new byte[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b01000, 0b01000 },
            '8' => new byte[] { 0b01110, 0b10001, 0b10001, 0b01110, 0b10001, 0b10001, 0b01110 },
            '9' => new byte[] { 0b01110, 0b10001, 0b10001, 0b01111, 0b00001, 0b00010, 0b01100 },
            ' ' => new byte[] { 0b00000, 0b00000, 0b00000, 0b00000, 0b00000, 0b00000, 0b00000 },
            '.' => new byte[] { 0b00000, 0b00000, 0b00000, 0b00000, 0b00000, 0b00000, 0b00100 },
            '-' => new byte[] { 0b00000, 0b00000, 0b00000, 0b11111, 0b00000, 0b00000, 0b00000 },
            ':' => new byte[] { 0b00000, 0b00100, 0b00000, 0b00000, 0b00000, 0b00100, 0b00000 },
            '(' => new byte[] { 0b00010, 0b00100, 0b01000, 0b01000, 0b01000, 0b00100, 0b00010 },
            ')' => new byte[] { 0b01000, 0b00100, 0b00010, 0b00010, 0b00010, 0b00100, 0b01000 },
            _ => null
        };
    }
}
