# NES 6502/PPU Emulator ROM Extractor — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a minimal but accurate 6502 CPU + NES PPU emulator that runs the Zelda ROM's initialization code, captures the PPU state (pattern tables, nametables, palettes, OAM), and exports verified game data — replacing the broken hardcoded-offset decoder.

**Architecture:** A standalone C# library (`NesEmulator`) containing a 6502 CPU, MMC1 mapper, and PPU with CHR-RAM support. The emulator runs the ROM from reset through game initialization, capturing PPU writes. A `RomExtractor` harness drives the emulator to specific game states (title screen, name entry, gameplay) and snapshots the PPU state into the JSON data files the game engine already consumes. This replaces `TileDecoder`, `MetatileExtractor`, `PaletteExtractor`, and `OverworldDecoder` with ground-truth data.

**Tech Stack:** C# (.NET 10), xUnit + FluentAssertions, SixLabors.ImageSharp (for diagnostic PNGs)

**Verification:** Compare emulator output against Mesen screenshots in `examples/` folder (TitleScreen.png, TitleText.png, RegisterName.png, GameStart.png).

---

## File Structure

```
ZeldaDecoder/src/NesEmulator/
├── NesEmulator.csproj              # Class library, net10.0
├── Cpu/
│   ├── Cpu6502.cs                  # 6502 CPU: registers, fetch-decode-execute, all opcodes
│   ├── AddressingModes.cs          # Address resolution for all 6502 addressing modes
│   └── StatusFlags.cs              # P register flag constants
├── Memory/
│   ├── MemoryBus.cs                # CPU memory map: RAM, PPU regs, APU, mapper
│   └── Mapper/
│       └── Mmc1Mapper.cs           # MMC1 (mapper 1): bank switching, PRG/CHR modes
├── Ppu/
│   ├── Ppu2C02.cs                  # PPU: registers, VRAM, OAM, pattern/nametable/palette RAM
│   └── PpuSnapshot.cs              # Captures complete PPU state at a point in time
├── Nes.cs                          # Top-level: loads ROM, wires CPU+PPU+mapper, runs frames
└── RomExtractor.cs                 # Drives emulator to game states, exports JSON data

ZeldaDecoder/tests/NesEmulator.Tests/
├── NesEmulator.Tests.csproj
├── Cpu/
│   ├── CpuArithmeticTests.cs       # ADC, SBC, CMP, etc.
│   ├── CpuBranchTests.cs           # BEQ, BNE, BCS, BCC, etc.
│   ├── CpuLoadStoreTests.cs        # LDA, STA, LDX, STX, LDY, STY
│   ├── CpuStackTests.cs            # PHA, PLA, PHP, PLP, JSR, RTS
│   └── CpuLogicTests.cs            # AND, ORA, EOR, ASL, LSR, ROL, ROR, BIT
├── Memory/
│   └── Mmc1MapperTests.cs          # Bank switching, PRG/CHR mode tests
├── Ppu/
│   └── PpuRegisterTests.cs         # $2000-$2007 register read/write behavior
├── Integration/
│   ├── ResetVectorTests.cs         # ROM loads and executes from reset vector
│   └── PpuSnapshotTests.cs         # Snapshot captures correct state
└── RomExtractorTests.cs            # End-to-end: extract data, compare against reference
```

---

## Task 1: Project scaffolding and 6502 CPU skeleton

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/NesEmulator.csproj`
- Create: `ZeldaDecoder/src/NesEmulator/Cpu/StatusFlags.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Cpu/Cpu6502.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/NesEmulator.Tests.csproj`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuLoadStoreTests.cs`

- [ ] **Step 1: Create NesEmulator project**

```xml
<!-- ZeldaDecoder/src/NesEmulator/NesEmulator.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

- [ ] **Step 2: Create test project**

```xml
<!-- ZeldaDecoder/tests/NesEmulator.Tests/NesEmulator.Tests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
    <Using Include="Xunit" />
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
    <PackageReference Include="FluentAssertions" Version="8.9.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\NesEmulator\NesEmulator.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Create StatusFlags constants**

```csharp
// ZeldaDecoder/src/NesEmulator/Cpu/StatusFlags.cs
namespace NesEmulator.Cpu;

[Flags]
public enum StatusFlags : byte
{
    None      = 0,
    Carry     = 1 << 0,  // C
    Zero      = 1 << 1,  // Z
    Interrupt = 1 << 2,  // I
    Decimal   = 1 << 3,  // D
    Break     = 1 << 4,  // B
    Unused    = 1 << 5,  // always 1
    Overflow  = 1 << 6,  // V
    Negative  = 1 << 7,  // N
}
```

- [ ] **Step 4: Create Cpu6502 with registers and basic LDA/STA**

