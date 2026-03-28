// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuLoadStoreTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class CpuLoadStoreTests
{
    private readonly byte[] _ram = new byte[65536];
    private Cpu6502 _cpu;

    public CpuLoadStoreTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
    }

    [Fact]
    public void LDA_Immediate_LoadsValue()
    {
        _ram[0x0000] = 0xA9; // LDA #$42
        _ram[0x0001] = 0x42;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x42);
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeFalse();
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeFalse();
    }

    [Fact]
    public void LDA_Immediate_Zero_SetsZeroFlag()
    {
        _ram[0x0000] = 0xA9;
        _ram[0x0001] = 0x00;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void LDA_Immediate_Negative_SetsNegativeFlag()
    {
        _ram[0x0000] = 0xA9;
        _ram[0x0001] = 0x80;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x80);
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeTrue();
    }

    [Fact]
    public void STA_ZeroPage_StoresAccumulator()
    {
        _cpu.A = 0x55;
        _ram[0x0000] = 0x85; // STA $10
        _ram[0x0001] = 0x10;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _ram[0x10].Should().Be(0x55);
    }

    [Fact]
    public void LDA_ZeroPage_LoadsFromMemory()
    {
        _ram[0x10] = 0x77;
        _ram[0x0000] = 0xA5; // LDA $10
        _ram[0x0001] = 0x10;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x77);
    }

    [Fact]
    public void LDA_IndirectY_LoadsCorrectAddress()
    {
        _ram[0x02] = 0x00; // pointer at $02:$03 = $8000
        _ram[0x03] = 0x80;
        _ram[0x8005] = 0xAB;
        _cpu.Y = 0x05;
        _ram[0x0000] = 0xB1; // LDA ($02),Y
        _ram[0x0001] = 0x02;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0xAB);
    }

    [Fact]
    public void LDX_Immediate_LoadsValue()
    {
        _ram[0x0000] = 0xA2; // LDX #$10
        _ram[0x0001] = 0x10;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.X.Should().Be(0x10);
    }

    [Fact]
    public void Transfer_TAX_CopiesAToX()
    {
        _cpu.A = 0x33;
        _ram[0x0000] = 0xAA; // TAX
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.X.Should().Be(0x33);
    }
}
