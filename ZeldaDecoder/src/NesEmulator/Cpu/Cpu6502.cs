// ZeldaDecoder/src/NesEmulator/Cpu/Cpu6502.cs
using System.Runtime.CompilerServices;
using NesEmulator.Memory;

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

    // Memory interface — direct MemoryBus reference avoids delegate invocation overhead
    private readonly MemoryBus? _bus;
    private readonly Func<ushort, byte>? _readFn;
    private readonly Action<ushort, byte>? _writeFn;

    public long CycleCount { get; private set; }

    public ExecutionTrace? Trace { get; set; }
    public Breakpoints? Breakpoints { get; set; }
    public CallGraph? CallGraph { get; set; }
    public bool BreakpointHit { get; private set; }

    /// <summary>Direct MemoryBus constructor — no delegate overhead on the hot path.</summary>
    public Cpu6502(MemoryBus bus)
    {
        _bus = bus;
        SP = 0xFD;
        P = StatusFlags.Unused | StatusFlags.Interrupt;
    }

    /// <summary>Delegate-based constructor for tests and backward compatibility.</summary>
    public Cpu6502(Func<ushort, byte> read, Action<ushort, byte> write)
    {
        _readFn = read;
        _writeFn = write;
        SP = 0xFD;
        P = StatusFlags.Unused | StatusFlags.Interrupt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte Read(ushort addr) => _bus != null ? _bus.Read(addr) : _readFn!(addr);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write(ushort addr, byte val) { if (_bus != null) _bus.Write(addr, val); else _writeFn!(addr, val); }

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
        ushort startPC = PC;

        if (Breakpoints != null && Breakpoints.ShouldBreak(startPC))
        {
            BreakpointHit = true;
            return;
        }
        BreakpointHit = false;

        byte opcode = Read(PC++);

        if (Trace?.Enabled == true)
        {
            int len = GetInstructionLength(opcode);
            byte? op1 = len >= 2 ? Read((ushort)(startPC + 1)) : null;
            byte? op2 = len >= 3 ? Read((ushort)(startPC + 2)) : null;
            Trace.Record(new ExecutionTrace.TraceEntry(CycleCount, startPC, opcode, op1, op2, A, X, Y, SP, P));
        }

        Execute(opcode, startPC);
    }

    // Returns the total byte length (1, 2, or 3) for each opcode.
    // 1 = implied/accumulator, 2 = immediate/zeropage/zeropage-indexed/relative, 3 = absolute/absolute-indexed/indirect
    private static readonly byte[] _instructionLengths = new byte[256]
    {
        // 0x00-0x0F
        2, 2, 1, 1,  1, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0x10-0x1F
        2, 2, 1, 1,  1, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0x20-0x2F
        3, 2, 1, 1,  2, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0x30-0x3F
        2, 2, 1, 1,  1, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0x40-0x4F
        1, 2, 1, 1,  1, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0x50-0x5F
        2, 2, 1, 1,  1, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0x60-0x6F
        1, 2, 1, 1,  1, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0x70-0x7F
        2, 2, 1, 1,  1, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0x80-0x8F
        1, 2, 1, 1,  2, 2, 2, 1,  1, 1, 1, 1,  3, 3, 3, 1,
        // 0x90-0x9F
        2, 2, 1, 1,  2, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0xA0-0xAF
        2, 2, 2, 1,  2, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0xB0-0xBF
        2, 2, 1, 1,  2, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0xC0-0xCF
        2, 2, 1, 1,  2, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0xD0-0xDF
        2, 2, 1, 1,  1, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
        // 0xE0-0xEF
        2, 2, 1, 1,  2, 2, 2, 1,  1, 2, 1, 1,  3, 3, 3, 1,
        // 0xF0-0xFF
        2, 2, 1, 1,  1, 2, 2, 1,  1, 3, 1, 1,  3, 3, 3, 1,
    };

    private static int GetInstructionLength(byte opcode) => _instructionLengths[opcode];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

    private void Execute(byte opcode, ushort callerPC = 0)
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

            // BRK
            case 0x00:
                PC++; // skip padding byte
                Push((byte)(PC >> 8));
                Push((byte)(PC & 0xFF));
                Push((byte)(P | StatusFlags.Break | StatusFlags.Unused));
                P |= StatusFlags.Interrupt;
                PC = (ushort)(Read(0xFFFE) | (Read(0xFFFF) << 8));
                break;

            // NOP
            case 0xEA: break;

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

            // Stack
            case 0x48: Push(A); break;                                    // PHA
            case 0x68: A = Pull(); SetZN(A); break;                       // PLA
            case 0x08: Push((byte)(P | StatusFlags.Break | StatusFlags.Unused)); break; // PHP
            case 0x28: P = (StatusFlags)(Pull() & ~0x10) | StatusFlags.Unused; break;  // PLP

            // JSR, RTS, RTI
            case 0x20: { var a = Absolute(); Push((byte)((PC - 1) >> 8)); Push((byte)(PC - 1)); CallGraph?.RecordCall(CycleCount, callerPC, a); PC = a; } break;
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

            default:
                throw new NotImplementedException($"Opcode 0x{opcode:X2} not implemented at PC=0x{(PC - 1):X4}");
        }
    }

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

    private void Branch(bool condition)
    {
        sbyte offset = (sbyte)Read(PC++);
        if (condition) PC = (ushort)(PC + offset);
    }

    public void Push(byte val) => Write((ushort)(0x0100 + SP--), val);
    public byte Pull() => Read((ushort)(0x0100 + ++SP));
}
