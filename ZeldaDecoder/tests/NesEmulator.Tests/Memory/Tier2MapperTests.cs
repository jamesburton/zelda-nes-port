using NesEmulator.Memory.Mapper;
using FluentAssertions;

namespace NesEmulator.Tests.Memory;

public class Tier2MapperTests
{
    private static readonly byte[] EmptyChr = Array.Empty<byte>();

    // ── ColorDreams (mapper 11) ─────────────────────────────────────────────

    [Fact]
    public void ColorDreams_PrgBankSelect_Bits01()
    {
        // 4 x 32KB PRG banks, each byte = bank index
        var prg = new byte[4 * 0x8000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x8000; i++)
                prg[b * 0x8000 + i] = (byte)b;

        var mapper = new ColorDreamsMapper(prg, EmptyChr);

        // Default: bank 0
        mapper.ReadPrg(0x8000).Should().Be(0);

        // Select bank 2 via bits 0-1
        mapper.WritePrg(0x8000, 0x02);
        mapper.ReadPrg(0x8000).Should().Be(2);

        // Select bank 3
        mapper.WritePrg(0x8000, 0x03);
        mapper.ReadPrg(0x8000).Should().Be(3);
    }

    [Fact]
    public void ColorDreams_ChrBankSelect_Bits45()
    {
        var prg = new byte[0x8000];

        // 4 x 8KB CHR banks, each byte = bank index
        var chr = new byte[4 * 0x2000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x2000; i++)
                chr[b * 0x2000 + i] = (byte)b;

        var mapper = new ColorDreamsMapper(prg, chr);
        mapper.UsesChrRom.Should().BeTrue();

        // Default: CHR bank 0
        mapper.ReadChr(0x0000).Should().Be(0);

        // bits 4-5 = CHR bank 2 → write 0x20
        mapper.WritePrg(0x8000, 0x20);
        mapper.ReadChr(0x0000).Should().Be(2);

        // bits 4-5 = CHR bank 3, bits 0-1 = PRG bank 1 → write 0x31
        mapper.WritePrg(0x8000, 0x31);
        mapper.ReadChr(0x0000).Should().Be(3);
    }

    [Fact]
    public void ColorDreams_ChrRam_WhenNoChrRom()
    {
        var prg = new byte[0x8000];
        var mapper = new ColorDreamsMapper(prg, EmptyChr);

        mapper.UsesChrRom.Should().BeFalse();
        mapper.WriteChr(0x0100, 0x42);
        mapper.ReadChr(0x0100).Should().Be(0x42);
    }

    // ── BnRom (mapper 34) ───────────────────────────────────────────────────

    [Fact]
    public void BnRom_32KbPrgBankSwitching()
    {
        // 4 x 32KB PRG banks
        var prg = new byte[4 * 0x8000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x8000; i++)
                prg[b * 0x8000 + i] = (byte)b;

        var mapper = new BnRomMapper(prg, EmptyChr);

        // Default: bank 0
        mapper.ReadPrg(0x8000).Should().Be(0);
        mapper.ReadPrg(0xC000).Should().Be(0); // no fixed bank — full 32KB is selected

        // Switch to bank 1
        mapper.WritePrg(0x8000, 1);
        mapper.ReadPrg(0x8000).Should().Be(1);
        mapper.ReadPrg(0xC000).Should().Be(1);

        // Switch to bank 3
        mapper.WritePrg(0x8000, 3);
        mapper.ReadPrg(0x8000).Should().Be(3);
    }

    [Fact]
    public void BnRom_UsesChrRam()
    {
        var prg = new byte[0x8000];
        var mapper = new BnRomMapper(prg, EmptyChr);

        mapper.UsesChrRom.Should().BeFalse();
        mapper.WriteChr(0x0200, 0xAB);
        mapper.ReadChr(0x0200).Should().Be(0xAB);
    }

    // ── GxRom (mapper 66) ───────────────────────────────────────────────────

    [Fact]
    public void GxRom_PrgBankSelect_Bits45()
    {
        // 4 x 32KB PRG banks
        var prg = new byte[4 * 0x8000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x8000; i++)
                prg[b * 0x8000 + i] = (byte)b;

        var chr = new byte[4 * 0x2000]; // need CHR ROM to verify CHR isn't affecting PRG test
        var mapper = new GxRomMapper(prg, chr);

        // Default: bank 0
        mapper.ReadPrg(0x8000).Should().Be(0);

        // bits 4-5 = PRG bank 2 → write 0x20
        mapper.WritePrg(0x8000, 0x20);
        mapper.ReadPrg(0x8000).Should().Be(2);

        // bits 4-5 = PRG bank 3 → write 0x30
        mapper.WritePrg(0x8000, 0x30);
        mapper.ReadPrg(0x8000).Should().Be(3);
    }