```csharp
// ZeldaDecoder/src/NesEmulator/Cpu/Cpu6502.cs
namespace NesEmulator.Cpu;

public sealed class Cpu6502
{
    // Registers
    public byte A;      // Accumulator
    public byte X;      // X index
    public byte Y;      // Y index
    public byte SP;     // Stack pointer
    public ushort PC;   // Program counter
    public StatusFlags P; // Status register

    // Memory interface
    private readonly Func<ushort, byte> _read;
    private readonly Action<ushort, byte> _write;

    public long CycleCount { get; private set; }

    public Cpu6502(Func<ushort, byte> read, Action<ushort, byte> write)
    {
        _read = read;
        _write = write;
        SP = 0xFD;
        P = StatusFlags.Unused | StatusFlags.Interrupt;
    }

    public byte Read(ushort addr) => _read(addr);
    public void Write(ushort addr, byte val) => _write(addr, val);

    public void Reset()
    {
        ushort lo = Read(0xFFFC);
        ushort hi = Read(0xFFFD);
        PC = (ushort)(lo | (hi << 8));
        SP = 0xFD;
        P = StatusFlags.Unused | StatusFlags.Interrupt;
    }

    public void Step()
    {
        byte opcode = Read(PC++);
        Execute(opcode);
    }

    private void SetZN(byte value)
    {
        P = (P & ~(StatusFlags.Zero | StatusFlags.Negative));
        if (value == 0) P |= StatusFlags.Zero;
        if ((value & 0x80) != 0) P |= StatusFlags.Negative;
    }

    // Addressing mode helpers
    private byte Immediate() => Read(PC++);
    private ushort ZeroPage() => Read(PC++);
    private ushort ZeroPageX() => (byte)(Read(PC++) + X);
    private ushort ZeroPageY() => (byte)(Read(PC++) + Y);
    private ushort Absolute() { var lo = Read(PC++); var hi = Read(PC++); return (ushort)(lo | (hi << 8)); }
    private ushort AbsoluteX() => (ushort)(Absolute() + X);
    private ushort AbsoluteY() => (ushort)(Absolute() + Y);
    private ushort IndirectX() { byte zp = (byte)(Read(PC++) + X); return (ushort)(Read(zp) | (Read((byte)(zp + 1)) << 8)); }
    private ushort IndirectY() { byte zp = Read(PC++); return (ushort)((Read(zp) | (Read((byte)(zp + 1)) << 8)) + Y); }

    private void Execute(byte opcode)
    {
        CycleCount++;
        switch (opcode)
        {
            // LDA
            case 0xA9: A = Immediate(); SetZN(A); break;
            case 0xA5: A = Read(ZeroPage()); SetZN(A); break;
            case 0xB5: A = Read(ZeroPageX()); SetZN(A); break;
            case 0xAD: A = Read(Absolute()); SetZN(A); break;
            case 0xBD: A = Read(AbsoluteX()); SetZN(A); break;
            case 0xB9: A = Read(AbsoluteY()); SetZN(A); break;
            case 0xA1: A = Read(IndirectX()); SetZN(A); break;
            case 0xB1: A = Read(IndirectY()); SetZN(A); break;

            // LDX
            case 0xA2: X = Immediate(); SetZN(X); break;
            case 0xA6: X = Read(ZeroPage()); SetZN(X); break;
            case 0xB6: X = Read(ZeroPageY()); SetZN(X); break;
            case 0xAE: X = Read(Absolute()); SetZN(X); break;
            case 0xBE: X = Read(AbsoluteY()); SetZN(X); break;

            // LDY
            case 0xA0: Y = Immediate(); SetZN(Y); break;
            case 0xA4: Y = Read(ZeroPage()); SetZN(Y); break;
            case 0xB4: Y = Read(ZeroPageX()); SetZN(Y); break;
            case 0xAC: Y = Read(Absolute()); SetZN(Y); break;
            case 0xBC: Y = Read(AbsoluteX()); SetZN(Y); break;

            // STA
            case 0x85: Write(ZeroPage(), A); break;
            case 0x95: Write(ZeroPageX(), A); break;
            case 0x8D: Write(Absolute(), A); break;
            case 0x9D: Write(AbsoluteX(), A); break;
            case 0x99: Write(AbsoluteY(), A); break;
            case 0x81: Write(IndirectX(), A); break;
            case 0x91: Write(IndirectY(), A); break;

            // STX
            case 0x86: Write(ZeroPage(), X); break;
            case 0x96: Write(ZeroPageY(), X); break;
            case 0x8E: Write(Absolute(), X); break;

            // STY
            case 0x84: Write(ZeroPage(), Y); break;
            case 0x94: Write(ZeroPageX(), Y); break;
            case 0x8C: Write(Absolute(), Y); break;

            // TAX, TAY, TXA, TYA, TSX, TXS
            case 0xAA: X = A; SetZN(X); break;
            case 0xA8: Y = A; SetZN(Y); break;
            case 0x8A: A = X; SetZN(A); break;
            case 0x98: A = Y; SetZN(A); break;
            case 0xBA: X = SP; SetZN(X); break;
            case 0x9A: SP = X; break;

            // NOP
            case 0xEA: break;

            default:
                throw new NotImplementedException($"Opcode 0x{opcode:X2} not implemented at PC=0x{(PC - 1):X4}");
        }
    }
}
```

- [ ] **Step 5: Write load/store tests**

```csharp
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
```

- [ ] **Step 6: Build and run tests**

Run: `dotnet test ZeldaDecoder/tests/NesEmulator.Tests/NesEmulator.Tests.csproj -v minimal`
Expected: All 8 tests PASS

- [ ] **Step 7: Commit**

```bash
git add ZeldaDecoder/src/NesEmulator/ ZeldaDecoder/tests/NesEmulator.Tests/
git commit -m "feat(emulator): 6502 CPU skeleton with load/store/transfer opcodes"
```

---

## Task 2: Arithmetic, logic, branch, and stack opcodes

**Files:**
- Modify: `ZeldaDecoder/src/NesEmulator/Cpu/Cpu6502.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuArithmeticTests.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuBranchTests.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuStackTests.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Cpu/CpuLogicTests.cs`

This task adds ALL remaining 6502 opcodes needed to run NES Zelda. The full 6502 instruction set is ~56 official opcodes × multiple addressing modes = ~151 opcode bytes. Zelda uses most of them.

- [ ] **Step 1: Add arithmetic opcodes (ADC, SBC, CMP, CPX, CPY, INC, DEC, INX, INY, DEX, DEY)**

Add these cases to the `Execute` switch in `Cpu6502.cs`:

```csharp
// ADC - Add with carry
case 0x69: ADC(Immediate()); break;
case 0x65: ADC(Read(ZeroPage())); break;
case 0x75: ADC(Read(ZeroPageX())); break;
case 0x6D: ADC(Read(Absolute())); break;
case 0x7D: ADC(Read(AbsoluteX())); break;
case 0x79: ADC(Read(AbsoluteY())); break;
case 0x61: ADC(Read(IndirectX())); break;
case 0x71: ADC(Read(IndirectY())); break;

// SBC - Subtract with carry
case 0xE9: SBC(Immediate()); break;
case 0xE5: SBC(Read(ZeroPage())); break;
case 0xF5: SBC(Read(ZeroPageX())); break;
case 0xED: SBC(Read(Absolute())); break;
case 0xFD: SBC(Read(AbsoluteX())); break;
case 0xF9: SBC(Read(AbsoluteY())); break;
case 0xE1: SBC(Read(IndirectX())); break;
case 0xF1: SBC(Read(IndirectY())); break;

// CMP
case 0xC9: CMP(A, Immediate()); break;
case 0xC5: CMP(A, Read(ZeroPage())); break;
case 0xD5: CMP(A, Read(ZeroPageX())); break;
case 0xCD: CMP(A, Read(Absolute())); break;
case 0xDD: CMP(A, Read(AbsoluteX())); break;
case 0xD9: CMP(A, Read(AbsoluteY())); break;
case 0xC1: CMP(A, Read(IndirectX())); break;
case 0xD1: CMP(A, Read(IndirectY())); break;

// CPX
case 0xE0: CMP(X, Immediate()); break;
case 0xE4: CMP(X, Read(ZeroPage())); break;
case 0xEC: CMP(X, Read(Absolute())); break;

// CPY
case 0xC0: CMP(Y, Immediate()); break;
case 0xC4: CMP(Y, Read(ZeroPage())); break;
case 0xCC: CMP(Y, Read(Absolute())); break;

// INC memory
case 0xE6: { var a = ZeroPage(); var v = (byte)(Read(a) + 1); Write(a, v); SetZN(v); } break;
case 0xF6: { var a = ZeroPageX(); var v = (byte)(Read(a) + 1); Write(a, v); SetZN(v); } break;
case 0xEE: { var a = Absolute(); var v = (byte)(Read(a) + 1); Write(a, v); SetZN(v); } break;
case 0xFE: { var a = AbsoluteX(); var v = (byte)(Read(a) + 1); Write(a, v); SetZN(v); } break;

// DEC memory
case 0xC6: { var a = ZeroPage(); var v = (byte)(Read(a) - 1); Write(a, v); SetZN(v); } break;
case 0xD6: { var a = ZeroPageX(); var v = (byte)(Read(a) - 1); Write(a, v); SetZN(v); } break;
case 0xCE: { var a = Absolute(); var v = (byte)(Read(a) - 1); Write(a, v); SetZN(v); } break;
case 0xDE: { var a = AbsoluteX(); var v = (byte)(Read(a) - 1); Write(a, v); SetZN(v); } break;

// INX, INY, DEX, DEY
case 0xE8: X++; SetZN(X); break;
case 0xC8: Y++; SetZN(Y); break;
case 0xCA: X--; SetZN(X); break;
case 0x88: Y--; SetZN(Y); break;
```

