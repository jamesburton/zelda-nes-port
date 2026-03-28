// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/BreakpointTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class BreakpointTests
{
    private readonly byte[] _ram = new byte[65536];
    private readonly Cpu6502 _cpu;

    public BreakpointTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
        _cpu.Breakpoints = new Breakpoints();
    }

    [Fact]
    public void Breakpoint_StopsExecutionAtTargetPC()
    {
        // LDA #$01 at 0x0000, LDA #$02 at 0x0002
        _ram[0x0000] = 0xA9; _ram[0x0001] = 0x01; // LDA #$01
        _ram[0x0002] = 0xA9; _ram[0x0003] = 0x02; // LDA #$02

        _cpu.PC = 0x0000;
        _cpu.Breakpoints!.AddPC(0x0002);

        // First step executes LDA #$01
        _cpu.Step();
        _cpu.BreakpointHit.Should().BeFalse();
        _cpu.A.Should().Be(0x01);

        // Second step hits the breakpoint — does not execute
        _cpu.Step();
        _cpu.BreakpointHit.Should().BeTrue();
        _cpu.A.Should().Be(0x01); // unchanged
        _cpu.PC.Should().Be(0x0002); // PC not advanced
    }

    [Fact]
    public void Breakpoint_ContinuesAfterRemoval()
    {
        _ram[0x0000] = 0xA9; _ram[0x0001] = 0x42; // LDA #$42

        _cpu.PC = 0x0000;
        _cpu.Breakpoints!.AddPC(0x0000);

        _cpu.Step();
        _cpu.BreakpointHit.Should().BeTrue();
        _cpu.A.Should().Be(0x00);

        // Remove breakpoint and step again — should execute
        _cpu.Breakpoints.RemovePC(0x0000);
        _cpu.Step();
        _cpu.BreakpointHit.Should().BeFalse();
        _cpu.A.Should().Be(0x42);
    }

    [Fact]
    public void Breakpoints_ShouldBreak_ReturnsFalseWhenEmpty()
    {
        _cpu.Breakpoints!.ShouldBreak(0x1234).Should().BeFalse();
    }

    [Fact]
    public void Breakpoints_PCBreakpoints_ReflectsAddedAddresses()
    {
        _cpu.Breakpoints!.AddPC(0x0100);
        _cpu.Breakpoints.AddPC(0x0200);
        _cpu.Breakpoints.PCBreakpoints.Should().Contain(0x0100);
        _cpu.Breakpoints.PCBreakpoints.Should().Contain(0x0200);
        _cpu.Breakpoints.PCBreakpoints.Should().HaveCount(2);
    }

    [Fact]
    public void Breakpoints_ClearAll_RemovesAllBreakpoints()
    {
        _cpu.Breakpoints!.AddPC(0x0100);
        _cpu.Breakpoints.AddPC(0x0200);
        _cpu.Breakpoints.ClearAll();
        _cpu.Breakpoints.PCBreakpoints.Should().BeEmpty();
    }
}
