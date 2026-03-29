namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 34 (BNROM): 32KB PRG bank switching, CHR RAM only.
/// Write to $8000-$FFFF selects the 32KB PRG bank.
/// </summary>
public sealed class BnRomMapper : IMapper
{
    private readonly byte[][] _prgBanks;
    private byte[] _currentPrg;
    private readonly byte[] _chrRam = new byte[0x2000];
    public bool UsesChrRom => false;
    public bool IrqPending => false;

    public BnRomMapper(byte[] prgRom, byte[] chrRom)
    {
        int count = prgRom.Length / 0x8000;
        _prgBanks = new byte[Math.Max(1, count)][];
        for (int i = 0; i < _prgBanks.Length; i++)
        {
            _prgBanks[i] = new byte[0x8000];
            Array.Copy(prgRom, i * 0x8000, _prgBanks[i], 0, Math.Min(0x8000, prgRom.Length - i * 0x8000));
        }
        _currentPrg = _prgBanks[0];
    }

    public byte ReadPrg(ushort addr) => _currentPrg[addr & 0x7FFF];
    public void WritePrg(ushort addr, byte val) => _currentPrg = _prgBanks[val % _prgBanks.Length];
    public byte ReadChr(ushort addr) => _chrRam[addr & 0x1FFF];
    public void WriteChr(ushort addr, byte val) => _chrRam[addr & 0x1FFF] = val;
}