Add helper methods:

```csharp
private void ADC(byte val)
{
    int carry = P.HasFlag(StatusFlags.Carry) ? 1 : 0;
    int sum = A + val + carry;
    P &= ~(StatusFlags.Carry | StatusFlags.Overflow);
    if (sum > 0xFF) P |= StatusFlags.Carry;
    if (((A ^ sum) & (val ^ sum) & 0x80) != 0) P |= StatusFlags.Overflow;
    A = (byte)sum;
    SetZN(A);
}

private void SBC(byte val)
{
    ADC((byte)~val);
}

private void CMP(byte reg, byte val)
{
    int result = reg - val;
    P &= ~(StatusFlags.Carry | StatusFlags.Zero | StatusFlags.Negative);
    if (reg >= val) P |= StatusFlags.Carry;
    if (reg == val) P |= StatusFlags.Zero;
    if (((byte)result & 0x80) != 0) P |= StatusFlags.Negative;
}
```

- [ ] **Step 2: Add logic opcodes (AND, ORA, EOR, BIT, ASL, LSR, ROL, ROR)**

```csharp
// AND
case 0x29: A &= Immediate(); SetZN(A); break;
case 0x25: A &= Read(ZeroPage()); SetZN(A); break;
case 0x35: A &= Read(ZeroPageX()); SetZN(A); break;
case 0x2D: A &= Read(Absolute()); SetZN(A); break;
case 0x3D: A &= Read(AbsoluteX()); SetZN(A); break;
case 0x39: A &= Read(AbsoluteY()); SetZN(A); break;
case 0x21: A &= Read(IndirectX()); SetZN(A); break;
case 0x31: A &= Read(IndirectY()); SetZN(A); break;

// ORA
case 0x09: A |= Immediate(); SetZN(A); break;
case 0x05: A |= Read(ZeroPage()); SetZN(A); break;
case 0x15: A |= Read(ZeroPageX()); SetZN(A); break;
case 0x0D: A |= Read(Absolute()); SetZN(A); break;
case 0x1D: A |= Read(AbsoluteX()); SetZN(A); break;
case 0x19: A |= Read(AbsoluteY()); SetZN(A); break;
case 0x01: A |= Read(IndirectX()); SetZN(A); break;
case 0x11: A |= Read(IndirectY()); SetZN(A); break;

// EOR
case 0x49: A ^= Immediate(); SetZN(A); break;
case 0x45: A ^= Read(ZeroPage()); SetZN(A); break;
case 0x55: A ^= Read(ZeroPageX()); SetZN(A); break;
case 0x4D: A ^= Read(Absolute()); SetZN(A); break;
case 0x5D: A ^= Read(AbsoluteX()); SetZN(A); break;
case 0x59: A ^= Read(AbsoluteY()); SetZN(A); break;
case 0x41: A ^= Read(IndirectX()); SetZN(A); break;
case 0x51: A ^= Read(IndirectY()); SetZN(A); break;

// BIT
case 0x24: { var v = Read(ZeroPage()); BIT(v); } break;
case 0x2C: { var v = Read(Absolute()); BIT(v); } break;

// ASL
case 0x0A: A = ASL(A); break;
case 0x06: { var a = ZeroPage(); Write(a, ASL(Read(a))); } break;
case 0x16: { var a = ZeroPageX(); Write(a, ASL(Read(a))); } break;
case 0x0E: { var a = Absolute(); Write(a, ASL(Read(a))); } break;
case 0x1E: { var a = AbsoluteX(); Write(a, ASL(Read(a))); } break;

// LSR
case 0x4A: A = LSR(A); break;
case 0x46: { var a = ZeroPage(); Write(a, LSR(Read(a))); } break;
case 0x56: { var a = ZeroPageX(); Write(a, LSR(Read(a))); } break;
case 0x4E: { var a = Absolute(); Write(a, LSR(Read(a))); } break;
case 0x5E: { var a = AbsoluteX(); Write(a, LSR(Read(a))); } break;

// ROL
case 0x2A: A = ROL(A); break;
case 0x26: { var a = ZeroPage(); Write(a, ROL(Read(a))); } break;
case 0x36: { var a = ZeroPageX(); Write(a, ROL(Read(a))); } break;
case 0x2E: { var a = Absolute(); Write(a, ROL(Read(a))); } break;
case 0x3E: { var a = AbsoluteX(); Write(a, ROL(Read(a))); } break;

// ROR
case 0x6A: A = ROR(A); break;
case 0x66: { var a = ZeroPage(); Write(a, ROR(Read(a))); } break;
case 0x76: { var a = ZeroPageX(); Write(a, ROR(Read(a))); } break;
case 0x6E: { var a = Absolute(); Write(a, ROR(Read(a))); } break;
case 0x7E: { var a = AbsoluteX(); Write(a, ROR(Read(a))); } break;
```

Helper methods:

```csharp
private void BIT(byte val)
{
    P &= ~(StatusFlags.Zero | StatusFlags.Overflow | StatusFlags.Negative);
    if ((A & val) == 0) P |= StatusFlags.Zero;
    if ((val & 0x40) != 0) P |= StatusFlags.Overflow;
    if ((val & 0x80) != 0) P |= StatusFlags.Negative;
}

private byte ASL(byte val)
{
    P = (P & ~StatusFlags.Carry) | (((val & 0x80) != 0) ? StatusFlags.Carry : 0);
    val <<= 1;
    SetZN(val);
    return val;
}

private byte LSR(byte val)
{
    P = (P & ~StatusFlags.Carry) | (((val & 0x01) != 0) ? StatusFlags.Carry : 0);
    val >>= 1;
    SetZN(val);
    return val;
}

private byte ROL(byte val)
{
    bool oldCarry = P.HasFlag(StatusFlags.Carry);
    P = (P & ~StatusFlags.Carry) | (((val & 0x80) != 0) ? StatusFlags.Carry : 0);
    val = (byte)((val << 1) | (oldCarry ? 1 : 0));
    SetZN(val);
    return val;
}

private byte ROR(byte val)
{
    bool oldCarry = P.HasFlag(StatusFlags.Carry);
    P = (P & ~StatusFlags.Carry) | (((val & 0x01) != 0) ? StatusFlags.Carry : 0);
    val = (byte)((val >> 1) | (oldCarry ? 0x80 : 0));
    SetZN(val);
    return val;
}
```

