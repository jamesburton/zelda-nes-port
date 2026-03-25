using ZeldaGame.Engine;

namespace ZeldaGame.Data;

/// <summary>
/// Pre-computed tile pixel lookup: [tileId][paletteId] -> RGBA byte[256].
/// Built at load time so rendering has zero per-pixel palette math.
/// </summary>
public sealed class TileLookup
{
    // lookup[tileId][paletteId] = byte[256] (8x8 * 4 RGBA)
    private byte[][]? _lookup;
    private int _tileCount;
    private int _paletteCount;

    /// <summary>
    /// NES system palette RGB values (64 colors, matching 2C02G PPU).
    /// </summary>
    private static readonly (byte R, byte G, byte B)[] NesPalette =
    {
        (0x62,0x62,0x62),(0x00,0x1F,0xB2),(0x24,0x04,0xC8),(0x52,0x00,0xB2),
        (0x73,0x00,0x76),(0x80,0x00,0x24),(0x73,0x0B,0x00),(0x52,0x28,0x00),
        (0x24,0x44,0x00),(0x00,0x57,0x00),(0x00,0x5C,0x00),(0x00,0x53,0x24),
        (0x00,0x3C,0x76),(0x00,0x00,0x00),(0x00,0x00,0x00),(0x00,0x00,0x00),
        (0xAB,0xAB,0xAB),(0x0D,0x57,0xFF),(0x4B,0x30,0xFF),(0x8A,0x13,0xFF),
        (0xBC,0x08,0xD6),(0xD2,0x12,0x69),(0xC7,0x2E,0x00),(0x9D,0x54,0x00),
        (0x60,0x7B,0x00),(0x20,0x98,0x00),(0x00,0xA3,0x00),(0x00,0x99,0x42),
        (0x00,0x7D,0xB4),(0x00,0x00,0x00),(0x00,0x00,0x00),(0x00,0x00,0x00),
        (0xFF,0xFF,0xFF),(0x53,0xAE,0xFF),(0x90,0x85,0xFF),(0xD3,0x65,0xFF),
        (0xFF,0x57,0xFF),(0xFF,0x5D,0xCF),(0xFF,0x77,0x57),(0xFA,0x9E,0x00),
        (0xBD,0xC7,0x00),(0x7A,0xE7,0x00),(0x43,0xF6,0x11),(0x26,0xEF,0x7E),
        (0x2C,0xD5,0xF6),(0x4E,0x4E,0x4E),(0x00,0x00,0x00),(0x00,0x00,0x00),
        (0xFF,0xFF,0xFF),(0xB6,0xE1,0xFF),(0xCE,0xD1,0xFF),(0xE9,0xC3,0xFF),
        (0xFF,0xBC,0xFF),(0xFF,0xBD,0xF4),(0xFF,0xC6,0xC3),(0xFF,0xD5,0x9A),
        (0xE9,0xE6,0x81),(0xCE,0xF4,0x81),(0xB6,0xFB,0x9A),(0xA9,0xFA,0xC3),
        (0xA9,0xF0,0xF4),(0xB8,0xB8,0xB8),(0x00,0x00,0x00),(0x00,0x00,0x00),
    };

    /// <summary>
    /// Pre-computes RGBA pixel arrays for every tile x palette combination.
    /// Color index 0 in any palette gets alpha=0 (transparent).
    /// </summary>
    public void PreComputeAll(SpriteAtlas atlas, PaletteData[] palettes)
    {
        _tileCount = atlas.TileCount;

        // Build a flat list of all palette sub-palettes (each PaletteData has 4 sub-palettes)
        var allPalettes = new List<byte[]>();
        foreach (var pd in palettes)
        {
            foreach (var subPalette in pd.Palettes)
            {
                var nesIndices = new byte[subPalette.Length];
                for (int i = 0; i < subPalette.Length; i++)
                {
                    nesIndices[i] = ParseHexByte(subPalette[i]);
                }
                allPalettes.Add(nesIndices);
            }
        }

        _paletteCount = allPalettes.Count;
        _lookup = new byte[_tileCount * _paletteCount][];

        for (int tileId = 0; tileId < _tileCount; tileId++)
        {
            var tilePixels = atlas.GetTilePixels(tileId);

            for (int palId = 0; palId < _paletteCount; palId++)
            {
                var rgba = new byte[256]; // 8*8*4
                var palette = allPalettes[palId];

                for (int p = 0; p < 64; p++)
                {
                    int colorIndex = tilePixels[p] & 0x03;
                    int dst = p * 4;

                    if (colorIndex == 0)
                    {
                        // Transparent
                        rgba[dst] = 0;
                        rgba[dst + 1] = 0;
                        rgba[dst + 2] = 0;
                        rgba[dst + 3] = 0;
                    }
                    else
                    {
                        byte nesColor = (byte)(palette[colorIndex] & 0x3F);
                        var (r, g, b) = NesPalette[nesColor];
                        rgba[dst] = r;
                        rgba[dst + 1] = g;
                        rgba[dst + 2] = b;
                        rgba[dst + 3] = 255;
                    }
                }

                _lookup[tileId * _paletteCount + palId] = rgba;
            }
        }
    }

    /// <summary>
    /// Returns the pre-computed RGBA byte[256] for a specific tile and palette.
    /// </summary>
    public byte[] GetTilePixels(int tileId, int paletteId)
    {
        if (_lookup == null)
            throw new InvalidOperationException("TileLookup not initialized. Call PreComputeAll first.");

        if (tileId < 0 || tileId >= _tileCount || paletteId < 0 || paletteId >= _paletteCount)
            return new byte[256]; // Return transparent for out-of-range

        return _lookup[tileId * _paletteCount + paletteId];
    }

    /// <summary>
    /// Blits a pre-computed tile to the pixel buffer at (destX, destY).
    /// Skips transparent pixels (alpha=0).
    /// </summary>
    public void BlitTile(PixelBuffer buffer, int tileId, int paletteId, int destX, int destY)
    {
        var tilePixels = GetTilePixels(tileId, paletteId);
        SpriteRenderer.BlitTile(buffer, tilePixels, destX, destY);
    }

    /// <summary>
    /// Returns the total number of palettes available.
    /// </summary>
    public int PaletteCount => _paletteCount;

    private static byte ParseHexByte(string hex)
    {
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            hex = hex[2..];
        return byte.Parse(hex, System.Globalization.NumberStyles.HexNumber);
    }
}
