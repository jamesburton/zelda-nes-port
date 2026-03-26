using ZeldaGame.Engine;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Game.HUD;

/// <summary>
/// Renders and handles input for the inventory/pause subscreen.
/// Layout:
///   - Top: "INVENTORY" label and B-item display box
///   - Middle: 2x4 item grid with cursor selection
///   - Bottom: Dungeon map (if owned), triforce pieces, counters
/// Items grid (row, col):
///   Row 0: Boomerang(0,0) Bomb(0,1) Arrow(0,2) Candle(0,3)
///   Row 1: Recorder(1,0) Food(1,1) Potion(1,2) Wand(1,3)
/// </summary>
public sealed class InventoryScreen
{
    public const int GridRows = 2;
    public const int GridCols = 4;
    public const int SlotWidth = 24;
    public const int SlotHeight = 16;

    // Grid position on screen
    private const int GridStartX = 68; // Centered: (256 - 4*24) / 2 = 68
    private const int GridStartY = 72; // Below the "INVENTORY" label

    // Item mapping: grid slot to ItemId
    private static readonly ItemId[,] SlotItems = new ItemId[GridRows, GridCols]
    {
        { ItemId.Boomerang, ItemId.Bomb, ItemId.Arrow, ItemId.BlueCandle },
        { ItemId.Recorder, ItemId.Food, ItemId.Potion, ItemId.Wand }
    };

    /// <summary>Current cursor row (0-1).</summary>
    public int CursorRow { get; private set; }

    /// <summary>Current cursor column (0-3).</summary>
    public int CursorCol { get; private set; }

    /// <summary>Cursor flash timer for visual effect.</summary>
    private int _cursorFlashTimer;

    /// <summary>
    /// Processes input for cursor movement and item selection.
    /// </summary>
    public void Update(InputState input, PlayerState player)
    {
        // Cursor movement (edge-triggered via IsButtonDown)
        if (input.IsButtonDown(NesButton.Right))
        {
            CursorCol = (CursorCol + 1) % GridCols;
        }
        else if (input.IsButtonDown(NesButton.Left))
        {
            CursorCol = (CursorCol - 1 + GridCols) % GridCols;
        }

        if (input.IsButtonDown(NesButton.Down))
        {
            CursorRow = (CursorRow + 1) % GridRows;
        }
        else if (input.IsButtonDown(NesButton.Up))
        {
            CursorRow = (CursorRow - 1 + GridRows) % GridRows;
        }

        // Item selection (A or B button)
        if (input.IsButtonDown(NesButton.A) || input.IsButtonDown(NesButton.B))
        {
            var item = SlotItems[CursorRow, CursorCol];
            if (PlayerHasItem(player.Inventory, item))
            {
                player.Inventory.EquippedBItem = item;
            }
        }

        _cursorFlashTimer++;
    }

    /// <summary>
    /// Renders the full inventory screen to the pixel buffer.
    /// </summary>
    public void Render(PixelBuffer buffer, PlayerState player)
    {
        // Background
        FillRect(buffer, 0, 0, PixelBuffer.Width, PixelBuffer.Height, 0x00, 0x00, 0x00);

        // "INVENTORY" label area (top)
        RenderLabel(buffer);

        // B-item display box
        RenderBItemBox(buffer, player.Inventory);

        // Item grid
        RenderItemGrid(buffer, player.Inventory);

        // Cursor (flashing rectangle)
        RenderCursor(buffer);

        // Counters (rupees, keys, bombs)
        RenderCounters(buffer, player.Inventory);

        // Triforce pieces display
        RenderTriforcePieces(buffer, player.Inventory);
    }

    private void RenderLabel(PixelBuffer buffer)
    {
        // "INVENTORY" text at top of screen - simple pixel text
        // Rendered as white text on black background
        int textY = 16;
        int textX = 80;
        // Simple "INVENTORY" placeholder using colored bar
        FillRect(buffer, textX, textY, 96, 8, 0xFF, 0xFF, 0xFF);
    }

    private void RenderBItemBox(PixelBuffer buffer, Inventory inv)
    {
        // B-item display box on the left
        int boxX = 24;
        int boxY = 40;
        int boxSize = 24;

        // Border
        DrawRect(buffer, boxX, boxY, boxSize, boxSize, 0xAB, 0xAB, 0xAB);

        // "B" label above
        FillRect(buffer, boxX + 8, boxY - 10, 8, 8, 0xFF, 0xFF, 0xFF);

        // Show equipped item icon (colored square placeholder)
        if (inv.EquippedBItem != ItemId.None)
        {
            var color = GetItemColor(inv.EquippedBItem);
            FillRect(buffer, boxX + 4, boxY + 4, 16, 16, color.r, color.g, color.b);
        }
    }

