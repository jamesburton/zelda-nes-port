namespace ZeldaGame.Engine;

/// <summary>
/// 256x240 RGBA pixel buffer for NES-resolution rendering.
/// Written to each frame and transferred to canvas via JS interop.
/// </summary>
public sealed class PixelBuffer
{
    public const int Width = 256;
    public const int Height = 240;
    public const int BytesPerPixel = 4;
    public readonly int BufferSize = Width * Height * BytesPerPixel; // 245,760

    private readonly byte[] _buffer = new byte[Width * Height * BytesPerPixel];

    /// <summary>
    /// Returns an ArraySegment wrapping the internal buffer for zero-copy JS interop via MemoryView.
    /// </summary>
    public ArraySegment<byte> AsSegment() => new(_buffer);

    /// <summary>
    /// Fills the entire buffer with the specified RGBA color.
    /// </summary>
    public void Clear(byte r, byte g, byte b, byte a)
    {
        for (int i = 0; i < _buffer.Length; i += BytesPerPixel)
        {
            _buffer[i] = r;
            _buffer[i + 1] = g;
            _buffer[i + 2] = b;
            _buffer[i + 3] = a;
        }
    }

    /// <summary>
    /// Sets a single pixel at (x, y). Ignores out-of-bounds coordinates.
    /// </summary>
    public void SetPixel(int x, int y, byte r, byte g, byte b, byte a)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        int offset = (y * Width + x) * BytesPerPixel;
        _buffer[offset] = r;
        _buffer[offset + 1] = g;
        _buffer[offset + 2] = b;
        _buffer[offset + 3] = a;
    }

    /// <summary>
    /// Copies an 8x8 RGBA tile (256 bytes) into the buffer at (destX, destY).
    /// Uses Buffer.BlockCopy for each row. Skips rows that would be out of bounds.
    /// </summary>
    public void BlitTile8x8(byte[] tileRgba, int destX, int destY)
    {
        const int tileSize = 8;
        const int rowBytes = tileSize * BytesPerPixel; // 32

        for (int row = 0; row < tileSize; row++)
        {
            int screenY = destY + row;
            if (screenY < 0 || screenY >= Height)
                continue;

            int colsToCopy = tileSize;
            int srcOffset = row * rowBytes;
            int dstX = destX;

            // Clip left edge
            if (dstX < 0)
            {
                int skip = -dstX;
                srcOffset += skip * BytesPerPixel;
                colsToCopy -= skip;
                dstX = 0;
            }

            // Clip right edge
            if (dstX + colsToCopy > Width)
            {
                colsToCopy = Width - dstX;
            }

            if (colsToCopy <= 0)
                continue;

            int dstOffset = (screenY * Width + dstX) * BytesPerPixel;
            Buffer.BlockCopy(tileRgba, srcOffset, _buffer, dstOffset, colsToCopy * BytesPerPixel);
        }
    }

    /// <summary>
    /// Direct access to the underlying buffer for advanced rendering.
    /// </summary>
    public byte[] RawBuffer => _buffer;
}
