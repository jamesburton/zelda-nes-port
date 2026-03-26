using ZeldaGame.Engine;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Game.HUD;

/// <summary>
/// Renders the HUD in the top 56 pixels (7 rows of 8px tiles) of the screen.
/// Layout matches NES Zelda:
///   - Top-left: minimap area with current position marker
///   - Top-right: heart display (HP)
///   - Center: item B / item A display
///   - Below minimap: rupee, key, bomb counters
/// </summary>
public sealed class HudRenderer
{
    public const int HudHeight = 56;
    public const int TileSize = 8;

    // Layout constants
    public const int HeartsRow = 3;          // Hearts display at row 3 (Y = 24)
    public const int HeartsStartX = 176;     // Hearts start at X = 176 (right side)
    public const int MinimapStartX = 16;     // Minimap starts at X = 16
    public const int MinimapStartY = 8;      // Minimap Y = 8
    public const int MinimapWidth = 64;      // Minimap pixel width
    public const int MinimapHeight = 32;     // Minimap pixel height
    public const int CountersY = 40;         // Counter row Y = 40
    public const int ItemDisplayX = 120;     // Item display center
    public const int ItemDisplayY = 16;      // Item display Y

    // NES Zelda HUD colors
    private static readonly (byte R, byte G, byte B) HudBg = (0x00, 0x00, 0x00);       // Black
    private static readonly (byte R, byte G, byte B) HeartFull = (0xD2, 0x12, 0x69);    // Red
    private static readonly (byte R, byte G, byte B) HeartEmpty = (0x62, 0x62, 0x62);   // Gray
    private static readonly (byte R, byte G, byte B) MinimapBg = (0x00, 0x57, 0x00);    // Dark green
    private static readonly (byte R, byte G, byte B) MinimapPos = (0x43, 0xF6, 0x11);   // Bright green
    private static readonly (byte R, byte G, byte B) TextColor = (0xFF, 0xFF, 0xFF);     // White
    private static readonly (byte R, byte G, byte B) BorderColor = (0xAB, 0xAB, 0xAB);  // Gray

    /// <summary>
    /// Renders the full HUD to the pixel buffer.
    /// Only writes to Y coordinates 0 through 55 (HudHeight - 1).
    /// </summary>
    public void Render(PixelBuffer buffer, PlayerState player, int screenRow, int screenCol, int currentDungeon)
    {
        // 1. Fill HUD background (black)
        FillRect(buffer, 0, 0, PixelBuffer.Width, HudHeight, HudBg.R, HudBg.G, HudBg.B);

        // 2. Render minimap with actual screen position
        RenderMinimap(buffer, screenRow, screenCol);

        // 3. Render hearts
        RenderHearts(buffer, player.HP, player.MaxHP);

        // 4. Render item display
        RenderItemDisplay(buffer, player);

        // 5. Render counters with actual inventory data
        RenderCounters(buffer, player.Inventory.RupeeCount,
                       player.Inventory.GetKeyCount(currentDungeon),
                       player.Inventory.BombCount);

        // 6. HUD border line
        DrawHLine(buffer, 0, HudHeight - 1, PixelBuffer.Width, BorderColor.R, BorderColor.G, BorderColor.B);
    }

    /// <summary>
    /// Renders the minimap (small overworld representation) in the top-left.
    /// Each screen is a 4x4 pixel block. Current position highlighted.
    /// </summary>
    private void RenderMinimap(PixelBuffer buffer, int currentRow, int currentCol)
    {
        // Minimap: 16 cols x 8 rows of screens, each screen = 4x4 pixels
        // Total: 64x32 pixels
        FillRect(buffer, MinimapStartX, MinimapStartY, MinimapWidth, MinimapHeight,
                 MinimapBg.R, MinimapBg.G, MinimapBg.B);

        // Draw grid lines (subtle)
        for (int r = 0; r <= 8; r++)
        {
            int y = MinimapStartY + r * 4;
            if (y < HudHeight)
                DrawHLine(buffer, MinimapStartX, y, MinimapWidth, 0x00, 0x30, 0x00);
        }

        for (int c = 0; c <= 16; c++)
        {
            int x = MinimapStartX + c * 4;
            DrawVLine(buffer, x, MinimapStartY, MinimapHeight, 0x00, 0x30, 0x00);
        }

        // Highlight current screen position
        int posX = MinimapStartX + currentCol * 4;
        int posY = MinimapStartY + currentRow * 4;
        FillRect(buffer, posX, posY, 4, 4, MinimapPos.R, MinimapPos.G, MinimapPos.B);
    }