    private void RenderItemGrid(PixelBuffer buffer, Inventory inv)
    {
        for (int row = 0; row < GridRows; row++)
        {
            for (int col = 0; col < GridCols; col++)
            {
                int x = GridStartX + col * SlotWidth;
                int y = GridStartY + row * SlotHeight;

                var item = SlotItems[row, col];
                bool hasItem = PlayerHasItem(inv, item);

                if (hasItem)
                {
                    // Item sprite (colored square placeholder)
                    var color = GetItemColor(item);
                    FillRect(buffer, x + 4, y + 2, 16, 12, color.r, color.g, color.b);
                }
                else
                {
                    // Dark empty slot
                    FillRect(buffer, x + 4, y + 2, 16, 12, 0x20, 0x20, 0x20);
                }

                // Slot border
                DrawRect(buffer, x, y, SlotWidth, SlotHeight, 0x40, 0x40, 0x40);
            }
        }
    }

    private void RenderCursor(PixelBuffer buffer)
    {
        // Flash every 8 frames
        bool visible = (_cursorFlashTimer / 8) % 2 == 0;
        if (!visible) return;

        int x = GridStartX + CursorCol * SlotWidth;
        int y = GridStartY + CursorRow * SlotHeight;

        // Bright white cursor rectangle
        DrawRect(buffer, x - 1, y - 1, SlotWidth + 2, SlotHeight + 2, 0xFF, 0xFF, 0xFF);
    }

    private void RenderCounters(PixelBuffer buffer, Inventory inv)
    {
        int y = 160;

        // Rupee counter
        FillRect(buffer, 24, y, 6, 6, 0xFA, 0x9E, 0x00); // Yellow
        // Key counter
        FillRect(buffer, 88, y, 6, 6, 0x53, 0xAE, 0xFF); // Blue
        // Bomb counter
        FillRect(buffer, 152, y, 6, 6, 0xFF, 0xFF, 0xFF); // White
    }

    private void RenderTriforcePieces(PixelBuffer buffer, Inventory inv)
    {
        int baseX = 168;
        int baseY = 120;

        // 8 triforce piece slots arranged in a pattern
        for (int i = 0; i < 8; i++)
        {
            int x = baseX + (i % 4) * 16;
            int y = baseY + (i / 4) * 16;

            bool hasPiece = inv.HasTriforcePiece(i + 1); // Dungeons 1-8
            byte r = hasPiece ? (byte)0xFA : (byte)0x30;
            byte g = hasPiece ? (byte)0x9E : (byte)0x30;
            byte b = hasPiece ? (byte)0x00 : (byte)0x30;

            // Triangle placeholder (filled square for now)
            FillRect(buffer, x, y, 12, 12, r, g, b);
        }
    }

    /// <summary>
    /// Checks if the player has the given item.
    /// </summary>
    private static bool PlayerHasItem(Inventory inv, ItemId item)
    {
        return item switch
        {
            ItemId.Boomerang => inv.HasBoomerang || inv.HasMagicalBoomerang,
            ItemId.Bomb => inv.BombCount > 0,
            ItemId.Arrow => inv.HasBow, // Arrows require bow
            ItemId.BlueCandle => inv.HasBlueCandle || inv.HasRedCandle,
            ItemId.Recorder => inv.HasRecorder,
            ItemId.Food => inv.HasFood,
            ItemId.Potion => inv.PotionCount > 0,
            ItemId.Wand => inv.HasWand,
            _ => false
        };
    }

    /// <summary>
    /// Returns a representative color for each item type (placeholder for sprites).
    /// </summary>
    private static (byte r, byte g, byte b) GetItemColor(ItemId item)
    {
        return item switch
        {
            ItemId.Boomerang => (0x8B, 0x45, 0x13), // Brown
            ItemId.Bomb => (0x00, 0x00, 0x80),       // Navy
            ItemId.Arrow => (0xC0, 0xC0, 0xC0),      // Silver
            ItemId.BlueCandle => (0x00, 0x00, 0xFF),  // Blue
            ItemId.Recorder => (0xFF, 0xD7, 0x00),    // Gold
            ItemId.Food => (0xFF, 0x00, 0x00),        // Red
            ItemId.Potion => (0x00, 0xFF, 0x00),      // Green
            ItemId.Wand => (0xFF, 0x69, 0xB4),        // Pink
            _ => (0x80, 0x80, 0x80)                   // Gray
        };
    }

    // --- Drawing helpers ---
    private static void FillRect(PixelBuffer buffer, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                buffer.SetPixel(px, py, r, g, b, 0xFF);
    }

    private static void DrawRect(PixelBuffer buffer, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int px = x; px < x + w; px++)
        {
            buffer.SetPixel(px, y, r, g, b, 0xFF);
            buffer.SetPixel(px, y + h - 1, r, g, b, 0xFF);
        }
        for (int py = y; py < y + h; py++)
        {
            buffer.SetPixel(x, py, r, g, b, 0xFF);
            buffer.SetPixel(x + w - 1, py, r, g, b, 0xFF);
        }
    }
}
