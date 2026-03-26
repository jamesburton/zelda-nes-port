using ZeldaGame.Engine;

namespace ZeldaGame.Game.Caves;

/// <summary>
/// Types of caves in the game.
/// </summary>
public enum CaveType
{
    /// <summary>Item cave: "Take this" - free item pickup.</summary>
    ItemCave,
    /// <summary>Shop: buy items with rupees.</summary>
    Shop,
    /// <summary>Hint cave: NPC gives text hint only.</summary>
    Hint,
    /// <summary>Sword cave: take sword upgrade.</summary>
    SwordCave
}

/// <summary>
/// Runtime cave data for rendering.
/// </summary>
public sealed class CaveData
{
    public CaveType CaveType { get; set; }
    public string NpcText { get; set; } = "";
    public CaveItem[] Items { get; set; } = Array.Empty<CaveItem>();
}

/// <summary>
/// An item displayed in a cave.
/// </summary>
public sealed class CaveItem
{
    public Items.ItemId ItemId { get; set; }
    public int Price { get; set; }
    public bool IsCollected { get; set; }
    public int Parameter { get; set; }
}

/// <summary>
/// Renders cave interior scenes: dark background with stone walls,
/// centered NPC sprite, items on pedestals, and text message.
/// Uses pixel-level drawing matching HudRenderer pattern.
/// </summary>
public sealed class CaveRenderer
{
    private const int ScreenWidth = 256;
    private const int ScreenHeight = 240;
    private const int HudHeight = 56;
    private const int GameAreaTop = HudHeight;

    // Cave layout constants
    private const int NpcX = 120;      // NPC centered horizontally
    private const int NpcY = 104;      // NPC in upper portion of cave
    private const int TextY = 144;     // Text below NPC
    private const int ItemStartX = 88; // First item position
    private const int ItemSpacing = 40; // Spacing between items
    private const int ItemY = 120;     // Items on pedestal level

    // Colors (NES palette approximations)
    private static readonly byte[] CaveWallColor = { 0x60, 0x40, 0x20, 0xFF };    // Brown walls
    private static readonly byte[] CaveFloorColor = { 0x00, 0x00, 0x00, 0xFF };    // Black floor
    private static readonly byte[] NpcColor = { 0xFC, 0xA0, 0x44, 0xFF };          // NPC sprite color
    private static readonly byte[] TextColor = { 0xFC, 0xFC, 0xFC, 0xFF };         // White text
    private static readonly byte[] ItemColor = { 0xFC, 0xFC, 0x00, 0xFF };         // Yellow item

    /// <summary>
    /// Currently loaded cave data.
    /// </summary>
    public CaveData? CurrentCave { get; private set; }

    /// <summary>
    /// Loads cave data for rendering.
    /// </summary>
    public void LoadCave(CaveData cave)
    {
        CurrentCave = cave;
    }

    /// <summary>
    /// Renders the cave interior to the pixel buffer.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        if (CurrentCave == null) return;

        // 1. Fill game area with black (cave background)
        for (int y = GameAreaTop; y < ScreenHeight; y++)
        {
            for (int x = 0; x < ScreenWidth; x++)
            {
                buffer.SetPixel(x, y, CaveFloorColor[0], CaveFloorColor[1], CaveFloorColor[2], CaveFloorColor[3]);
            }
        }

        // 2. Draw stone wall borders (top and sides)
        DrawWalls(buffer);

        // 3. Draw NPC sprite (simplified rectangle placeholder)
        DrawNpc(buffer);

        // 4. Draw items on pedestals
        DrawItems(buffer);

        // 5. Draw text message
        DrawText(buffer, CurrentCave.NpcText, TextY);
    }

    private void DrawWalls(PixelBuffer buffer)
    {
        // Top wall (2 metatiles high)
        for (int y = GameAreaTop; y < GameAreaTop + 32; y++)
        {
            for (int x = 0; x < ScreenWidth; x++)
            {
                buffer.SetPixel(x, y, CaveWallColor[0], CaveWallColor[1], CaveWallColor[2], CaveWallColor[3]);
            }
        }

        // Left wall (2 metatiles wide)
        for (int y = GameAreaTop; y < ScreenHeight; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                buffer.SetPixel(x, y, CaveWallColor[0], CaveWallColor[1], CaveWallColor[2], CaveWallColor[3]);
            }
        }

        // Right wall (2 metatiles wide)
        for (int y = GameAreaTop; y < ScreenHeight; y++)
        {
            for (int x = ScreenWidth - 32; x < ScreenWidth; x++)
            {
                buffer.SetPixel(x, y, CaveWallColor[0], CaveWallColor[1], CaveWallColor[2], CaveWallColor[3]);
            }
        }

        // Bottom wall
        for (int y = ScreenHeight - 16; y < ScreenHeight; y++)
        {
            for (int x = 0; x < ScreenWidth; x++)
            {
                buffer.SetPixel(x, y, CaveWallColor[0], CaveWallColor[1], CaveWallColor[2], CaveWallColor[3]);
            }
        }
    }

    private void DrawNpc(PixelBuffer buffer)
    {
        // Draw NPC as a 16x16 colored rectangle (placeholder for sprite)
        for (int dy = 0; dy < 16; dy++)
        {
            for (int dx = 0; dx < 16; dx++)
            {
                int px = NpcX + dx;
                int py = NpcY + dy;
                if (px >= 0 && px < ScreenWidth && py >= GameAreaTop && py < ScreenHeight)
                {
                    buffer.SetPixel(px, py, NpcColor[0], NpcColor[1], NpcColor[2], NpcColor[3]);
                }
            }
        }
    }

    private void DrawItems(PixelBuffer buffer)
    {
        if (CurrentCave?.Items == null) return;

        for (int i = 0; i < CurrentCave.Items.Length; i++)
        {
            if (CurrentCave.Items[i].IsCollected) continue;

            int itemX = ItemStartX + i * ItemSpacing;

            // Draw item as 8x8 colored square (placeholder for sprite)
            for (int dy = 0; dy < 8; dy++)
            {
                for (int dx = 0; dx < 8; dx++)
                {
                    int px = itemX + dx;
                    int py = ItemY + dy;
                    if (px >= 0 && px < ScreenWidth && py >= GameAreaTop && py < ScreenHeight)
                    {
                        buffer.SetPixel(px, py, ItemColor[0], ItemColor[1], ItemColor[2], ItemColor[3]);
                    }
                }
            }
        }
    }

    private void DrawText(PixelBuffer buffer, string text, int y)
    {
        if (string.IsNullOrEmpty(text)) return;

        // Simple text rendering: 1 pixel per character width 8, centered
        int totalWidth = text.Length * 8;
        int startX = (ScreenWidth - totalWidth) / 2;

        // Placeholder: just draw white dots for each character position
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ') continue;
            int charX = startX + i * 8;

            // Draw a simple 6x7 block for each character (placeholder)
            for (int dy = 0; dy < 7; dy++)
            {
                for (int dx = 0; dx < 6; dx++)
                {
                    int px = charX + dx;
                    int py = y + dy;
                    if (px >= 0 && px < ScreenWidth && py >= GameAreaTop && py < ScreenHeight)
                    {
                        buffer.SetPixel(px, py, TextColor[0], TextColor[1], TextColor[2], TextColor[3]);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Clears the current cave.
    /// </summary>
    public void Clear()
    {
        CurrentCave = null;
    }
}
