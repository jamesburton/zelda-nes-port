// ZeldaDecoder/src/NesEmulator/Ppu/PpuRenderer.cs
using System.Runtime.CompilerServices;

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

    // Pre-allocated RGB palette cache (32 entries × 3 bytes = 96 bytes, avoids per-pixel lookup)
    [ThreadStatic]
    private static byte[]? _rgbPaletteCache;
    private static byte[] GetRgbPaletteCache()
    {
        return _rgbPaletteCache ??= new byte[32 * 3];
    }

    /// <summary>
    /// Renders the current PPU state into a 256x240 RGBA framebuffer.
    /// </summary>
    public static void RenderFrame(Ppu2C02 ppu, byte[] rgbaBuffer)
    {
        if (rgbaBuffer.Length < BufferSize)
            throw new ArgumentException($"Buffer must be at least {BufferSize} bytes.");

        // Cache VRAM and OAM references locally
        var vram = ppu.Vram;
        var oam = ppu.Oam;
        byte ctrl = ppu.Ctrl;
        var chrRead = ppu.ChrRead;

        // BG pattern table base: PPUCTRL bit 4
        int bgPatternBase = (ctrl & 0x10) != 0 ? 0x1000 : 0x0000;

        // Sprite pattern table base: PPUCTRL bit 3 (8x8 mode only)
        int sprPatternBase = (ctrl & 0x08) != 0 ? 0x1000 : 0x0000;

        // Sprite size: PPUCTRL bit 5 (0=8x8, 1=8x16)
        bool sprites8x16 = (ctrl & 0x20) != 0;

        // Nametable base from PPUCTRL bits 0-1
        int nametableBase = 0x2000 + ((ctrl & 0x03) * 0x400);

        // Pre-compute RGB palette from current NES palette RAM (32 entries → 96 bytes RGB)
        var rgbPalette = GetRgbPaletteCache();
        var sysPalette = NesSystemPalette.Colors;
        for (int i = 0; i < 32; i++)
        {
            var (r, g, b) = sysPalette[vram[0x3F00 + i] & 0x3F];
            int off = i * 3;
            rgbPalette[off] = r;
            rgbPalette[off + 1] = g;
            rgbPalette[off + 2] = b;
        }

        // Track which pixels have non-zero BG color index (for sprite priority)
        var bgColorIndices = GetBgColorIndices();
        Array.Clear(bgColorIndices, 0, bgColorIndices.Length);

        // --- Render background ---
        RenderBackground(vram, rgbaBuffer, bgColorIndices, rgbPalette, bgPatternBase, nametableBase, chrRead);

        // --- Render sprites ---
        RenderSprites(vram, oam, rgbaBuffer, bgColorIndices, rgbPalette, sprPatternBase, sprites8x16, chrRead);
    }

    private static void RenderBackground(byte[] vram, byte[] rgbaBuffer, byte[] bgColorIndices,
        byte[] rgbPalette, int bgPatternBase, int nametableBase, Func<ushort, byte>? chrRead)
    {
        for (int tileY = 0; tileY < 30; tileY++)
        {
            int tileYx32 = tileY * 32;
            int pyBase = tileY * 8;
            int attrRowBase = nametableBase + 0x3C0 + (tileY / 4) * 8;
            int yShift = (tileY & 2) != 0 ? 4 : 0;

            for (int tileX = 0; tileX < 32; tileX++)
            {
                // Direct VRAM array access — nametable addresses are always < 0x3000
                int ntAddr = nametableBase + tileYx32 + tileX;
                byte tileId = vram[ntAddr];

                // Attribute table lookup — also direct array access
                byte attr = vram[attrRowBase + (tileX / 4)];
                int shift = yShift + ((tileX & 2) != 0 ? 2 : 0);
                int paletteIndex = (attr >> shift) & 0x03;
                int palBase = paletteIndex * 4;

                int tileAddr = bgPatternBase + tileId * 16;
                int pxBase = tileX * 8;

                for (int row = 0; row < 8; row++)
                {
                    int py = pyBase + row;
                    if (py >= ScreenHeight) break;

                    // Pattern table read: use mapper CHR if available, else direct VRAM
                    byte lo = chrRead != null ? chrRead((ushort)(tileAddr + row)) : vram[tileAddr + row];
                    byte hi = chrRead != null ? chrRead((ushort)(tileAddr + row + 8)) : vram[tileAddr + row + 8];

                    int rowOffset = py * ScreenWidth;

                    for (int col = 0; col < 8; col++)
                    {
                        int bit = 7 - col;
                        int colorIdx = ((lo >> bit) & 1) | (((hi >> bit) & 1) << 1);

                        int pixelOffset = rowOffset + pxBase + col;
                        bgColorIndices[pixelOffset] = (byte)colorIdx;

                        // Use pre-computed RGB palette: index 0 = BG color, else palette*4+colorIdx
                        int rgbIdx = (colorIdx == 0 ? 0 : palBase + colorIdx) * 3;

                        int bufOffset = pixelOffset * 4;
                        rgbaBuffer[bufOffset] = rgbPalette[rgbIdx];
                        rgbaBuffer[bufOffset + 1] = rgbPalette[rgbIdx + 1];
                        rgbaBuffer[bufOffset + 2] = rgbPalette[rgbIdx + 2];
                        rgbaBuffer[bufOffset + 3] = 255;
                    }
                }
            }
        }
    }

    private static void RenderSprites(byte[] vram, byte[] oam, byte[] rgbaBuffer, byte[] bgColorIndices,
        byte[] rgbPalette, int sprPatternBase, bool sprites8x16, Func<ushort, byte>? chrRead)
    {
        int spriteHeight = sprites8x16 ? 16 : 8;

        // OAM: 64 sprites, 4 bytes each
        // Render in reverse order so sprite 0 has highest priority (drawn last)
        for (int i = 63; i >= 0; i--)
        {
            int oamBase = i * 4;
            int spriteY = oam[oamBase] + 1; // OAM Y is 1 less than actual screen Y
            int spriteX = oam[oamBase + 3];

            // Skip sprites that are off-screen
            if (spriteY >= ScreenHeight || spriteY <= 0) continue;
            if (spriteX >= ScreenWidth) continue;

            byte tileIndex = oam[oamBase + 1];
            byte attributes = oam[oamBase + 2];

            bool flipH = (attributes & 0x40) != 0;
            bool flipV = (attributes & 0x80) != 0;
            bool behindBg = (attributes & 0x20) != 0;
            int spritePalBase = ((attributes & 0x03) + 4) * 4; // Sprite palettes are 4-7

            for (int row = 0; row < spriteHeight; row++)
            {
                int screenY = spriteY + row;
                if (screenY < 0 || screenY >= ScreenHeight) continue;

                int tileRow = flipV ? (spriteHeight - 1 - row) : row;

                int patternAddr;
                if (sprites8x16)
                {
                    int patBase = (tileIndex & 0x01) != 0 ? 0x1000 : 0x0000;
                    int tileNum = tileIndex & 0xFE;
                    if (tileRow >= 8)
                    {
                        tileNum |= 0x01;
                        tileRow -= 8;
                    }
                    patternAddr = patBase + tileNum * 16 + tileRow;
                }
                else
                {
                    patternAddr = sprPatternBase + tileIndex * 16 + tileRow;
                }

                // Pattern table read: use mapper CHR if available, else direct VRAM
                byte lo = chrRead != null ? chrRead((ushort)patternAddr) : vram[patternAddr];
                byte hi = chrRead != null ? chrRead((ushort)(patternAddr + 8)) : vram[patternAddr + 8];

                // Skip entirely transparent rows
                if ((lo | hi) == 0) continue;

                int rowOffset = screenY * ScreenWidth;

                for (int col = 0; col < 8; col++)
                {
                    int screenX = spriteX + col;
                    if (screenX >= ScreenWidth) break; // spriteX >= 0 always for NES

                    int bit = flipH ? col : (7 - col);
                    int colorIdx = ((lo >> bit) & 1) | (((hi >> bit) & 1) << 1);

                    if (colorIdx == 0) continue;

                    int pixelOffset = rowOffset + screenX;
                    if (behindBg && bgColorIndices[pixelOffset] != 0) continue;

                    // Use pre-computed RGB palette
                    int rgbIdx = (spritePalBase + colorIdx) * 3;

                    int bufOffset = pixelOffset * 4;
                    rgbaBuffer[bufOffset] = rgbPalette[rgbIdx];
                    rgbaBuffer[bufOffset + 1] = rgbPalette[rgbIdx + 1];
                    rgbaBuffer[bufOffset + 2] = rgbPalette[rgbIdx + 2];
                    rgbaBuffer[bufOffset + 3] = 255;
                }
            }
        }
    }
}