    /// <summary>
    /// Renders heart display. Each heart is 8x8 pixels.
    /// Full hearts = filled, half hearts = left half filled, empty = outline.
    /// HP is in half-hearts (6 = 3 full hearts).
    /// </summary>
    private void RenderHearts(PixelBuffer buffer, int hp, int maxHp)
    {
        int maxHearts = maxHp / 2;
        int fullHearts = hp / 2;
        bool hasHalf = (hp % 2) == 1;

        int heartY = HeartsRow * TileSize;

        for (int i = 0; i < maxHearts; i++)
        {
            int heartX = HeartsStartX + i * (TileSize + 1); // 1px gap

            if (i < fullHearts)
            {
                // Full heart
                RenderHeart(buffer, heartX, heartY, true, false);
            }
            else if (i == fullHearts && hasHalf)
            {
                // Half heart
                RenderHeart(buffer, heartX, heartY, false, true);
            }
            else
            {
                // Empty heart
                RenderHeart(buffer, heartX, heartY, false, false);
            }
        }
    }

    /// <summary>
    /// Renders a single 8x8 heart tile.
    /// </summary>
    private void RenderHeart(PixelBuffer buffer, int x, int y, bool full, bool half)
    {
        // Simple heart shape (8x8 pixels):
        //   .##.##.
        //   #######
        //   #######
        //   .#####.
        //   ..###..
        //   ...#...
        ReadOnlySpan<byte> heartMask = stackalloc byte[]
        {
            0,1,1,0,1,1,0,0,
            1,1,1,1,1,1,1,0,
            1,1,1,1,1,1,1,0,
            0,1,1,1,1,1,0,0,
            0,0,1,1,1,0,0,0,
            0,0,0,1,0,0,0,0,
            0,0,0,0,0,0,0,0,
            0,0,0,0,0,0,0,0,
        };

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (heartMask[row * 8 + col] == 0) continue;

                byte r, g, b;
                if (full)
                {
                    r = HeartFull.R; g = HeartFull.G; b = HeartFull.B;
                }
                else if (half && col < 4)
                {
                    r = HeartFull.R; g = HeartFull.G; b = HeartFull.B;
                }
                else
                {
                    r = HeartEmpty.R; g = HeartEmpty.G; b = HeartEmpty.B;
                }

                buffer.SetPixel(x + col, y + row, r, g, b, 0xFF);
            }
        }
    }

    /// <summary>
    /// Renders item B and item A display placeholders in the center of the HUD.
    /// </summary>
    private void RenderItemDisplay(PixelBuffer buffer, PlayerState player)
    {
        // "B" box
        DrawRect(buffer, ItemDisplayX - 20, ItemDisplayY, 16, 16, BorderColor.R, BorderColor.G, BorderColor.B);
        // "A" box
        DrawRect(buffer, ItemDisplayX + 4, ItemDisplayY, 16, 16, BorderColor.R, BorderColor.G, BorderColor.B);

        // Show equipped B-item indicator (colored square representing item type)
        if (player.Inventory.EquippedBItem != ItemId.None)
        {
            // Simple colored indicator -- full item sprite rendering is Phase 7
            byte ir = 0x00, ig = 0x80, ib = 0xFF; // Blue default
            FillRect(buffer, ItemDisplayX - 16, ItemDisplayY + 4, 8, 8, ir, ig, ib);
        }
    }

    /// <summary>
    /// Renders rupee, key, and bomb counters below the minimap.
    /// </summary>
    private void RenderCounters(PixelBuffer buffer, int rupees, int keys, int bombs)
    {
        // Render counter labels and values as colored squares (placeholder for digit tiles)
        int y = CountersY;

        // Rupee indicator (yellow square)
        FillRect(buffer, MinimapStartX, y, 6, 6, 0xFA, 0x9E, 0x00);
        // Key indicator (blue square)
        FillRect(buffer, MinimapStartX + 32, y, 6, 6, 0x53, 0xAE, 0xFF);
        // Bomb indicator (white square)
        FillRect(buffer, MinimapStartX + 64, y, 6, 6, 0xFF, 0xFF, 0xFF);

        // Counter values as simple number rendering
        RenderDigits(buffer, MinimapStartX + 8, y, rupees, 3);
        RenderDigits(buffer, MinimapStartX + 40, y, keys, 1);
        RenderDigits(buffer, MinimapStartX + 72, y, bombs, 2);
    }

    /// <summary>
    /// Simple digit rendering using 4x5 pixel font (placeholder until tile-based digits).
    /// </summary>
    private void RenderDigits(PixelBuffer buffer, int x, int y, int value, int digits)
    {
        string text = value.ToString().PadLeft(digits, '0');
        for (int i = 0; i < text.Length; i++)
        {
            RenderDigit(buffer, x + i * 5, y, text[i] - '0');
        }
    }

    /// <summary>
    /// Renders a single digit (0-9) as a 4x5 pixel glyph.
    /// </summary>
    private void RenderDigit(PixelBuffer buffer, int x, int y, int digit)
    {
        // Minimal 4x5 pixel font for digits 0-9
        ReadOnlySpan<uint> glyphs = stackalloc uint[]
        {
            0b0110_1001_1001_1001_0110, // 0
            0b0010_0110_0010_0010_0111, // 1
            0b0110_1001_0010_0100_1111, // 2
            0b0110_1001_0010_1001_0110, // 3
            0b1001_1001_1111_0001_0001, // 4
            0b1111_1000_1110_0001_1110, // 5
            0b0110_1000_1110_1001_0110, // 6
            0b1111_0001_0010_0100_0100, // 7
            0b0110_1001_0110_1001_0110, // 8
            0b0110_1001_0111_0001_0110, // 9
        };

        if (digit < 0 || digit > 9) return;

        uint glyph = glyphs[digit];
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                int bitIndex = (4 - row) * 4 + (3 - col);
                if (((glyph >> bitIndex) & 1) == 1)
                {
                    buffer.SetPixel(x + col, y + row, TextColor.R, TextColor.G, TextColor.B, 0xFF);
                }
            }
        }
    }

    // --- Drawing helpers (only write to HUD area) ---

    private static void FillRect(PixelBuffer buffer, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int py = y; py < y + h && py < HudHeight; py++)
            for (int px = x; px < x + w && px < PixelBuffer.Width; px++)
                buffer.SetPixel(px, py, r, g, b, 0xFF);
    }

    private static void DrawRect(PixelBuffer buffer, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        DrawHLine(buffer, x, y, w, r, g, b);
        DrawHLine(buffer, x, y + h - 1, w, r, g, b);
        DrawVLine(buffer, x, y, h, r, g, b);
        DrawVLine(buffer, x + w - 1, y, h, r, g, b);
    }

    private static void DrawHLine(PixelBuffer buffer, int x, int y, int w, byte r, byte g, byte b)
    {
        if (y >= HudHeight) return;
        for (int px = x; px < x + w && px < PixelBuffer.Width; px++)
            buffer.SetPixel(px, y, r, g, b, 0xFF);
    }

    private static void DrawVLine(PixelBuffer buffer, int x, int y, int h, byte r, byte g, byte b)
    {
        for (int py = y; py < y + h && py < HudHeight; py++)
            buffer.SetPixel(x, py, r, g, b, 0xFF);
    }
}