- [ ] **Step 3: Add branch opcodes**

```csharp
// Branches
case 0x10: Branch(!P.HasFlag(StatusFlags.Negative)); break;  // BPL
case 0x30: Branch(P.HasFlag(StatusFlags.Negative)); break;   // BMI
case 0x50: Branch(!P.HasFlag(StatusFlags.Overflow)); break;  // BVC
case 0x70: Branch(P.HasFlag(StatusFlags.Overflow)); break;   // BVS
case 0x90: Branch(!P.HasFlag(StatusFlags.Carry)); break;     // BCC
case 0xB0: Branch(P.HasFlag(StatusFlags.Carry)); break;      // BCS
case 0xD0: Branch(!P.HasFlag(StatusFlags.Zero)); break;      // BNE
case 0xF0: Branch(P.HasFlag(StatusFlags.Zero)); break;       // BEQ

// JMP
case 0x4C: PC = Absolute(); break;
case 0x6C: { var a = Absolute(); PC = (ushort)(Read(a) | (Read((ushort)((a & 0xFF00) | ((a + 1) & 0xFF))) << 8)); } break;
```

Helper:

```csharp
private void Branch(bool condition)
{
    sbyte offset = (sbyte)Read(PC++);
    if (condition) PC = (ushort)(PC + offset);
}
```

- [ ] **Step 4: Add stack opcodes (PHA, PLA, PHP, PLP, JSR, RTS, RTI)**

```csharp
// Stack
case 0x48: Push(A); break;                                    // PHA
case 0x68: A = Pull(); SetZN(A); break;                       // PLA
case 0x08: Push((byte)(P | StatusFlags.Break | StatusFlags.Unused)); break; // PHP
case 0x28: P = (StatusFlags)(Pull() & ~0x10) | StatusFlags.Unused; break;  // PLP

// JSR, RTS, RTI
case 0x20: { var a = Absolute(); Push((byte)((PC - 1) >> 8)); Push((byte)(PC - 1)); PC = a; } break;
case 0x60: { PC = (ushort)(Pull() | (Pull() << 8)); PC++; } break;
case 0x40: { P = (StatusFlags)(Pull() & ~0x10) | StatusFlags.Unused; PC = (ushort)(Pull() | (Pull() << 8)); } break;

// Flag instructions
case 0x18: P &= ~StatusFlags.Carry; break;     // CLC
case 0x38: P |= StatusFlags.Carry; break;      // SEC
case 0x58: P &= ~StatusFlags.Interrupt; break; // CLI
case 0x78: P |= StatusFlags.Interrupt; break;  // SEI
case 0xD8: P &= ~StatusFlags.Decimal; break;   // CLD
case 0xF8: P |= StatusFlags.Decimal; break;    // SED
case 0xB8: P &= ~StatusFlags.Overflow; break;  // CLV
```

Helpers:

```csharp
private void Push(byte val) => _write((ushort)(0x0100 + SP--), val);
private byte Pull() => _read((ushort)(0x0100 + ++SP));
```

- [ ] **Step 5: Write tests for arithmetic, branches, and stack**

Write test files `CpuArithmeticTests.cs`, `CpuBranchTests.cs`, `CpuStackTests.cs`, `CpuLogicTests.cs` — each containing 3-5 focused tests covering the key behaviors (carry propagation, branch taken/not-taken, JSR/RTS round-trip, ASL carry out, etc.).

- [ ] **Step 6: Build and run tests**

Run: `dotnet test ZeldaDecoder/tests/NesEmulator.Tests/NesEmulator.Tests.csproj -v minimal`
Expected: All tests PASS

- [ ] **Step 7: Commit**

```bash
git commit -m "feat(emulator): complete 6502 instruction set — arithmetic, logic, branches, stack"
```

---

## Task 3: Memory bus, MMC1 mapper, and PPU registers

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Memory/MemoryBus.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Memory/Mapper/Mmc1Mapper.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Ppu/Ppu2C02.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Memory/Mmc1MapperTests.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Ppu/PpuRegisterTests.cs`

The MemoryBus maps the 64KB CPU address space: $0000-$07FF = 2KB RAM (mirrored to $1FFF), $2000-$2007 = PPU registers (mirrored to $3FFF), $4000-$401F = APU/IO, $6000-$7FFF = SRAM, $8000-$FFFF = PRG ROM (via mapper).

The MMC1 mapper uses a serial shift register: write bit 0 of values to $8000-$FFFF five times to load a 5-bit register, then it latches to the target register based on address bits 14-13.

The PPU needs: $2000 (PPUCTRL), $2002 (PPUSTATUS), $2005 (PPUSCROLL), $2006 (PPUADDR), $2007 (PPUDATA) registers. VRAM: $0000-$1FFF = pattern tables (CHR-RAM for Zelda), $2000-$2FFF = nametables, $3F00-$3F1F = palette. OAM: 256 bytes at $2003/$2004/$4014.

- [ ] **Step 1: Implement Ppu2C02 with register I/O and VRAM/OAM**

```csharp
// ZeldaDecoder/src/NesEmulator/Ppu/Ppu2C02.cs
namespace NesEmulator.Ppu;

public sealed class Ppu2C02
{
    public readonly byte[] Vram = new byte[0x4000];   // 16KB VRAM (pattern tables + nametables + palettes)
    public readonly byte[] Oam = new byte[256];        // OAM (sprite data)
    public byte OamAddr;

    // Registers
    public byte Ctrl;     // $2000 PPUCTRL
    public byte Mask;     // $2001 PPUMASK
    public byte Status;   // $2002 PPUSTATUS

    // Internal state
    private ushort _vramAddr;
    private ushort _tempAddr;
    private byte _fineX;
    private bool _writeToggle; // false = first write, true = second write
    private byte _dataBuffer;

    public int Scanline { get; set; }
    public int Cycle { get; set; }
    public int FrameCount { get; set; }
    public bool NmiOccurred { get; set; }

