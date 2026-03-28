// ZeldaDecoder/tests/NesEmulator.Tests/Ppu/PpuRegisterTests.cs
using NesEmulator.Ppu;
using FluentAssertions;

namespace NesEmulator.Tests.Ppu;

public class PpuRegisterTests
{
    private readonly Ppu2C02 _ppu = new();

    [Fact]
    public void Write2006_ThenWrite2007_WritesToVram()
    {
        // Set VRAM address to $2000 via two writes to $2006
        _ppu.WriteRegister(0x2006, 0x20); // high byte
        _ppu.WriteRegister(0x2006, 0x00); // low byte

        // Write to $2007 — should write to VRAM[$2000]
        _ppu.WriteRegister(0x2007, 0xAB);

        _ppu.Vram[0x2000].Should().Be(0xAB);
    }

    [Fact]
    public void Write2007_AutoIncrements_VramAddress()
    {
        // Default increment is +1 (PPUCTRL bit 2 = 0)
        _ppu.WriteRegister(0x2006, 0x20);
        _ppu.WriteRegister(0x2006, 0x00);

        _ppu.WriteRegister(0x2007, 0x11);
        _ppu.WriteRegister(0x2007, 0x22);
        _ppu.WriteRegister(0x2007, 0x33);

        _ppu.Vram[0x2000].Should().Be(0x11);
        _ppu.Vram[0x2001].Should().Be(0x22);
        _ppu.Vram[0x2002].Should().Be(0x33);
    }

    [Fact]
    public void Write2007_Increment32_WhenCtrlBit2Set()
    {
        // Set PPUCTRL bit 2 to enable +32 increment
        _ppu.WriteRegister(0x2000, 0x04);

        _ppu.WriteRegister(0x2006, 0x20);
        _ppu.WriteRegister(0x2006, 0x00);

        _ppu.WriteRegister(0x2007, 0xAA);
        _ppu.WriteRegister(0x2007, 0xBB);

        _ppu.Vram[0x2000].Should().Be(0xAA);
        _ppu.Vram[0x2020].Should().Be(0xBB); // +32 from $2000
    }

    [Fact]
    public void WritePaletteViaVram_StoresInPaletteArea()
    {
        // Write to palette address $3F00
        _ppu.WriteRegister(0x2006, 0x3F);
        _ppu.WriteRegister(0x2006, 0x00);
        _ppu.WriteRegister(0x2007, 0x0F);

        _ppu.Vram[0x3F00].Should().Be(0x0F);
    }

    [Fact]
    public void OamDma_CopiesAllBytes()
    {
        var page = new byte[256];
        for (int i = 0; i < 256; i++) page[i] = (byte)i;

        _ppu.OamDma(page);

        for (int i = 0; i < 256; i++)
            _ppu.Oam[i].Should().Be((byte)i);
    }

    [Fact]
    public void ReadStatus_ClearsVblankFlag()
    {
        // Manually set vblank flag in Status
        _ppu.Status = 0x80;

        byte status = _ppu.ReadRegister(0x2002);

        // Returned value should have vblank bit set
        (status & 0x80).Should().NotBe(0);
        // After read, Status vblank bit should be cleared
        (_ppu.Status & 0x80).Should().Be(0);
    }

    [Fact]
    public void ReadStatus_ResetsWriteToggle()
    {
        // Write one byte to $2006 to set toggle to true
        _ppu.WriteRegister(0x2006, 0x20);

        // Read status resets write toggle
        _ppu.ReadRegister(0x2002);

        // Next $2006 write should be treated as the high byte again
        // Write $2006 twice: $21, $00 → address $2100
        _ppu.WriteRegister(0x2006, 0x21);
        _ppu.WriteRegister(0x2006, 0x00);
        _ppu.WriteRegister(0x2007, 0x55);

        _ppu.Vram[0x2100].Should().Be(0x55);
    }

    [Fact]
    public void Tick_SetsVblankAndNmi_AtScanline241()
    {
        _ppu.WriteRegister(0x2000, 0x80); // enable NMI on vblank

        // Advance to scanline 241, cycle 1
        _ppu.Scanline = 240;
        _ppu.Cycle = 340;
        _ppu.Tick(); // cycle 341 → wraps: cycle=0, scanline=241
        _ppu.Tick(); // cycle 1

        (_ppu.Status & 0x80).Should().NotBe(0); // vblank set
        _ppu.NmiOccurred.Should().BeTrue();
    }
}
