using NesEmulator.Memory.Mapper;
using FluentAssertions;

namespace NesEmulator.Tests.Memory;

public class NromMapperTests
{
    [Fact]
    public void ReadPrg_32KB_DirectMapping()
    {
        var prg = new byte[0x8000]; // 32KB
        prg[0] = 0xAA;           // $8000
        prg[0x3FFF] = 0xBB;      // $BFFF
        prg[0x4000] = 0xCC;      // $C000
        prg[0x7FFF] = 0xDD;      // $FFFF

        var mapper = new NromMapper(prg, Array.Empty<byte>());

        mapper.ReadPrg(0x8000).Should().Be(0xAA);
        mapper.ReadPrg(0xBFFF).Should().Be(0xBB);
        mapper.ReadPrg(0xC000).Should().Be(0xCC);
        mapper.ReadPrg(0xFFFF).Should().Be(0xDD);
    }

    [Fact]
    public void ReadPrg_16KB_MirrorsToUpperHalf()
    {
        var prg = new byte[0x4000]; // 16KB
        prg[0] = 0x11;            // $8000 and $C000
        prg[0x3FFF] = 0x22;       // $BFFF and $FFFF

        var mapper = new NromMapper(prg, Array.Empty<byte>());

        mapper.ReadPrg(0x8000).Should().Be(0x11);
        mapper.ReadPrg(0xC000).Should().Be(0x11); // mirrored
        mapper.ReadPrg(0xBFFF).Should().Be(0x22);
        mapper.ReadPrg(0xFFFF).Should().Be(0x22); // mirrored
    }

    [Fact]
    public void WritePrg_IsNoOp()
    {
        var prg = new byte[0x4000];
        prg[0] = 0x42;
        var mapper = new NromMapper(prg, Array.Empty<byte>());

        mapper.WritePrg(0x8000, 0xFF); // should do nothing

        mapper.ReadPrg(0x8000).Should().Be(0x42);
    }

    [Fact]
    public void ChrRom_ReadOnly()
    {
        var chr = new byte[0x2000]; // 8KB CHR ROM
        chr[0] = 0xAB;
        chr[0x1FFF] = 0xCD;

        var mapper = new NromMapper(new byte[0x4000], chr);

        mapper.ReadChr(0x0000).Should().Be(0xAB);
        mapper.ReadChr(0x1FFF).Should().Be(0xCD);
        mapper.UsesChrRom.Should().BeTrue();

        // Write should be ignored (CHR ROM)
        mapper.WriteChr(0x0000, 0xFF);
        mapper.ReadChr(0x0000).Should().Be(0xAB);
    }

    [Fact]
    public void ChrRam_WhenNoChrRom()
    {
        var mapper = new NromMapper(new byte[0x4000], Array.Empty<byte>());

        mapper.UsesChrRom.Should().BeFalse();

        mapper.WriteChr(0x100, 0x42);
        mapper.ReadChr(0x100).Should().Be(0x42);
    }
}
