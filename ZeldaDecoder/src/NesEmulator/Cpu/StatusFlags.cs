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
