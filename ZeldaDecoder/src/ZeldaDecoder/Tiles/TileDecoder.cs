using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tiles;

public static class TileDecoder
{
    public static byte[,] DecodeTile(byte[] data, int offset)
    {
        throw new NotImplementedException();
    }

    public static PatternTable DecodePatternTable(byte[] data, int offset, int bankIndex, int tableIndex)
    {
        throw new NotImplementedException();
    }

    public static List<PatternTable> ExtractAllTables(RomData rom)
    {
        throw new NotImplementedException();
    }
}
