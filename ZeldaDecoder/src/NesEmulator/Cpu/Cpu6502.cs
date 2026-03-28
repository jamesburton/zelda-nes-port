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
