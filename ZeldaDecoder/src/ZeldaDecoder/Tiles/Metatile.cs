namespace ZeldaDecoder.Tiles;

public enum CollisionType
{
    Walkable,
    Solid,
    Water,
    Ladder,
    Stairs,
    Cave,
    Special
}

public record Metatile
{
    public required int TopLeft { get; init; }
    public required int TopRight { get; init; }
    public required int BottomLeft { get; init; }
    public required int BottomRight { get; init; }
    public required int PaletteIndex { get; init; }
    public required CollisionType Collision { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}
