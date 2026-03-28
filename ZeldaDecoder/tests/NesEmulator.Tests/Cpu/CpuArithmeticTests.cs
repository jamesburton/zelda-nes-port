// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuArithmeticTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class CpuArithmeticTests
{
    private readonly byte[] _ram = new byte[65536];
    private Cpu6502 _cpu;

    public CpuArithmeticTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
    }

    [Fact]
    public void ADC_Immediate_AddsWithCarry()
    {
        _cpu.A = 0x10;
        _cpu.P |= StatusFlags.Carry;
        _ram[0x0000] = 0x69; // ADC #$05
        _ram[0x0001] = 0x05;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x16); // 0x10 + 0x05 + 1
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeFalse();
    }

    [Fact]
    public void ADC_SetsCarryOnOverflow()
    {
        _cpu.A = 0xFF;
        _ram[0x0000] = 0x69; // ADC #$01
        _ram[0x0001] = 0x01;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeTrue();
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void SBC_Immediate_SubtractsWithBorrow()
    {
        _cpu.A = 0x10;
        _cpu.P |= StatusFlags.Carry; // carry set = no borrow
        _ram[0x0000] = 0xE9; // SBC #$05
        _ram[0x0001] = 0x05;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x0B);
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeTrue();
    }

    [Fact]
    public void CMP_SetsZeroAndCarryWhenEqual()
    {
        _cpu.A = 0x42;
        _ram[0x0000] = 0xC9; // CMP #$42
        _ram[0x0001] = 0x42;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeTrue();
        _cpu.P.HasFlag(StatusFlags.Negative).Should().BeFalse();
    }

    [Fact]
    public void INX_WrapsAndSetsFlags()
    {
        _cpu.X = 0xFF;
        _ram[0x0000] = 0xE8; // INX
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.X.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void DEY_DecrementsY()
    {
        _cpu.Y = 0x01;
        _ram[0x0000] = 0x88; // DEY
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.Y.Should().Be(0x00);
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }

    [Fact]
    public void INC_ZeroPage_IncrementsMemory()
    {
        _ram[0x10] = 0x05;
        _ram[0x0000] = 0xE6; // INC $10
        _ram[0x0001] = 0x10;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _ram[0x10].Should().Be(0x06);
    }
}
