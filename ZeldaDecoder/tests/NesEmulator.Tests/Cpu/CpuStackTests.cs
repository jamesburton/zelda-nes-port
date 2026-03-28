// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuStackTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class CpuStackTests
{
    private readonly byte[] _ram = new byte[65536];
    private Cpu6502 _cpu;

    public CpuStackTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
    }

    [Fact]
    public void PHA_PushesAccumulatorToStack()
    {
        _cpu.A = 0xAB;
        _cpu.SP = 0xFF;
        _ram[0x0000] = 0x48; // PHA
        _cpu.PC = 0x0000;
        _cpu.Step();
        _ram[0x01FF].Should().Be(0xAB);
        _cpu.SP.Should().Be(0xFE);
    }

    [Fact]
    public void PLA_PullsFromStackToAccumulator()
    {
        _cpu.SP = 0xFE;
        _ram[0x01FF] = 0x77;
        _ram[0x0000] = 0x68; // PLA
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.A.Should().Be(0x77);
        _cpu.SP.Should().Be(0xFF);
    }

    [Fact]
    public void JSR_PushesReturnAddressAndJumps()
    {
        _cpu.SP = 0xFF;
        _ram[0x0300] = 0x20; // JSR $1000
        _ram[0x0301] = 0x00;
        _ram[0x0302] = 0x10;
        _cpu.PC = 0x0300;
        _cpu.Step();
        _cpu.PC.Should().Be(0x1000);
        // return address pushed is $0302 (PC-1 after reading 2-byte operand)
        _ram[0x01FF].Should().Be(0x03); // high byte
        _ram[0x01FE].Should().Be(0x02); // low byte
        _cpu.SP.Should().Be(0xFD);
    }

    [Fact]
    public void RTS_PullsReturnAddressAndJumps()
    {
        _cpu.SP = 0xFD;
        _ram[0x01FE] = 0x02; // low byte of return address
        _ram[0x01FF] = 0x03; // high byte of return address
        _ram[0x0000] = 0x60; // RTS
        _cpu.PC = 0x0000;
        _cpu.Step();
        _cpu.PC.Should().Be(0x0303); // pulled $0302 + 1
        _cpu.SP.Should().Be(0xFF);
    }

    [Fact]
    public void PHP_PLP_RoundTrip()
    {
        _cpu.SP = 0xFF;
        _cpu.P = StatusFlags.Carry | StatusFlags.Zero | StatusFlags.Unused;
        _ram[0x0000] = 0x08; // PHP
        _ram[0x0001] = 0x28; // PLP
        _cpu.PC = 0x0000;
        _cpu.Step(); // PHP
        _cpu.P = StatusFlags.Unused; // clear flags
        _cpu.Step(); // PLP
        _cpu.P.HasFlag(StatusFlags.Carry).Should().BeTrue();
        _cpu.P.HasFlag(StatusFlags.Zero).Should().BeTrue();
    }
}
