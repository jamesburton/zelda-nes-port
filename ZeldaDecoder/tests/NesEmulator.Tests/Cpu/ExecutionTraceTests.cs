// ZeldaDecoder/tests/NesEmulator.Tests/Cpu/ExecutionTraceTests.cs
using NesEmulator.Cpu;
using FluentAssertions;

namespace NesEmulator.Tests.Cpu;

public class ExecutionTraceTests
{
    private readonly byte[] _ram = new byte[65536];
    private readonly Cpu6502 _cpu;
    private readonly ExecutionTrace _trace;

    public ExecutionTraceTests()
    {
        _cpu = new Cpu6502(addr => _ram[addr], (addr, val) => _ram[addr] = val);
        _trace = new ExecutionTrace();
        _cpu.Trace = _trace;
        _cpu.PC = 0x0200;
    }

    [Fact]
    public void WhenEnabled_RecordsEntryPerStep()
    {
        // LDA #$01, LDA #$02
        _ram[0x0200] = 0xA9; _ram[0x0201] = 0x01;
        _ram[0x0202] = 0xA9; _ram[0x0203] = 0x02;

        _trace.Enabled = true;
        _cpu.Step();
        _cpu.Step();

        _trace.Entries.Should().HaveCount(2);
        _trace.Entries[0].PC.Should().Be(0x0200);
        _trace.Entries[0].Opcode.Should().Be(0xA9);
        _trace.Entries[0].Operand1.Should().Be(0x01);
        _trace.Entries[0].Operand2.Should().BeNull();
        _trace.Entries[1].PC.Should().Be(0x0202);
        _trace.Entries[1].Operand1.Should().Be(0x02);
    }

    [Fact]
    public void WhenDisabled_RecordsNothing()
    {
        _ram[0x0200] = 0xA9; _ram[0x0201] = 0x42;

        _trace.Enabled = false;
        _cpu.Step();

        _trace.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Enabling_AfterDisabled_RecordsFromThatPoint()
    {
        _ram[0x0200] = 0xA9; _ram[0x0201] = 0x01; // LDA #$01 (not traced)
        _ram[0x0202] = 0xA9; _ram[0x0203] = 0x02; // LDA #$02 (traced)

        _trace.Enabled = false;
        _cpu.Step();
        _trace.Enabled = true;
        _cpu.Step();

        _trace.Entries.Should().HaveCount(1);
        _trace.Entries[0].PC.Should().Be(0x0202);
    }

    [Fact]
    public void ThreeByte_Instruction_CapturesBothOperands()
    {
        // LDA $1234 (absolute) = AD 34 12
        _ram[0x0200] = 0xAD; _ram[0x0201] = 0x34; _ram[0x0202] = 0x12;
        _ram[0x1234] = 0x55;

        _trace.Enabled = true;
        _cpu.Step();

        _trace.Entries[0].Operand1.Should().Be(0x34);
        _trace.Entries[0].Operand2.Should().Be(0x12);
    }

    [Fact]
    public void ImpliedInstruction_HasNoOperands()
    {
        // NOP = EA
        _ram[0x0200] = 0xEA;

        _trace.Enabled = true;
        _cpu.Step();

        _trace.Entries[0].Operand1.Should().BeNull();
        _trace.Entries[0].Operand2.Should().BeNull();
    }

    [Fact]
    public void InRange_ReturnsOnlyMatchingEntries()
    {
        _ram[0x0200] = 0xEA; // NOP at 0x0200
        _ram[0x0201] = 0xEA; // NOP at 0x0201
        _ram[0x0202] = 0xEA; // NOP at 0x0202

        _trace.Enabled = true;
        _cpu.Step();
        _cpu.Step();
        _cpu.Step();

        var inRange = _trace.InRange(0x0201, 0x0202).ToList();
        inRange.Should().HaveCount(2);
        inRange.All(e => e.PC >= 0x0201 && e.PC <= 0x0202).Should().BeTrue();
    }

    [Fact]
    public void UniqueAddresses_ReturnsDistinctPCs()
    {
        // Two NOPs — each executed once, so 2 unique addresses
        _ram[0x0200] = 0xEA;
        _ram[0x0201] = 0xEA;

        _trace.Enabled = true;
        _cpu.Step();
        _cpu.Step();

        var addrs = _trace.UniqueAddresses();
        addrs.Should().BeEquivalentTo(new ushort[] { 0x0200, 0x0201 });
    }

    [Fact]
    public void UniqueAddresses_DeduplicatesRepeatedPC()
    {
        // JMP back to itself: JMP $0200 = 4C 00 02
        _ram[0x0200] = 0x4C; _ram[0x0201] = 0x00; _ram[0x0202] = 0x02;

        _trace.Enabled = true;
        _cpu.Step();
        _cpu.Step();
        _cpu.Step();

        // All three steps execute from 0x0200 — only one unique address
        _trace.UniqueAddresses().Should().ContainSingle().Which.Should().Be(0x0200);
    }

    [Fact]
    public void WithOpcode_FiltersCorrectly()
    {
        // NOP, LDA #$01, NOP
        _ram[0x0200] = 0xEA;
        _ram[0x0201] = 0xA9; _ram[0x0202] = 0x01;
        _ram[0x0203] = 0xEA;

        _trace.Enabled = true;
        _cpu.Step();
        _cpu.Step();
        _cpu.Step();

        _trace.WithOpcode(0xEA).Should().HaveCount(2);
        _trace.WithOpcode(0xA9).Should().HaveCount(1);
    }

    [Fact]
    public void MaxEntries_EvictsOldest()
    {
        var limitedTrace = new ExecutionTrace(maxEntries: 2);
        _cpu.Trace = limitedTrace;
        limitedTrace.Enabled = true;

        _ram[0x0200] = 0xEA; // 1st NOP
        _ram[0x0201] = 0xEA; // 2nd NOP
        _ram[0x0202] = 0xEA; // 3rd NOP — should evict 1st

        _cpu.Step();
        _cpu.Step();
        _cpu.Step();

        limitedTrace.Entries.Should().HaveCount(2);
        limitedTrace.Entries[0].PC.Should().Be(0x0201);
        limitedTrace.Entries[1].PC.Should().Be(0x0202);
    }

    [Fact]
    public void Clear_RemovesAllEntries()
    {
        _ram[0x0200] = 0xEA;
        _trace.Enabled = true;
        _cpu.Step();

        _trace.Entries.Should().HaveCount(1);
        _trace.Clear();
        _trace.Entries.Should().BeEmpty();
    }

    [Fact]
    public void TraceEntry_CapturesRegisterState()
    {
        // LDX #$10 then TAX stores X; we'll check A before/after
        _ram[0x0200] = 0xA9; _ram[0x0201] = 0x42; // LDA #$42

        _trace.Enabled = true;
        _cpu.Step();

        // The trace captures the register state BEFORE execution
        _trace.Entries[0].A.Should().Be(0x00); // A was 0 before this LDA
        // After step, A should be updated
        _cpu.A.Should().Be(0x42);
    }
}
