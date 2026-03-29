namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 3 (CNROM): CHR bank switching.
/// Write to $8000-$FFFF selects 8KB CHR bank.
/// PRG is 16KB or 32KB with no switching.
/// </summary>
public sealed class CnRomMapper : IMapper
{
    private readonly byte[] _prgRom;
    private readonly byte[][] _chrBanks;
    private readonly int _chrBankCount;
    private readonly bool _is32K;
    private byte[] _currentChrBank;

    public bool IrqPending => false;
    public bool UsesChrRom => true;

    public CnRomMapper(byte[] prgRom, byte[] chrRom)
    {
        _prgRom = prgRom;
        _is32K = prgRom.Length > 0x4000;

        _chrBankCount = Math.Max(1, chrRom.Length / 0x2000);
        _chrBanks = new byte[_chrBankCount][];
        for (int i = 0; i < _chrBankCount; i++)
        {
            _chrBanks[i] = new byte[0x2000];
            int srcLen = Math.Min(0x2000, chrRom.Length - i * 0x2000);
            if (srcLen > 0)
                Array.Copy(chrRom, i * 0x2000, _chrBanks[i], 0, srcLen);
        }
        _currentChrBank = _chrBanks[0];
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
        int bank = val % _chrBankCount;
        _currentChrBank = _chrBanks[bank];
    }

    public byte ReadChr(ushort addr) => _currentChrBank[addr & 0x1FFF];

    public void WriteChr(ushort addr, byte val)
    {
        // CHR ROM is read-only
    }
}
