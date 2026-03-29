namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 71 (Camerica/Codemasters): 16KB PRG bank switching.
/// Write to $C000-$FFFF selects 16KB bank at $8000-$BFFF.
/// Last 16KB bank is fixed at $C000-$FFFF.
/// CHR RAM only.
/// </summary>
public sealed class CamericaMapper : IMapper
{
    private readonly byte[][] _prgBanks;
    private byte[] _lowBank;
    private readonly byte[] _highBank;
    private readonly byte[] _chrRam = new byte[0x2000];
    public bool UsesChrRom => false;
    public bool IrqPending => false;

    public CamericaMapper(byte[] prgRom, byte[] chrRom)
    {
        int count = prgRom.Length / 0x4000;
        _prgBanks = new byte[count][];
        for (int i = 0; i < count; i++)
        {
            _prgBanks[i] = new byte[0x4000];
            Array.Copy(prgRom, i * 0x4000, _prgBanks[i], 0, 0x4000);
        }
        _lowBank = _prgBanks[0];
        _highBank = _prgBanks[count - 1];
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public byte ReadPrg(ushort addr) => addr < 0xC000 ? _lowBank[addr & 0x3FFF] : _highBank[addr & 0x3FFF];

    public void WritePrg(ushort addr, byte val)
    {
        if (addr >= 0xC000)
            _lowBank = _prgBanks[val % _prgBanks.Length];
    }

    public byte ReadChr(ushort addr) => _chrRam[addr & 0x1FFF];
    public void WriteChr(ushort addr, byte val) => _chrRam[addr & 0x1FFF] = val;
}
