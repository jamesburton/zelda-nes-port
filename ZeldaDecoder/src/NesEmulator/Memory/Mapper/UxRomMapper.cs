namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 2 (UxROM): PRG bank switching.
/// Write to $8000-$FFFF selects 16KB bank at $8000. Last bank fixed at $C000.
/// 8KB CHR RAM (no CHR ROM).
/// </summary>
public sealed class UxRomMapper : IMapper
{
    private readonly byte[][] _prgBanks;
    private readonly int _prgBankCount;
    private readonly byte[] _chrRam = new byte[0x2000];
    private byte[] _switchableBank;
    private readonly byte[] _fixedBank;

    public bool IrqPending => false;
    public bool UsesChrRom => false;

    public UxRomMapper(byte[] prgRom, byte[] chrRom)
    {
        _prgBankCount = prgRom.Length / 0x4000;
        _prgBanks = new byte[_prgBankCount][];
        for (int i = 0; i < _prgBankCount; i++)
        {
            _prgBanks[i] = new byte[0x4000];
            Array.Copy(prgRom, i * 0x4000, _prgBanks[i], 0, 0x4000);
        }
        _switchableBank = _prgBanks[0];
        _fixedBank = _prgBanks[_prgBankCount - 1];
    }

    public byte ReadPrg(ushort addr) =>
        addr < 0xC000 ? _switchableBank[addr & 0x3FFF] : _fixedBank[addr & 0x3FFF];

    public void WritePrg(ushort addr, byte val)
    {
        int bank = val % _prgBankCount;
        _switchableBank = _prgBanks[bank];
    }

    public byte ReadChr(ushort addr) => _chrRam[addr & 0x1FFF];

    public void WriteChr(ushort addr, byte val) => _chrRam[addr & 0x1FFF] = val;
}
