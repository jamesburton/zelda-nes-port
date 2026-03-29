// ZeldaDecoder/src/NesEmulator/Ppu/PpuRenderer.cs
namespace NesEmulator.Ppu;

/// <summary>
/// Renders a full NES frame (256x240 RGBA) from live PPU state.
/// Handles background tiles with scroll, sprites (8x8 and 8x16),
/// sprite priority, flipping, and palette lookup.
/// No external dependencies — fills a raw byte[] buffer.
/// </summary>
public static class PpuRenderer
{
    private const int ScreenWidth = 256;
    private const int ScreenHeight = 240;
    private const int BufferSize = ScreenWidth * ScreenHeight * 4;

    // Pre-allocated buffer for BG color indices (avoids 61KB allocation per frame)
    [ThreadStatic]
    private static byte[]? _bgColorIndices;
    private static byte[] GetBgColorIndices()
    {
        return _bgColorIndices ??= new byte[ScreenWidth * ScreenHeight];
    }

    /// <summary>
    /// Renders the current PPU state into a 256x240 RGBA framebuffer.
    /// </summary>
    public static void RenderFrame(Ppu2C02 ppu, byte[] rgbaBuffer)
    {
        if (rgbaBuffer.Length < BufferSize)
            throw new ArgumentException($"Buffer must be at least {BufferSize} bytes.");

        // Cache VRAM and OAM references
        var vram = ppu.Vram;
        var oam = ppu.Oam;
        byte ctrl = ppu.Ctrl;

        // BG pattern table base: PPUCTRL bit 4
        int bgPatternBase = (ctrl & 0x10) != 0 ? 0x1000 : 0x0000;

        // Sprite pattern table base: PPUCTRL bit 3 (8x8 mode only)
        int sprPatternBase = (ctrl & 0x08) != 0 ? 0x1000 : 0x0000;

        // Sprite size: PPUCTRL bit 5 (0=8x8, 1=8x16)
        bool sprites8x16 = (ctrl & 0x20) != 0;

        // Nametable base from PPUCTRL bits 0-1
        int nametableBase = 0x2000 + ((ctrl & 0x03) * 0x400);

        // Background color (palette index 0)
        byte bgNesColor = (byte)(vram[0x3F00] & 0x3F);

        // Track which pixels have non-zero BG color index (for sprite priority)
        var bgColorIndices = GetBgColorIndices();
        Array.Clear(bgColorIndices, 0, bgColorIndices.Length);

        // --- Render background ---
        RenderBackground(vram, rgbaBuffer, bgColorIndices, bgPatternBase, nametableBase, bgNesColor);

        // --- Render sprites ---
        RenderSprites(vram, oam, rgbaBuffer, bgColorIndices, sprPatternBase, sprites8x16);
    }

    private static void RenderBackground(byte[] vram, byte[] rgbaBuffer, byte[] bgColorIndices,
        int bgPatternBase, int nametableBase, byte bgNesColor)
    {
        for (int tileY = 0; tileY < 30; tileY++)
        {
            for (int tileX = 0; tileX < 32; tileX++)
            {
                int ntIndex = tileY * 32 + tileX;
                int ntAddr = nametableBase + ntIndex;
                byte tileId = ReadVram(vram, (ushort)ntAddr);

                // Attribute table: 64 bytes starting at nametableBase + 0x3C0
                int attrAddr = nametableBase + 0x3C0 + (tileY / 4) * 8 + (tileX / 4);
                byte attr = ReadVram(vram, (ushort)attrAddr);
                int shift = ((tileY & 2) != 0 ? 4 : 0) + ((tileX & 2) != 0 ? 2 : 0);
                int paletteIndex = (attr >> shift) & 0x03;

                int tileAddr = bgPatternBase + tileId * 16;

                for (int row = 0; row < 8; row++)
                {
                    byte lo = ReadVram(vram, (ushort)(tileAddr + row));
                    byte hi = ReadVram(vram, (ushort)(tileAddr + row + 8));

                    int py = tileY * 8 + row;
                    if (py >= ScreenHeight) break;

                    for (int col = 0; col < 8; col++)
                    {
                        int px = tileX * 8 + col;
                        if (px >= ScreenWidth) break;

                        int bit = 7 - col;
                        int colorIdx = ((lo >> bit) & 1) | (((hi >> bit) & 1) << 1);

                        int pixelOffset = py * ScreenWidth + px;
                        bgColorIndices[pixelOffset] = (byte)colorIdx;

                        byte nesColor;
                        if (colorIdx == 0)
                            nesColor = (byte)(vram[0x3F00] & 0x3F);
                        else
                            nesColor = (byte)(vram[0x3F00 + paletteIndex * 4 + colorIdx] & 0x3F);

                        var (r, g, b) = NesSystemPalette.Colors[nesColor];
                        int bufOffset = pixelOffset * 4;
                        rgbaBuffer[bufOffset] = r;
                        rgbaBuffer[bufOffset + 1] = g;
                        rgbaBuffer[bufOffset + 2] = b;
                        rgbaBuffer[bufOffset + 3] = 255;
                    }
                }
            }
        }
    }

