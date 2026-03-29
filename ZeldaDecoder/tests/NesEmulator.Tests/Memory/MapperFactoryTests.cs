using NesEmulator.Memory.Mapper;
using FluentAssertions;

namespace NesEmulator.Tests.Memory;

public class MapperFactoryTests
{
    private static readonly byte[] MinPrg = new byte[0x4000]; // 16KB minimum PRG
    private static readonly byte[] EmptyChr = Array.Empty<byte>();
    private static readonly byte[] SomeChr = new byte[0x2000]; // 8KB CHR

    [Theory]
    [InlineData(0, typeof(NromMapper))]
    [InlineData(1, typeof(Mmc1Mapper))]
    [InlineData(2, typeof(UxRomMapper))]
    [InlineData(3, typeof(CnRomMapper))]
    [InlineData(4, typeof(Mmc3Mapper))]
    [InlineData(7, typeof(AxRomMapper))]
    public void Create_ReturnsCorrectMapperType(int mapperNumber, Type expectedType)
    {
        var chr = mapperNumber == 3 ? SomeChr : EmptyChr;
        var mapper = MapperFactory.Create(mapperNumber, MinPrg, chr);
        mapper.Should().BeOfType(expectedType);
    }

    [Fact]
    public void Create_UnsupportedMapper_Throws()
    {
        var act = () => MapperFactory.Create(99, MinPrg, EmptyChr);
        act.Should().Throw<NotSupportedException>().WithMessage("*99*");
    }

    [Fact]
    public void UxRom_BankSwitching()
    {
        // 4 banks of 16KB
        var prg = new byte[0x10000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x4000; i++)
                prg[b * 0x4000 + i] = (byte)b;

        var mapper = new UxRomMapper(prg, EmptyChr);

        // Default: bank 0 at $8000, last bank (3) at $C000
        mapper.ReadPrg(0x8000).Should().Be(0);
        mapper.ReadPrg(0xC000).Should().Be(3);

        // Switch to bank 2
        mapper.WritePrg(0x8000, 2);
        mapper.ReadPrg(0x8000).Should().Be(2);
        mapper.ReadPrg(0xC000).Should().Be(3); // fixed
    }

    [Fact]
    public void CnRom_ChrBankSwitching()
    {
        var prg = new byte[0x4000];
        var chr = new byte[0x8000]; // 4 x 8KB CHR banks
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x2000; i++)
                chr[b * 0x2000 + i] = (byte)b;

        var mapper = new CnRomMapper(prg, chr);

        // Default: bank 0
        mapper.ReadChr(0x0000).Should().Be(0);

        // Switch to bank 2
        mapper.WritePrg(0x8000, 2);
        mapper.ReadChr(0x0000).Should().Be(2);
    }

    [Fact]
    public void AxRom_32KBankSwitching()
    {
        // 4 banks of 32KB
        var prg = new byte[0x20000];
        for (int b = 0; b < 4; b++)
            for (int i = 0; i < 0x8000; i++)
                prg[b * 0x8000 + i] = (byte)b;

        var mapper = new AxRomMapper(prg, EmptyChr);

        // Default: bank 0
        mapper.ReadPrg(0x8000).Should().Be(0);
        mapper.ReadPrg(0xC000).Should().Be(0);

        // Switch to bank 3 with nametable 1
        mapper.WritePrg(0x8000, 0x13); // bits 0-2 = 3, bit 4 = 1
        mapper.ReadPrg(0x8000).Should().Be(3);
        mapper.ReadPrg(0xC000).Should().Be(3);
        ((AxRomMapper)mapper).NametableSelect.Should().Be(1);
    }
}
