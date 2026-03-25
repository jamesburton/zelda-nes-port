namespace ZeldaDecoder.Tiles;

public class PatternTable
{
    public int BankIndex { get; }
    public int TableIndex { get; }
    public int RomOffset { get; }
    public int TileCount => _tiles.Length;

    private readonly byte[][,] _tiles;

    public PatternTable(byte[][,] tiles, int bankIndex, int tableIndex, int romOffset)
    {
        _tiles = tiles;
        BankIndex = bankIndex;
        TableIndex = tableIndex;
        RomOffset = romOffset;
    }

    public byte[,] GetTile(int index)
    {
        if (index < 0 || index >= _tiles.Length)
            throw new ArgumentOutOfRangeException(nameof(index), $"Tile index {index} out of range [0, {_tiles.Length})");
        return _tiles[index];
    }
}