    [Fact]
    public void GxRom_ChrBankSelect_Bits01()
    {
        var prg = new byte[0x8000];

        // 4 x 8KB CHR banks
        var chr = new byte[4 * 0x2000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x2000; i++)
                chr[b * 0x2000 + i] = (byte)b;

        var mapper = new GxRomMapper(prg, chr);
        mapper.UsesChrRom.Should().BeTrue();

        // Default: CHR bank 0
        mapper.ReadChr(0x0000).Should().Be(0);

        // bits 0-1 = CHR bank 1 → write 0x01
        mapper.WritePrg(0x8000, 0x01);
        mapper.ReadChr(0x0000).Should().Be(1);

        // bits 0-1 = CHR bank 3, bits 4-5 = PRG bank 1 → write 0x13
        mapper.WritePrg(0x8000, 0x13);
        mapper.ReadChr(0x0000).Should().Be(3);
    }

    [Fact]
    public void GxRom_OppositeBitPositionsFromColorDreams()
    {
        // Verify GxROM and ColorDreams use opposite bit positions:
        // ColorDreams: bits 0-1 = PRG, bits 4-5 = CHR
        // GxROM:       bits 4-5 = PRG, bits 0-1 = CHR
        var prg = new byte[4 * 0x8000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x8000; i++)
                prg[b * 0x8000 + i] = (byte)b;

        var chr = new byte[4 * 0x2000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x2000; i++)
                chr[b * 0x2000 + i] = (byte)(b + 10);

        var gx = new GxRomMapper(prg, chr);
        var cd = new ColorDreamsMapper(prg, chr);

        // Write 0x12: bits 4-5 = 1, bits 0-1 = 2
        gx.WritePrg(0x8000, 0x12);
        cd.WritePrg(0x8000, 0x12);

        gx.ReadPrg(0x8000).Should().Be(1);   // GxROM: PRG = bits 4-5 = 1
        cd.ReadPrg(0x8000).Should().Be(2);   // ColorDreams: PRG = bits 0-1 = 2

        gx.ReadChr(0x0000).Should().Be(12);  // GxROM: CHR = bits 0-1 = 2 → bank 2 → value 12
        cd.ReadChr(0x0000).Should().Be(11);  // ColorDreams: CHR = bits 4-5 = 1 → bank 1 → value 11
    }

    // ── Camerica (mapper 71) ────────────────────────────────────────────────

    [Fact]
    public void Camerica_16KbPrgSwitch_Via_C000()
    {
        // 4 x 16KB PRG banks
        var prg = new byte[4 * 0x4000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x4000; i++)
                prg[b * 0x4000 + i] = (byte)b;

        var mapper = new CamericaMapper(prg, EmptyChr);

        // Default: low bank = 0, high (fixed) bank = 3
        mapper.ReadPrg(0x8000).Should().Be(0);
        mapper.ReadPrg(0xC000).Should().Be(3);

        // Switch low bank to 2 by writing to $C000
        mapper.WritePrg(0xC000, 2);
        mapper.ReadPrg(0x8000).Should().Be(2);
        mapper.ReadPrg(0xC000).Should().Be(3); // fixed — never changes
    }

    [Fact]
    public void Camerica_WriteBelow_C000_IsIgnored()
    {
        var prg = new byte[4 * 0x4000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x4000; i++)
                prg[b * 0x4000 + i] = (byte)b;

        var mapper = new CamericaMapper(prg, EmptyChr);

        // Writing to $8000-$BFFF should NOT switch banks (unlike UxROM)
        mapper.WritePrg(0x8000, 2);
        mapper.ReadPrg(0x8000).Should().Be(0); // still bank 0
    }

    [Fact]
    public void Camerica_LastBankFixed_Regardless_Of_Switches()
    {
        var prg = new byte[4 * 0x4000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x4000; i++)
                prg[b * 0x4000 + i] = (byte)b;

        var mapper = new CamericaMapper(prg, EmptyChr);

        // Switch through all banks — high bank always returns 3
        for (byte b = 0; b < 4; b++)
        {
            mapper.WritePrg(0xC000, b);
            mapper.ReadPrg(0xC000).Should().Be(3, $"high bank should be fixed at 3 after switching to bank {b}");
        }
    }

    [Fact]
    public void Camerica_UsesChrRam()
    {
        var prg = new byte[2 * 0x4000];
        var mapper = new CamericaMapper(prg, EmptyChr);

        mapper.UsesChrRom.Should().BeFalse();
        mapper.WriteChr(0x0400, 0x77);
        mapper.ReadChr(0x0400).Should().Be(0x77);
    }

    // ── MapperFactory ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(11, typeof(ColorDreamsMapper))]
    [InlineData(34, typeof(BnRomMapper))]
    [InlineData(66, typeof(GxRomMapper))]
    [InlineData(71, typeof(CamericaMapper))]
    public void MapperFactory_CreatesCorrectType(int mapperNumber, Type expectedType)
    {
        // All tier-2 mappers need at least 32KB PRG (two 16KB banks for Camerica)
        var prg = new byte[0x8000];
        var mapper = MapperFactory.Create(mapperNumber, prg, EmptyChr);
        mapper.Should().BeOfType(expectedType);
    }
}