    public byte ReadRegister(ushort addr)
    {
        switch (addr & 7)
        {
            case 2: // PPUSTATUS
                byte status = (byte)(Status & 0xE0);
                Status &= 0x7F; // clear vblank flag
                _writeToggle = false;
                return status;
            case 4: // OAMDATA
                return Oam[OamAddr];
            case 7: // PPUDATA
                byte data;
                if (_vramAddr >= 0x3F00)
                    data = ReadVram(_vramAddr); // palette reads are unbuffered
                else
                {
                    data = _dataBuffer;
                    _dataBuffer = ReadVram(_vramAddr);
                }
                _vramAddr += (ushort)((Ctrl & 0x04) != 0 ? 32 : 1);
                return data;
            default:
                return 0;
        }
    }

    public void WriteRegister(ushort addr, byte val)
    {
        switch (addr & 7)
        {
            case 0: Ctrl = val; break;   // PPUCTRL
            case 1: Mask = val; break;   // PPUMASK
            case 3: OamAddr = val; break; // OAMADDR
            case 4: Oam[OamAddr++] = val; break; // OAMDATA
            case 5: // PPUSCROLL
                if (!_writeToggle) _fineX = (byte)(val & 0x07);
                _writeToggle = !_writeToggle;
                break;
            case 6: // PPUADDR
                if (!_writeToggle)
                    _tempAddr = (ushort)((_tempAddr & 0x00FF) | ((val & 0x3F) << 8));
                else
                {
                    _tempAddr = (ushort)((_tempAddr & 0xFF00) | val);
                    _vramAddr = _tempAddr;
                }
                _writeToggle = !_writeToggle;
                break;
            case 7: // PPUDATA
                WriteVram(_vramAddr, val);
                _vramAddr += (ushort)((Ctrl & 0x04) != 0 ? 32 : 1);
                break;
        }
    }

    public void OamDma(byte[] page)
    {
        Array.Copy(page, 0, Oam, 0, 256);
    }

    private byte ReadVram(ushort addr)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) return Vram[0x3F00 + (addr & 0x1F)]; // palette mirroring
        if (addr >= 0x3000) addr -= 0x1000; // nametable mirroring
        return Vram[addr];
    }

    private void WriteVram(ushort addr, byte val)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) { Vram[0x3F00 + (addr & 0x1F)] = val; return; }
        if (addr >= 0x3000) addr -= 0x1000;
        Vram[addr] = val;
    }

    public void Tick()
    {
        Cycle++;
        if (Cycle >= 341) { Cycle = 0; Scanline++; }
        if (Scanline == 241 && Cycle == 1)
        {
            Status |= 0x80; // set vblank
            if ((Ctrl & 0x80) != 0) NmiOccurred = true;
            FrameCount++;
        }
        if (Scanline >= 262) { Scanline = 0; }
    }
}
```

- [ ] **Step 2: Implement MMC1 mapper**

```csharp
// ZeldaDecoder/src/NesEmulator/Memory/Mapper/Mmc1Mapper.cs
namespace NesEmulator.Memory.Mapper;

public sealed class Mmc1Mapper
{
    private readonly byte[][] _prgBanks;
    private readonly int _prgBankCount;

    // MMC1 registers
    private byte _shiftRegister = 0x10;
    private int _writeCount;

    private byte _control;    // reg 0: mirroring, PRG mode, CHR mode
    private byte _chrBank0;   // reg 1
    private byte _chrBank1;   // reg 2
    private byte _prgBank;    // reg 3

    public Mmc1Mapper(byte[] prgRom)
    {
        _prgBankCount = prgRom.Length / 0x4000;
        _prgBanks = new byte[_prgBankCount][];
        for (int i = 0; i < _prgBankCount; i++)
        {
            _prgBanks[i] = new byte[0x4000];
            Array.Copy(prgRom, i * 0x4000, _prgBanks[i], 0, 0x4000);
        }
        _control = 0x0C; // PRG mode 3 (fix last bank at $C000)
    }

    public void WriteSerial(ushort addr, byte val)
    {
        if ((val & 0x80) != 0)
        {
            _shiftRegister = 0x10;
            _writeCount = 0;
            _control |= 0x0C;
            return;
        }

        _shiftRegister = (byte)((_shiftRegister >> 1) | ((val & 1) << 4));
        _writeCount++;

        if (_writeCount == 5)
        {
            int reg = (addr >> 13) & 3; // bits 14-13 select register
            switch (reg)
            {
                case 0: _control = _shiftRegister; break;
                case 1: _chrBank0 = _shiftRegister; break;
                case 2: _chrBank1 = _shiftRegister; break;
                case 3: _prgBank = (byte)(_shiftRegister & 0x0F); break;
            }
            _shiftRegister = 0x10;
            _writeCount = 0;
        }
    }

    public byte ReadPrg(ushort addr)
    {
        int prgMode = (_control >> 2) & 3;
        int bank;
        if (addr < 0xC000)
        {
            bank = prgMode switch
            {
                0 or 1 => _prgBank & 0xFE,          // 32KB mode: even bank at $8000
                2 => 0,                               // Fix first bank at $8000
                3 => _prgBank % _prgBankCount,        // Switchable at $8000
                _ => 0
            };
        }
        else
        {
            bank = prgMode switch
            {
                0 or 1 => (_prgBank & 0xFE) | 1,     // 32KB mode: odd bank at $C000
                2 => _prgBank % _prgBankCount,        // Switchable at $C000
                3 => _prgBankCount - 1,               // Fix last bank at $C000
                _ => _prgBankCount - 1
            };
        }
        bank %= _prgBankCount;
        return _prgBanks[bank][addr & 0x3FFF];
    }
}
```

- [ ] **Step 3: Implement MemoryBus**

```csharp
// ZeldaDecoder/src/NesEmulator/Memory/MemoryBus.cs
using NesEmulator.Memory.Mapper;
using NesEmulator.Ppu;

namespace NesEmulator.Memory;

public sealed class MemoryBus
{
    private readonly byte[] _ram = new byte[0x800]; // 2KB internal RAM
    private readonly byte[] _sram = new byte[0x2000]; // 8KB SRAM
    public readonly Ppu2C02 Ppu;
    public readonly Mmc1Mapper Mapper;

    public MemoryBus(Ppu2C02 ppu, Mmc1Mapper mapper)
    {
        Ppu = ppu;
        Mapper = mapper;
    }

    public byte Read(ushort addr)
    {
        if (addr < 0x2000) return _ram[addr & 0x7FF];
        if (addr < 0x4000) return Ppu.ReadRegister(addr);
        if (addr < 0x4020) return 0; // APU/IO - return 0 for now
        if (addr >= 0x6000 && addr < 0x8000) return _sram[addr - 0x6000];
        if (addr >= 0x8000) return Mapper.ReadPrg(addr);
        return 0;
    }

