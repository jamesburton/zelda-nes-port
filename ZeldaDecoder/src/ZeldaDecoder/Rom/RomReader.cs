namespace ZeldaDecoder.Rom;

public record RomData(INesHeader Header, PrgBank[] PrgBanks);

public static class RomReader
{
    private const int HeaderSize = 16;
    private const int PrgBankSize = 16384;
    private static readonly byte[] INesMagic = [0x4E, 0x45, 0x53, 0x1A]; // "NES\x1A"

    public static RomData Read(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"ROM file not found: {filePath}", filePath);

        var fileBytes = File.ReadAllBytes(filePath);

        if (fileBytes.Length < HeaderSize)
            throw new InvalidDataException(
                $"File is truncated or not a valid iNES ROM: expected at least {HeaderSize} bytes for header, got {fileBytes.Length}");

        // Validate iNES magic bytes
        if (fileBytes[0] != INesMagic[0] || fileBytes[1] != INesMagic[1] ||
            fileBytes[2] != INesMagic[2] || fileBytes[3] != INesMagic[3])
            throw new InvalidDataException(
                "Not a valid iNES ROM: missing iNES magic bytes (expected 'NES\\x1A')");

        var rawHeaderBytes = new byte[HeaderSize];
        Array.Copy(fileBytes, 0, rawHeaderBytes, 0, HeaderSize);

        int prgRomBanks = fileBytes[4];
        int chrRomBanks = fileBytes[5];
        byte flags6 = fileBytes[6];
        byte flags7 = fileBytes[7];

        var mirroring = (flags6 & 0x01) == 0 ? Mirroring.Horizontal : Mirroring.Vertical;
        bool hasBatterySram = (flags6 & 0x02) != 0;
        bool hasTrainer = (flags6 & 0x04) != 0;
        int mapper = (flags7 & 0xF0) | (flags6 >> 4);

        var header = new INesHeader
        {
            Magic = [fileBytes[0], fileBytes[1], fileBytes[2], fileBytes[3]],
            PrgRomBanks = prgRomBanks,
            ChrRomBanks = chrRomBanks,
            Mapper = mapper,
            Mirroring = mirroring,
            HasBatterySram = hasBatterySram,
            HasTrainer = hasTrainer,
            FileSize = fileBytes.Length,
            RawBytes = rawHeaderBytes
        };

        int prgDataOffset = HeaderSize + (hasTrainer ? 512 : 0);
        int expectedPrgSize = prgRomBanks * PrgBankSize;

        if (fileBytes.Length < prgDataOffset + expectedPrgSize)
            throw new InvalidDataException(
                $"File is truncated: expected {prgDataOffset + expectedPrgSize} bytes for header + PRG data, got {fileBytes.Length}");

        var prgBanks = new PrgBank[prgRomBanks];
        for (int i = 0; i < prgRomBanks; i++)
        {
            var bankData = new byte[PrgBankSize];
            Array.Copy(fileBytes, prgDataOffset + i * PrgBankSize, bankData, 0, PrgBankSize);
            prgBanks[i] = new PrgBank
            {
                BankIndex = i,
                Data = bankData
            };
        }

        return new RomData(header, prgBanks);
    }
}
