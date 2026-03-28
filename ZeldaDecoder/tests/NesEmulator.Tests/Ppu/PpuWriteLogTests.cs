// ZeldaDecoder/tests/NesEmulator.Tests/Ppu/PpuWriteLogTests.cs
using NesEmulator.Ppu;
using FluentAssertions;

namespace NesEmulator.Tests.Ppu;

public class PpuWriteLogTests
{
    private static Ppu2C02 MakePpu()
    {
        var ppu = new Ppu2C02();
        ppu.WriteLog = new PpuWriteLog { Enabled = true };
        return ppu;
    }

    [Fact]
    public void VramWrite_Via2006_2007_IsLogged()
    {
        var ppu = MakePpu();

        ppu.WriteRegister(0x2006, 0x20); // high byte → addr $2000
        ppu.WriteRegister(0x2006, 0x00); // low byte
        ppu.WriteRegister(0x2007, 0xAB);

        var writes = ppu.WriteLog!.OfType(PpuWriteLog.WriteType.VramData).ToList();
        writes.Should().HaveCount(1);
        writes[0].PpuAddress.Should().Be(0x2000);
        writes[0].Value.Should().Be(0xAB);
    }

    [Fact]
    public void PaletteWrite_IsLoggedAsPaletteData()
    {
        var ppu = MakePpu();

        ppu.WriteRegister(0x2006, 0x3F);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0x0F);

        var vramWrites = ppu.WriteLog!.OfType(PpuWriteLog.WriteType.VramData).ToList();
        var paletteWrites = ppu.WriteLog!.OfType(PpuWriteLog.WriteType.PaletteData).ToList();

        vramWrites.Should().BeEmpty();
        paletteWrites.Should().HaveCount(1);
        paletteWrites[0].Value.Should().Be(0x0F);
    }

    [Fact]
    public void OamData_Write_IsLogged()
    {
        var ppu = MakePpu();

        ppu.WriteRegister(0x2003, 0x05); // OAMADDR = 5
        ppu.WriteRegister(0x2004, 0x42); // OAMDATA

        var oamWrites = ppu.WriteLog!.OfType(PpuWriteLog.WriteType.OamData).ToList();
        oamWrites.Should().HaveCount(1);
        oamWrites[0].PpuAddress.Should().Be(0x05);
        oamWrites[0].Value.Should().Be(0x42);
    }

    [Fact]
    public void OamDma_LogsAll256Bytes()
    {
        var ppu = MakePpu();

        var page = new byte[256];
        for (int i = 0; i < 256; i++) page[i] = (byte)(i ^ 0x55);
        ppu.OamDma(page, 0x0200);

        var dmaWrites = ppu.WriteLog!.OfType(PpuWriteLog.WriteType.OamDma).ToList();
        dmaWrites.Should().HaveCount(256);
        dmaWrites[0].PpuAddress.Should().Be(0x00);
        dmaWrites[0].Value.Should().Be(0x55);
        dmaWrites[0].SourceCpuAddress.Should().Be(0x0200);
        dmaWrites[255].PpuAddress.Should().Be(0xFF);
        dmaWrites[255].SourceCpuAddress.Should().Be(0x02FF);
    }

    [Fact]
    public void RegisterWrites_2000_2001_AreLogged()
    {
        var ppu = MakePpu();

        ppu.WriteRegister(0x2000, 0x90); // PPUCTRL
        ppu.WriteRegister(0x2001, 0x1E); // PPUMASK

        var regWrites = ppu.WriteLog!.OfType(PpuWriteLog.WriteType.Register).ToList();
        regWrites.Should().HaveCount(2);
        regWrites[0].PpuAddress.Should().Be(0x2000);
        regWrites[0].Value.Should().Be(0x90);
        regWrites[1].PpuAddress.Should().Be(0x2001);
        regWrites[1].Value.Should().Be(0x1E);
    }

    [Fact]
    public void FinalState_ReturnsLastWriteWins()
    {
        var ppu = MakePpu();

        // Write to $2000 twice
        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0xAA);

        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0xBB); // overwrites $2000

        var state = ppu.WriteLog!.FinalState(0x2000, 0x2001);
        state.Should().ContainKey(0x2000);
        state[0x2000].Should().Be(0xBB);
    }

    [Fact]
    public void Summarize_GroupsContiguousAddresses()
    {
        var ppu = MakePpu();

        // Write to $2000, $2001, $2002 (contiguous), then $2010 (separate)
        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0x01);
        ppu.WriteRegister(0x2007, 0x02);
        ppu.WriteRegister(0x2007, 0x03);

        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x10);
        ppu.WriteRegister(0x2007, 0x04);

        var regions = ppu.WriteLog!.Summarize();
        regions.Should().HaveCount(2);
        regions[0].Start.Should().Be(0x2000);
        regions[0].End.Should().Be(0x2002);
        regions[0].Count.Should().Be(3);
        regions[1].Start.Should().Be(0x2010);
        regions[1].End.Should().Be(0x2010);
        regions[1].Count.Should().Be(1);
    }

    [Fact]
    public void WhenDisabled_NothingIsLogged()
    {
        var ppu = new Ppu2C02();
        ppu.WriteLog = new PpuWriteLog { Enabled = false };

        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0xAB);

        ppu.WriteLog.Writes.Should().BeEmpty();
    }

    [Fact]
    public void Clear_RemovesAllWrites()
    {
        var ppu = MakePpu();

        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0xAB);

        ppu.WriteLog!.Clear();

        ppu.WriteLog.Writes.Should().BeEmpty();
    }

    [Fact]
    public void InRange_FiltersCorrectly()
    {
        var ppu = MakePpu();

        // Write to $2000
        ppu.WriteRegister(0x2006, 0x20);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0x11);

        // Write to $2100
        ppu.WriteRegister(0x2006, 0x21);
        ppu.WriteRegister(0x2006, 0x00);
        ppu.WriteRegister(0x2007, 0x22);

        var inRange = ppu.WriteLog!.InRange(0x2000, 0x20FF).ToList();
        inRange.Should().HaveCount(1);
        inRange[0].PpuAddress.Should().Be(0x2000);
    }
}