    public void Write(ushort addr, byte val)
    {
        if (addr < 0x2000) { _ram[addr & 0x7FF] = val; return; }
        if (addr < 0x4000) { Ppu.WriteRegister(addr, val); return; }
        if (addr == 0x4014) // OAM DMA
        {
            var page = new byte[256];
            ushort baseAddr = (ushort)(val << 8);
            for (int i = 0; i < 256; i++) page[i] = Read((ushort)(baseAddr + i));
            Ppu.OamDma(page);
            return;
        }
        if (addr < 0x4020) return; // APU/IO - ignore for now
        if (addr >= 0x6000 && addr < 0x8000) { _sram[addr - 0x6000] = val; return; }
        if (addr >= 0x8000) { Mapper.WriteSerial(addr, val); return; }
    }
}
```

- [ ] **Step 4: Write mapper and PPU register tests**

- [ ] **Step 5: Build and run tests**

- [ ] **Step 6: Commit**

```bash
git commit -m "feat(emulator): memory bus, MMC1 mapper, PPU register I/O"
```

---

## Task 4: Nes top-level, PpuSnapshot, and ROM boot

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Nes.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Ppu/PpuSnapshot.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Integration/ResetVectorTests.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/Integration/PpuSnapshotTests.cs`

- [ ] **Step 1: Create PpuSnapshot — captures PPU state for extraction**

```csharp
// ZeldaDecoder/src/NesEmulator/Ppu/PpuSnapshot.cs
namespace NesEmulator.Ppu;

public sealed class PpuSnapshot
{
    public byte[] PatternTable0 { get; init; } = new byte[0x1000]; // $0000-$0FFF (sprites)
    public byte[] PatternTable1 { get; init; } = new byte[0x1000]; // $1000-$1FFF (background)
    public byte[] Nametable0 { get; init; } = new byte[0x400];     // $2000-$23FF
    public byte[] Nametable1 { get; init; } = new byte[0x400];     // $2400-$27FF
    public byte[] Palette { get; init; } = new byte[0x20];          // $3F00-$3F1F
    public byte[] Oam { get; init; } = new byte[256];
    public byte PpuCtrl { get; init; }
    public byte PpuMask { get; init; }

    public static PpuSnapshot Capture(Ppu2C02 ppu)
    {
        var snap = new PpuSnapshot
        {
            PpuCtrl = ppu.Ctrl,
            PpuMask = ppu.Mask,
        };
        Array.Copy(ppu.Vram, 0x0000, snap.PatternTable0, 0, 0x1000);
        Array.Copy(ppu.Vram, 0x1000, snap.PatternTable1, 0, 0x1000);
        Array.Copy(ppu.Vram, 0x2000, snap.Nametable0, 0, 0x400);
        Array.Copy(ppu.Vram, 0x2400, snap.Nametable1, 0, 0x400);
        Array.Copy(ppu.Vram, 0x3F00, snap.Palette, 0, 0x20);
        Array.Copy(ppu.Oam, snap.Oam, 256);
        return snap;
    }
}
```

- [ ] **Step 2: Create Nes — loads ROM, wires components, runs frames**

```csharp
// ZeldaDecoder/src/NesEmulator/Nes.cs
using NesEmulator.Cpu;
using NesEmulator.Memory;
using NesEmulator.Memory.Mapper;
using NesEmulator.Ppu;

namespace NesEmulator;

public sealed class Nes
{
    public readonly Cpu6502 Cpu;
    public readonly Ppu2C02 Ppu;
    public readonly MemoryBus Bus;
    public readonly Mmc1Mapper Mapper;

    public Nes(byte[] romFile)
    {
        // Parse iNES header
        if (romFile.Length < 16 || romFile[0] != 0x4E || romFile[1] != 0x45 ||
            romFile[2] != 0x53 || romFile[3] != 0x1A)
            throw new ArgumentException("Not a valid iNES ROM");

        int prgSize = romFile[4] * 0x4000;
        bool hasTrainer = (romFile[6] & 0x04) != 0;
        int prgOffset = 16 + (hasTrainer ? 512 : 0);

        var prgRom = new byte[prgSize];
        Array.Copy(romFile, prgOffset, prgRom, 0, prgSize);

        Mapper = new Mmc1Mapper(prgRom);
        Ppu = new Ppu2C02();
        Bus = new MemoryBus(Ppu, Mapper);
        Cpu = new Cpu6502(Bus.Read, Bus.Write);
    }

    public void Reset()
    {
        Cpu.Reset();
    }

    /// <summary>
    /// Runs the emulator for the specified number of CPU steps.
    /// Ticks PPU 3 times per CPU step (NES PPU runs at 3x CPU clock).
    /// Handles NMI if PPU signals it.
    /// </summary>
    public void RunSteps(int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            Cpu.Step();
            Ppu.Tick(); Ppu.Tick(); Ppu.Tick();

            if (Ppu.NmiOccurred)
            {
                Ppu.NmiOccurred = false;
                NMI();
            }
        }
    }

    /// <summary>
    /// Runs until the PPU has completed the specified number of frames.
    /// </summary>
    public void RunFrames(int frameCount)
    {
        int targetFrame = Ppu.FrameCount + frameCount;
        while (Ppu.FrameCount < targetFrame)
        {
            Cpu.Step();
            Ppu.Tick(); Ppu.Tick(); Ppu.Tick();
            if (Ppu.NmiOccurred)
            {
                Ppu.NmiOccurred = false;
                NMI();
            }
        }
    }

    public PpuSnapshot Snapshot() => PpuSnapshot.Capture(Ppu);

    private void NMI()
    {
        Cpu.Push((byte)(Cpu.PC >> 8));
        Cpu.Push((byte)Cpu.PC);
        Cpu.Push((byte)(Cpu.P | StatusFlags.Unused));
        Cpu.P |= StatusFlags.Interrupt;
        ushort lo = Cpu.Read(0xFFFA);
        ushort hi = Cpu.Read(0xFFFB);
        Cpu.PC = (ushort)(lo | (hi << 8));
    }
}
```

Note: `Push` and `Pull` in Cpu6502 need to be made `public` (change from `private`).

- [ ] **Step 3: Write reset vector and snapshot tests**

