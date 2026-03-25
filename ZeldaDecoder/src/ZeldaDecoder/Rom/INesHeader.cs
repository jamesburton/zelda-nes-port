namespace ZeldaDecoder.Rom;

public enum Mirroring
{
    Horizontal = 0,
    Vertical = 1
}

public record INesHeader
{
    public required byte[] Magic { get; init; }
    public required int PrgRomBanks { get; init; }
    public required int ChrRomBanks { get; init; }
    public required int Mapper { get; init; }
    public required Mirroring Mirroring { get; init; }
    public required bool HasBatterySram { get; init; }
    public required bool HasTrainer { get; init; }
    public required long FileSize { get; init; }
    public int RomOffset => 0;
    public required byte[] RawBytes { get; init; }
}
