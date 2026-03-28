// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuBranchTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class CpuBranchTests
{
    private readonly byte[] _ram = new byte[65536];
    private Cpu6502 _cpu;

    public CpuBranchTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
    }

    [Fact]
    public void BEQ_Taken_WhenZeroFlagSet()
    {
        _cpu.P |= StatusFlags.Zero;
        _ram[0x0000] = 0xF0; // BEQ +$04
        _ram[0x0001] = 0x04;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.PC.Should().Be(0x0006); // 0x0002 + 0x04
    }

    [Fact]
    public void BEQ_NotTaken_WhenZeroFlagClear()
    {
        _cpu.P &= ~StatusFlags.Zero;
        _ram[0x0000] = 0xF0; // BEQ +$04
        _ram[0x0001] = 0x04;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.PC.Should().Be(0x0002); // no branch
    }

    [Fact]
    public void BNE_Taken_WhenZeroFlagClear()
    {
        _cpu.P &= ~StatusFlags.Zero;
        _ram[0x0000] = 0xD0; // BNE +$03
        _ram[0x0001] = 0x03;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.PC.Should().Be(0x0005);
    }

    [Fact]
    public void BCC_Taken_WhenCarryClear()
    {
        _cpu.P &= ~StatusFlags.Carry;
        _ram[0x0000] = 0x90; // BCC +$02
        _ram[0x0001] = 0x02;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.PC.Should().Be(0x0004);
    }

    [Fact]
    public void Branch_Backward_NegativeOffset()
    {
        _cpu.P |= StatusFlags.Zero;
        _ram[0x0010] = 0xF0; // BEQ -$06
        _ram[0x0011] = unchecked((byte)-6);
        _cpu.PC = 0x0010;
        _cpu.Step();
        _cpu.PC.Should().Be(0x000C); // 0x0012 - 6
    }

    [Fact]
    public void JMP_Absolute_SetsPC()
    {
        _ram[0x0000] = 0x4C; // JMP $1234
        _ram[0x0001] = 0x34;
        _ram[0x0002] = 0x12;
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.PC.Should().Be(0x1234);
    }
}