```csharp
// ZeldaDecoder/tests/NesEmulator.Tests/Integration/ResetVectorTests.cs
using FluentAssertions;

namespace NesEmulator.Tests.Integration;

public class ResetVectorTests
{
    [Fact]
    public void Nes_LoadsZeldaRom_ResetsToCorrectPC()
    {
        var romPath = Path.Combine(FindRepoRoot(), "zelda.nes");
        if (!File.Exists(romPath)) return; // Skip if ROM not available

        var rom = File.ReadAllBytes(romPath);
        var nes = new Nes(rom);
        nes.Reset();

        // Zelda reset vector should point to valid code in bank 7 ($C000-$FFFF)
        nes.Cpu.PC.Should().BeInRange(0xC000, 0xFFFF);
    }

    [Fact]
    public void Nes_RunsFirstFrame_NoPpuCrash()
    {
        var romPath = Path.Combine(FindRepoRoot(), "zelda.nes");
        if (!File.Exists(romPath)) return;

        var rom = File.ReadAllBytes(romPath);
        var nes = new Nes(rom);
        nes.Reset();

        // Running 1 frame should not throw
        var act = () => nes.RunFrames(1);
        act.Should().NotThrow();
    }

    private static string FindRepoRoot()
    {
        var dir = Directory.GetCurrentDirectory();
        while (dir != null && !File.Exists(Path.Combine(dir, "zelda.nes")))
            dir = Directory.GetParent(dir)?.FullName;
        return dir ?? ".";
    }
}
```

- [ ] **Step 4: Build and run tests**

- [ ] **Step 5: Commit**

```bash
git commit -m "feat(emulator): Nes top-level, PpuSnapshot, ROM boot integration"
```

---

## Task 5: RomExtractor — drive emulator and export game data

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/RomExtractor.cs`
- Create: `ZeldaDecoder/tests/NesEmulator.Tests/RomExtractorTests.cs`

The RomExtractor runs the emulator through several frames of initialization (the game sets up PPU pattern tables, palettes, and nametables during boot), then snapshots the PPU state and converts it to the JSON format the game engine consumes.

- [ ] **Step 1: Implement RomExtractor**

```csharp
// ZeldaDecoder/src/NesEmulator/RomExtractor.cs
using NesEmulator.Ppu;
using System.Text.Json;

namespace NesEmulator;

public sealed class RomExtractor
{
    private readonly Nes _nes;

    public RomExtractor(byte[] romFile)
    {
        _nes = new Nes(romFile);
    }

    /// <summary>
    /// Runs ROM initialization and captures PPU state after the specified number of frames.
    /// Zelda needs ~10-20 frames to complete initial CHR-RAM loading.
    /// </summary>
    public PpuSnapshot RunToFrame(int frameCount)
    {
        _nes.Reset();
        _nes.RunFrames(frameCount);
        return _nes.Snapshot();
    }

    /// <summary>
    /// Extracts pattern tables as decoded 2bpp tile data.
    /// Returns two arrays of 256 tiles each (BG and sprite).
    /// Each tile is byte[64] of color indices (0-3), row-major.
    /// </summary>
    public static (byte[][] bgTiles, byte[][] spriteTiles) DecodeTiles(PpuSnapshot snap)
    {
        var bg = DecodeTileTable(snap.PatternTable1); // PT1 = BG (PPUCTRL bit 4)
        var sprites = DecodeTileTable(snap.PatternTable0); // PT0 = sprites
        return (bg, sprites);
    }

    private static byte[][] DecodeTileTable(byte[] patternData)
    {
        var tiles = new byte[256][];
        for (int i = 0; i < 256; i++)
        {
            tiles[i] = new byte[64];
            int offset = i * 16;
            for (int row = 0; row < 8; row++)
            {
                byte lo = patternData[offset + row];
                byte hi = patternData[offset + 8 + row];
                for (int col = 0; col < 8; col++)
                {
                    int shift = 7 - col;
                    tiles[i][row * 8 + col] = (byte)(((lo >> shift) & 1) | (((hi >> shift) & 1) << 1));
                }
            }
        }
        return tiles;
    }

    /// <summary>
    /// Exports PPU snapshot as tiles.json compatible with GameDataLoader.
    /// </summary>
    public static void ExportTilesJson(PpuSnapshot snap, string outputPath)
    {
        var (bgTiles, spriteTiles) = DecodeTiles(snap);

        var tables = new[]
        {
            new { bankIndex = 0, tableIndex = 0, tileCount = 256,
                  tiles = bgTiles.Select(t => Convert.ToBase64String(t)).ToArray() },
            new { bankIndex = 0, tableIndex = 1, tileCount = 256,
                  tiles = spriteTiles.Select(t => Convert.ToBase64String(t)).ToArray() },
        };

        var json = JsonSerializer.Serialize(new { tables }, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, json);
    }

    /// <summary>
    /// Exports palette data as palettes.json compatible with GameDataLoader.
    /// </summary>
    public static void ExportPalettesJson(PpuSnapshot snap, string outputPath)
    {
        // NES palette: 4 BG sub-palettes ($3F00-$3F0F), 4 sprite sub-palettes ($3F10-$3F1F)
        var bgPalettes = new string[4][];
        var spritePalettes = new string[4][];
        for (int i = 0; i < 4; i++)
        {
            bgPalettes[i] = Enumerable.Range(0, 4).Select(c => $"0x{snap.Palette[i * 4 + c]:X2}").ToArray();
            spritePalettes[i] = Enumerable.Range(0, 4).Select(c => $"0x{snap.Palette[16 + i * 4 + c]:X2}").ToArray();
        }

        var palettes = new object[]
        {
            new { context = "Overworld", romOffset = 0, palettes = bgPalettes },
            new { context = "Sprite", romOffset = 0, palettes = spritePalettes },
        };

        var json = JsonSerializer.Serialize(new { palettes }, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, json);
    }

    /// <summary>
    /// Renders a screen from the nametable as a PNG for visual verification.
    /// </summary>
    public static void RenderNametablePng(PpuSnapshot snap, string outputPath)
    {
        // Decode nametable0 (32x30 tiles) using pattern table selected by PPUCTRL bit 4
        bool usePT1 = (snap.PpuCtrl & 0x10) != 0;
        var patternTable = usePT1 ? snap.PatternTable1 : snap.PatternTable0;

        // NES system palette RGB values
        var nesPal = NesSystemPalette.Colors;
        int width = 256, height = 240;
        var pixels = new byte[width * height * 4];

        for (int tileRow = 0; tileRow < 30; tileRow++)
        {
            for (int tileCol = 0; tileCol < 32; tileCol++)
            {
                int ntIdx = tileRow * 32 + tileCol;
                byte tileId = snap.Nametable0[ntIdx];

                // Attribute table: byte at offset 0x3C0 + (tileRow/4)*8 + (tileCol/4)
                int attrIdx = 0x3C0 + (tileRow / 4) * 8 + (tileCol / 4);
                byte attrByte = snap.Nametable0[attrIdx];
                int shift = ((tileRow & 2) != 0 ? 4 : 0) + ((tileCol & 2) != 0 ? 2 : 0);
                int paletteIdx = (attrByte >> shift) & 3;

                // Decode tile pixels
                int tileOffset = tileId * 16;
                for (int py = 0; py < 8; py++)
                {
                    byte lo = patternTable[tileOffset + py];
                    byte hi = patternTable[tileOffset + 8 + py];
                    for (int px = 0; px < 8; px++)
                    {
                        int s = 7 - px;
                        int colorIdx = ((lo >> s) & 1) | (((hi >> s) & 1) << 1);
                        byte nesColor = (colorIdx == 0) ? snap.Palette[0] : snap.Palette[paletteIdx * 4 + colorIdx];
                        nesColor &= 0x3F;
                        var (r, g, b) = nesPal[nesColor];
                        int pixelIdx = ((tileRow * 8 + py) * width + (tileCol * 8 + px)) * 4;
                        pixels[pixelIdx] = r;
                        pixels[pixelIdx + 1] = g;
                        pixels[pixelIdx + 2] = b;
                        pixels[pixelIdx + 3] = 255;
                    }
                }
            }
        }

        // Write PNG using ImageSharp
        using var image = SixLabors.ImageSharp.Image.LoadPixelData<SixLabors.ImageSharp.PixelFormats.Rgba32>(pixels, width, height);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        image.SaveAsPng(outputPath);
    }
}
```

- [ ] **Step 2: Create NesSystemPalette helper**

```csharp
// Add to NesEmulator project: a static class with the 64-color NES palette
// (Same RGB values already in TileLookup.cs, extracted to a shared location)
```

- [ ] **Step 3: Write extraction test**

```csharp
// ZeldaDecoder/tests/NesEmulator.Tests/RomExtractorTests.cs
using FluentAssertions;
using NesEmulator.Ppu;

