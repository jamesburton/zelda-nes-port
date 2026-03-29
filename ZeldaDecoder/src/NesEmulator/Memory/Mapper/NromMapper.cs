namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 0 (NROM): No bank switching.
/// 16KB or 32KB PRG ROM mapped directly.
/// CHR ROM (8KB) or CHR RAM if no CHR ROM.
/// </summary>
public sealed class NromMapper : IMapper
{
    private readonly byte[] _prgRom;
    private readonly byte[] _chrData;
    private readonly bool _is32K;
    private readonly bool _usesChrRom;

    public bool IrqPending => false;
    public bool UsesChrRom => _usesChrRom;

    public NromMapper(byte[] prgRom, byte[] chrRom)
    {
        _prgRom = prgRom;
        _is32K = prgRom.Length > 0x4000;
        _usesChrRom = chrRom.Length > 0;
        _chrData = _usesChrRom ? chrRom : new byte[0x2000]; // 8KB CHR RAM
    }

    public byte ReadPrg(ushort addr)
    {
        int offset = addr - 0x8000;
        if (!_is32K)
            offset &= 0x3FFF; // mirror 16KB
        return _prgRom[offset];
    }

    public void WritePrg(ushort addr, byte val)
    {
        // No-op: NROM has no mapper registers
    }

    public byte ReadChr(ushort addr) => _chrData[addr & 0x1FFF];

    public void WriteChr(ushort addr, byte val)
    {
        if (!_usesChrRom)
            _chrData[addr & 0x1FFF] = val; // CHR RAM is writable
    }
}
