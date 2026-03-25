using ZeldaGame.Engine;

namespace ZeldaGame.Data;

/// <summary>
/// Pre-computed tile pixel lookup: [tileId][paletteId] -> RGBA byte[256].
/// Built at load time so rendering has zero per-pixel palette math.
/// </summary>
public sealed class TileLookup
{
    // Stub: will be implemented in GREEN phase
    public void PreComputeAll(SpriteAtlas atlas, PaletteData[] palettes)
    {
        throw new NotImplementedException();
    }

    public byte[] GetTilePixels(int tileId, int paletteId)
    {
        throw new NotImplementedException();
    }

    public void BlitTile(PixelBuffer buffer, int tileId, int paletteId, int destX, int destY)
    {
        throw new NotImplementedException();
    }
}