namespace NesEmulator.Tests;

public class RomExtractorTests
{
    [Fact]
    public void Extract_TitleScreen_ProducesTileData()
    {
        var romPath = Path.Combine(FindRepoRoot(), "zelda.nes");
        if (!File.Exists(romPath)) return;

        var rom = File.ReadAllBytes(romPath);
        var extractor = new RomExtractor(rom);

        // Run ~20 frames (enough for Zelda to initialize CHR-RAM)
        var snap = extractor.RunToFrame(20);

        // Pattern tables should have non-zero data (CHR-RAM was written)
        snap.PatternTable0.Any(b => b != 0).Should().BeTrue("Sprite pattern table should have data");
        snap.PatternTable1.Any(b => b != 0).Should().BeTrue("BG pattern table should have data");

        // Palette should have non-zero data
        snap.Palette.Any(b => b != 0).Should().BeTrue("Palette should be loaded");
    }

    [Fact]
    public void Extract_TitleScreen_RendersPng()
    {
        var romPath = Path.Combine(FindRepoRoot(), "zelda.nes");
        if (!File.Exists(romPath)) return;

        var rom = File.ReadAllBytes(romPath);
        var extractor = new RomExtractor(rom);
        var snap = extractor.RunToFrame(20);

        var outputPath = Path.Combine(FindRepoRoot(), "diagnostics", "emulator-title.png");
        RomExtractor.RenderNametablePng(snap, outputPath);
        File.Exists(outputPath).Should().BeTrue();
    }

    private static string FindRepoRoot()
    {
        var dir = Directory.GetCurrentDirectory();
        while (dir != null && !File.Exists(Path.Combine(dir, "zelda.nes")))
            dir = Directory.GetParent(dir)?.FullName;
        return dir ?? ".";
    }
}
```

- [ ] **Step 4: Build, run, and verify the emulator-title.png against examples/TitleScreen.png**

- [ ] **Step 5: Debug any unimplemented opcodes that Zelda hits during boot**

The test will likely throw `NotImplementedException` for opcodes not yet added. Fix by adding the missing opcodes and re-running until 20 frames complete successfully.

- [ ] **Step 6: Commit**

```bash
git commit -m "feat(emulator): RomExtractor — extract tiles, palettes, nametable from emulated PPU"
```

---

## Task 6: Extract game-start screen data and integrate with game engine

**Files:**
- Modify: `ZeldaDecoder/src/NesEmulator/RomExtractor.cs` (add screen extraction methods)
- Modify: `ZeldaDecoder/src/ZeldaDecoder/Program.cs` (add emulator-based extraction command)

This task extends the extractor to capture the game-start screen PPU state (after simulating enough frames to reach gameplay) and exports the nametable as screens.json data. It also exports verified tile/palette data that replaces the broken hardcoded-offset decoder output.

- [ ] **Step 1: Add method to extract nametable as metatile grid**

The nametable contains the 32x30 tile arrangement for the current screen. Each 2x2 block of tiles forms a metatile. Extract the nametable into the 16x15 metatile format, then crop to 16x11 (gameplay area below HUD).

- [ ] **Step 2: Add CLI command to ZeldaDecoder that runs emulator extraction**

Add a new `extract-emu` command to Program.cs that:
1. Creates a `RomExtractor` from the ROM file
2. Runs to the title screen and exports tiles/palettes
3. Renders diagnostic PNGs for comparison against `examples/` reference images

- [ ] **Step 3: Verify emulator output matches reference images**

Compare `diagnostics/emulator-title.png` against `examples/TitleScreen.png`. If they match (same tile patterns, colors, layout), the emulator is working correctly.

- [ ] **Step 4: Export verified game data to replace decoder output**

Replace `ZeldaDecoder/src/ZeldaGame/wwwroot/game-data/graphics/tiles.json` and `palettes.json` with emulator-extracted data.

- [ ] **Step 5: Commit**

```bash
git commit -m "feat(emulator): verified game data extraction, replacing hardcoded-offset decoder"
```

---

## Implementation Notes

### Handling unimplemented opcodes

The Zelda ROM uses most 6502 instructions. When `RunFrames` hits a `NotImplementedException`, add the missing opcode to `Cpu6502.Execute()`. The most common ones Zelda uses beyond load/store/arithmetic:

- `JMP indirect` (0x6C) — with the famous 6502 page-crossing bug
- `BIT` — used extensively for flag checking
- All branch instructions
- `JSR`/`RTS` — subroutine calls
- `RTI` — return from interrupt (NMI handler)

### PPU timing simplification

For data extraction (not real-time rendering), we don't need cycle-accurate PPU timing. We just need:
1. Correct VRAM writes via $2006/$2007
2. Correct OAM DMA via $4014
3. VBlank NMI at scanline 241 (triggers the game's NMI handler which does PPU uploads)

The emulator won't render scanlines — it just tracks writes to PPU VRAM/OAM.

### Simulating input for game-start extraction

To reach the gameplay screen, we need to simulate button presses:
1. Wait for title screen (~60 frames)
2. Press Start
3. Wait for file select (~30 frames)
4. Press A to select slot
5. Navigate name entry and select END
6. Wait for gameplay screen to load (~30 frames)

The input simulation writes to $4016 (controller port). We can fake this by intercepting reads from $4016 and returning the desired button state at the right frame count.
