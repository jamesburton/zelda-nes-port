namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 7 (AxROM): 32KB PRG bank switching, single-screen mirroring.
/// Write to $8000-$FFFF: bits 0-2 select 32KB PRG bank, bit 4 selects nametable.
/// </summary>
public sealed class AxRomMapper : IMapper
{
    private readonly byte[][] _prgBanks;
    private readonly int _prgBankCount;
    private readonly byte[] _chrRam = new byte[0x2000];
    private byte[] _currentBank;

    public bool IrqPending => false;
    public bool UsesChrRom => false;

    /// <summary>
    /// Selected single-screen nametable (0 or 1).
    /// </summary>
    public int NametableSelect { get; private set; }

    public AxRomMapper(byte[] prgRom, byte[] chrRom)
    {
        _prgBankCount = Math.Max(1, prgRom.Length / 0x8000);
        _prgBanks = new byte[_prgBankCount][];
        for (int i = 0; i < _prgBankCount; i++)
        {
            _prgBanks[i] = new byte[0x8000];
            int srcLen = Math.Min(0x8000, prgRom.Length - i * 0x8000);
            if (srcLen > 0)
                Array.Copy(prgRom, i * 0x8000, _prgBanks[i], 0, srcLen);
        }
        _currentBank = _prgBanks[0];
    }

    public byte ReadPrg(ushort addr) => _currentBank[addr & 0x7FFF];

    public void WritePrg(ushort addr, byte val)
    {
        int bank = (val & 0x07) % _prgBankCount;
        _currentBank = _prgBanks[bank];
        NametableSelect = (val >> 4) & 1;
    }

    public byte ReadChr(ushort addr) => _chrRam[addr & 0x1FFF];

    public void WriteChr(ushort addr, byte val) => _chrRam[addr & 0x1FFF] = val;
}
