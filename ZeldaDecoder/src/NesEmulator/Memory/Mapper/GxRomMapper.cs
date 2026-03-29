namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 66 (GxROM): Combined PRG+CHR bank switching.
/// Write to $8000-$FFFF: bits 4-5 = PRG bank (32KB), bits 0-1 = CHR bank (8KB).
/// </summary>
public sealed class GxRomMapper : IMapper
{
    private readonly byte[][] _prgBanks;
    private readonly byte[][] _chrBanks;
    private byte[] _currentPrg;
    private byte[] _currentChr;
    public bool UsesChrRom => _chrBanks.Length > 0;
    public bool IrqPending => false;

    public GxRomMapper(byte[] prgRom, byte[] chrRom)
    {
        int prgCount = Math.Max(1, prgRom.Length / 0x8000);
        _prgBanks = new byte[prgCount][];
        for (int i = 0; i < prgCount; i++)
        {
            _prgBanks[i] = new byte[0x8000];
            Array.Copy(prgRom, i * 0x8000, _prgBanks[i], 0, Math.Min(0x8000, prgRom.Length - i * 0x8000));
        }
        _currentPrg = _prgBanks[0];

        if (chrRom.Length > 0)
        {
            int chrCount = chrRom.Length / 0x2000;
            _chrBanks = new byte[chrCount][];
            for (int i = 0; i < chrCount; i++)
            {
                _chrBanks[i] = new byte[0x2000];
                Array.Copy(chrRom, i * 0x2000, _chrBanks[i], 0, 0x2000);
            }
            _currentChr = _chrBanks[0];
        }
        else
        {
            _chrBanks = Array.Empty<byte[]>();
            _currentChr = new byte[0x2000];
        }
    }

    public byte ReadPrg(ushort addr) => _currentPrg[addr & 0x7FFF];

    public void WritePrg(ushort addr, byte val)
    {
        int prgBank = (val >> 4) & 0x03;
        int chrBank = val & 0x03;
        _currentPrg = _prgBanks[prgBank % _prgBanks.Length];
        if (_chrBanks.Length > 0)
            _currentChr = _chrBanks[chrBank % _chrBanks.Length];
    }

    public byte ReadChr(ushort addr) => _currentChr[addr & 0x1FFF];
    public void WriteChr(ushort addr, byte val) { if (_chrBanks.Length == 0) _currentChr[addr & 0x1FFF] = val; }
}
