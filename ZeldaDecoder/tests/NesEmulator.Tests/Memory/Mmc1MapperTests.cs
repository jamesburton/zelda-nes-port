// ZeldaDecoder/tests/NesEmulator.Tests/Memory/Mmc1MapperTests.cs
using NesEmulator.Memory.Mapper;
using FluentAssertions;

namespace NesEmulator.Tests.Memory;

public class Mmc1MapperTests
{
    private static byte[] MakePrgRom(int bankCount)
    {
        var rom = new byte[bankCount * 0x4000];
        // Fill each bank with its bank index so we can identify which bank is mapped
        for (int b = 0; b < bankCount; b++)
            for (int i = 0; i < 0x4000; i++)
                rom[b * 0x4000 + i] = (byte)b;
        return rom;
    }

    private static void WriteSerial(Mmc1Mapper mapper, ushort addr, byte value)
    {
        // Write 5 bits serially; value is the 5-bit register value to load
        for (int i = 0; i < 5; i++)
        {
            byte bit = (byte)((value >> i) & 1);
            mapper.WriteSerial(addr, bit);
        }
    }

    [Fact]
    public void DefaultState_Mode3_LastBankFixedAtC000()
    {
        // Default control = 0x0C = PRG mode 3: fix last bank at $C000, switchable at $8000
        var mapper = new Mmc1Mapper(MakePrgRom(8));

        // Last bank (7) should be at $C000
        byte val = mapper.ReadPrg(0xC000);
        val.Should().Be(7);
    }

    [Fact]
    public void SerialReset_ResetsShiftRegister()
    {
        var mapper = new Mmc1Mapper(MakePrgRom(4));

        // Write 3 bits then reset with bit 7 set
        mapper.WriteSerial(0x8000, 1);
        mapper.WriteSerial(0x8000, 0);
        mapper.WriteSerial(0x8000, 1);
        // Reset
        mapper.WriteSerial(0x8000, 0x80);

        // After reset, control should have bits 2-3 set (0x0C) → PRG mode 3
        // Verify by checking that last bank is still at $C000
        byte val = mapper.ReadPrg(0xC000);
        val.Should().Be(3); // last bank of 4-bank ROM
    }

    [Fact]
    public void PrgMode3_SwitchableAt8000_BankSelect()
    {
        // PRG mode 3: switchable at $8000, fix last at $C000
        // Default control is already 0x0C (mode 3)
        var mapper = new Mmc1Mapper(MakePrgRom(8));

        // Switch bank at $8000 to bank 2 by writing to register 3 (addr $E000)
        WriteSerial(mapper, 0xE000, 2);

        // $8000 should now read from bank 2
        mapper.ReadPrg(0x8000).Should().Be(2);
        // $C000 should still be last bank (7)
        mapper.ReadPrg(0xC000).Should().Be(7);
    }

    [Fact]
    public void PrgMode2_FixFirstAt8000_SwitchableAtC000()
    {
        var mapper = new Mmc1Mapper(MakePrgRom(8));

        // Set control to PRG mode 2 (bits 3:2 = 10 = 0x08), keeping other bits
        // control register = reg 0, addr $8000
        // We need bits 3:2 = 10, so control value = 0x08 (mode 2)
        WriteSerial(mapper, 0x8000, 0x08);

        // $8000 should be fixed to bank 0
        mapper.ReadPrg(0x8000).Should().Be(0);

        // Switch $C000 to bank 3 via register 3
        WriteSerial(mapper, 0xE000, 3);
        mapper.ReadPrg(0xC000).Should().Be(3);
    }

    [Fact]
    public void PrgMode01_32KbSwitch_EvenOddBankPair()
    {
        var mapper = new Mmc1Mapper(MakePrgRom(8));

        // Set control to PRG mode 0 (bits 3:2 = 00), control value = 0x00
        WriteSerial(mapper, 0x8000, 0x00);

        // Set PRG bank to 4 (even); this selects banks 4 and 5 as a pair
        WriteSerial(mapper, 0xE000, 4);

        mapper.ReadPrg(0x8000).Should().Be(4); // even bank
        mapper.ReadPrg(0xC000).Should().Be(5); // odd bank
    }
}
