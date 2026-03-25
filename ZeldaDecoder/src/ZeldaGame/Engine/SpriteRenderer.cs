namespace ZeldaGame.Engine;

/// <summary>
/// Renders tiles and sprites to a PixelBuffer with transparency support.
/// </summary>
public static class SpriteRenderer
{
    private const int TileSize = 8;
    private const int Bpp = 4;
    private const int RowBytes = TileSize * Bpp;
    private const int TileBytes = TileSize * TileSize * Bpp;

    /// <summary>
    /// Blits an 8x8 RGBA tile to the pixel buffer with alpha transparency.
    /// Pixels with alpha=0 are skipped (transparent).
    /// </summary>
    public static void BlitTile(PixelBuffer buffer, byte[] tilePixels, int destX, int destY)
    {
        var raw = buffer.RawBuffer;

        for (int row = 0; row < TileSize; row++)
        {
            int screenY = destY + row;
            if (screenY < 0 || screenY >= PixelBuffer.Height) continue;

            for (int col = 0; col < TileSize; col++)
            {
                int screenX = destX + col;
                if (screenX < 0 || screenX >= PixelBuffer.Width) continue;

                int srcIdx = (row * TileSize + col) * Bpp;
                if (tilePixels[srcIdx + 3] == 0) continue; // Transparent

                int dstIdx = (screenY * PixelBuffer.Width + screenX) * Bpp;
                raw[dstIdx] = tilePixels[srcIdx];
                raw[dstIdx + 1] = tilePixels[srcIdx + 1];
                raw[dstIdx + 2] = tilePixels[srcIdx + 2];
                raw[dstIdx + 3] = tilePixels[srcIdx + 3];
            }
        }
    }

    /// <summary>
    /// Blits an 8x8 RGBA tile horizontally flipped.
    /// </summary>
    public static void BlitTileFlippedH(PixelBuffer buffer, byte[] tilePixels, int destX, int destY)
    {
        var raw = buffer.RawBuffer;

        for (int row = 0; row < TileSize; row++)
        {
            int screenY = destY + row;
            if (screenY < 0 || screenY >= PixelBuffer.Height) continue;

            for (int col = 0; col < TileSize; col++)
            {
                int screenX = destX + (TileSize - 1 - col);
                if (screenX < 0 || screenX >= PixelBuffer.Width) continue;

                int srcIdx = (row * TileSize + col) * Bpp;
                if (tilePixels[srcIdx + 3] == 0) continue;

                int dstIdx = (screenY * PixelBuffer.Width + screenX) * Bpp;
                raw[dstIdx] = tilePixels[srcIdx];
                raw[dstIdx + 1] = tilePixels[srcIdx + 1];
                raw[dstIdx + 2] = tilePixels[srcIdx + 2];
                raw[dstIdx + 3] = tilePixels[srcIdx + 3];
            }
        }
    }

    /// <summary>
    /// Blits an 8x8 RGBA tile vertically flipped.
    /// </summary>
    public static void BlitTileFlippedV(PixelBuffer buffer, byte[] tilePixels, int destX, int destY)
    {
        var raw = buffer.RawBuffer;

        for (int row = 0; row < TileSize; row++)
        {
            int screenY = destY + (TileSize - 1 - row);
            if (screenY < 0 || screenY >= PixelBuffer.Height) continue;

            for (int col = 0; col < TileSize; col++)
            {
                int screenX = destX + col;
                if (screenX < 0 || screenX >= PixelBuffer.Width) continue;

                int srcIdx = (row * TileSize + col) * Bpp;
                if (tilePixels[srcIdx + 3] == 0) continue;

                int dstIdx = (screenY * PixelBuffer.Width + screenX) * Bpp;
                raw[dstIdx] = tilePixels[srcIdx];
                raw[dstIdx + 1] = tilePixels[srcIdx + 1];
                raw[dstIdx + 2] = tilePixels[srcIdx + 2];
                raw[dstIdx + 3] = tilePixels[srcIdx + 3];
            }
        }
    }
}
