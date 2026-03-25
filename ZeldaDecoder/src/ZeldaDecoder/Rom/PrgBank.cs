namespace ZeldaDecoder.Rom;

public class PrgBank
{
    public required int BankIndex { get; init; }
    public required byte[] Data { get; init; }
    public int RomOffset => 16 + BankIndex * 16384;
}
