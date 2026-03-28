// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuLogicTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class CpuLogicTests
{
    private readonly byte[] _ram = new byte[65536];
    private Cpu6502 _cpu;

    public CpuLogicTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
    }

    [Fact]
    public void AND_Immediate_MasksAccumulator()
    {
        _cpu.A = 0xFF;
        _ram[0x0000] = 0x29; // AND #$0F
        _ram[0x0001] = 0x0F;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x0F);
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeFalse();
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeFalse();
    }

    [Fact]
    public void ORA_Immediate_SetsAccumulator()
    {
        _cpu.A = 0x0F;
        _ram[0x0000] = 0x09; // ORA #$F0
        _ram[0x0001] = 0xF0;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0xFF);
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeTrue();
    }

    [Fact]
    public void EOR_Immediate_TogglesAccumulator()
    {
        _cpu.A = 0xFF;
        _ram[0x0000] = 0x49; // EOR #$FF
        _ram[0x0001] = 0xFF;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void ASL_Accumulator_ShiftsLeftAndSetsCarry()
    {
        _cpu.A = 0x80;
        _ram[0x0000] = 0x0A; // ASL A
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeTrue();
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void LSR_Accumulator_ShiftsRightAndSetsCarry()
    {
        _cpu.A = 0x01;
        _ram[0x0000] = 0x4A; // LSR A
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeTrue();
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void ROL_Accumulator_RotatesCarryIn()
    {
        _cpu.A = 0x40;
        _cpu.P |= StatusFlags.Carry;
        _ram[0x0000] = 0x2A; // ROL A
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x81); // 0x40 << 1 | 1
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeFalse();
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeTrue();
    }

    [Fact]
    public void BIT_ZeroPage_SetsFlags()
    {
        _cpu.A = 0x0F;
        _ram[0x10] = 0xC0; // bit 7 and 6 set
        _ram[0x0000] = 0x24; // BIT $10
        _ram[0x0001] = 0x10;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();    // A & mem == 0
        _cpu.P.HasFlag(StatusFlags.Overflow).Should().BeTrue(); // bit 6 of mem
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeTrue(); // bit 7 of mem
    }
}