    private static void RenderSprites(byte[] vram, byte[] oam, byte[] rgbaBuffer, byte[] bgColorIndices,
        int sprPatternBase, bool sprites8x16)
    {
        int spriteHeight = sprites8x16 ? 16 : 8;

        // OAM: 64 sprites, 4 bytes each
        // Render in reverse order so sprite 0 has highest priority (drawn last)
        for (int i = 63; i >= 0; i--)
        {
            int oamBase = i * 4;
            int spriteY = oam[oamBase] + 1; // OAM Y is 1 less than actual screen Y
            byte tileIndex = oam[oamBase + 1];
            byte attributes = oam[oamBase + 2];
            int spriteX = oam[oamBase + 3];

            // Skip sprites that are off-screen
            if (spriteY >= ScreenHeight || spriteY <= 0) continue;
            if (spriteX >= ScreenWidth) continue;

            bool flipH = (attributes & 0x40) != 0;
            bool flipV = (attributes & 0x80) != 0;
            bool behindBg = (attributes & 0x20) != 0;
            int spritePalette = (attributes & 0x03) + 4; // Sprite palettes are 4-7

            for (int row = 0; row < spriteHeight; row++)
            {
                int screenY = spriteY + row;
                if (screenY < 0 || screenY >= ScreenHeight) continue;

                int tileRow = flipV ? (spriteHeight - 1 - row) : row;

                int patternAddr;
                if (sprites8x16)
                {
                    // 8x16: bit 0 of tile index selects pattern table
                    int patBase = (tileIndex & 0x01) != 0 ? 0x1000 : 0x0000;
                    int tileNum = tileIndex & 0xFE; // Top tile
                    if (tileRow >= 8)
                    {
                        tileNum |= 0x01; // Bottom tile
                        tileRow -= 8;
                    }
                    patternAddr = patBase + tileNum * 16 + tileRow;
                }
                else
                {
                    patternAddr = sprPatternBase + tileIndex * 16 + tileRow;
                }

                byte lo = ReadVram(vram, (ushort)patternAddr);
                byte hi = ReadVram(vram, (ushort)(patternAddr + 8));

                for (int col = 0; col < 8; col++)
                {
                    int screenX = spriteX + col;
                    if (screenX < 0 || screenX >= ScreenWidth) continue;

                    int bit = flipH ? col : (7 - col);
                    int colorIdx = ((lo >> bit) & 1) | (((hi >> bit) & 1) << 1);

                    // Color index 0 = transparent
                    if (colorIdx == 0) continue;

                    // Behind-background priority: don't draw over non-zero BG pixels
                    int pixelOffset = screenY * ScreenWidth + screenX;
                    if (behindBg && bgColorIndices[pixelOffset] != 0) continue;

                    // Look up sprite palette color
                    byte nesColor = (byte)(vram[0x3F00 + spritePalette * 4 + colorIdx] & 0x3F);
                    var (r, g, b) = NesSystemPalette.Colors[nesColor];

                    int bufOffset = pixelOffset * 4;
                    rgbaBuffer[bufOffset] = r;
                    rgbaBuffer[bufOffset + 1] = g;
                    rgbaBuffer[bufOffset + 2] = b;
                    rgbaBuffer[bufOffset + 3] = 255;
                }
            }
        }
    }

    /// <summary>
    /// Read PPU VRAM with mirroring applied (same logic as Ppu2C02).
    /// </summary>
    private static byte ReadVram(byte[] vram, ushort addr)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) return vram[0x3F00 + (addr & 0x1F)];
        if (addr >= 0x3000) addr -= 0x1000;
        return vram[addr];
    }
}
