namespace ZeldaDecoder.Rom;

public record RomData(INesHeader Header, PrgBank[] PrgBanks);

public static class RomReader
{
    public static RomData Read(string filePath)
    {
        throw new NotImplementedException("RomReader not yet implemented");
    }
}
