namespace ZeldaGame.Data;

/// <summary>
/// Holds raw tile pixel indices extracted from a sprite sheet PNG.
/// Each tile is 8x8 pixels, each pixel is a 2bpp color index (0-3).
/// Tiles are stored sequentially: tile 0 at offset 0, tile 1 at offset 64, etc.
/// </summary>
public sealed class SpriteAtlas
{
    private readonly byte[] _pixelIndices;
    private readonly int _tileCount;

    private const int TileSize = 8;
    private const int PixelsPerTile = TileSize * TileSize; // 64

    public SpriteAtlas(byte[] pixelIndices, int tileCount)
    {
        _pixelIndices = pixelIndices;
        _tileCount = tileCount;
    }

    public int TileCount => _tileCount;

    /// <summary>
    /// Returns a byte[64] of 2bpp color indices for one 8x8 tile.
    /// </summary>
    public byte[] GetTilePixels(int tileId)
    {
        if (tileId < 0 || tileId >= _tileCount)
            throw new ArgumentOutOfRangeException(nameof(tileId));

        var result = new byte[PixelsPerTile];
        Array.Copy(_pixelIndices, tileId * PixelsPerTile, result, 0, PixelsPerTile);
        return result;
    }
}
