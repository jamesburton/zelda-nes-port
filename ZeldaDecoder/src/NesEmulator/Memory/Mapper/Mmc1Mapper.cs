// ZeldaDecoder/src/NesEmulator/Memory/Mapper/Mmc1Mapper.cs
using System.Runtime.CompilerServices;

namespace NesEmulator.Memory.Mapper;

public sealed class Mmc1Mapper : IMapper
{
    private readonly byte[][] _prgBanks;
    private readonly int _prgBankCount;
    private readonly byte[] _chrRam = new byte[0x2000]; // 8KB CHR RAM

    // Cached bank pointers — updated only when registers change
    private byte[] _lowBank;   // current $8000-$BFFF bank data
    private byte[] _highBank;  // current $C000-$FFFF bank data

    // MMC1 registers
    private byte _shiftRegister = 0x10;
    private int _writeCount;

    private byte _control;    // reg 0: mirroring, PRG mode, CHR mode
    private byte _chrBank0;   // reg 1
    private byte _chrBank1;   // reg 2
    private byte _prgBank;    // reg 3

    // Public read-only accessors for analysis
    public byte Control => _control;
    public byte ChrBank0 => _chrBank0;
    public byte ChrBank1 => _chrBank1;
    public byte PrgBank => _prgBank;
    public int PrgBankCount => _prgBankCount;
    public bool IrqPending => false;
    public bool UsesChrRom => false; // MMC1 games like Zelda use CHR RAM

    public Mmc1Mapper(byte[] prgRom) : this(prgRom, Array.Empty<byte>()) { }

    public Mmc1Mapper(byte[] prgRom, byte[] chrRom)
    {
        _prgBankCount = prgRom.Length / 0x4000;
        _prgBanks = new byte[_prgBankCount][];
        for (int i = 0; i < _prgBankCount; i++)
        {
            _prgBanks[i] = new byte[0x4000];
            Array.Copy(prgRom, i * 0x4000, _prgBanks[i], 0, 0x4000);
        }
        _control = 0x0C; // PRG mode 3 (fix last bank at $C000)
        _lowBank = _prgBanks[0];
        _highBank = _prgBanks[_prgBankCount - 1];
        if (chrRom.Length > 0)
            Array.Copy(chrRom, 0, _chrRam, 0, Math.Min(chrRom.Length, 0x2000));
        UpdateBankPointers();
    }

    public void WritePrg(ushort addr, byte val) => WriteSerial(addr, val);

    public void WriteSerial(ushort addr, byte val)
    {
        if ((val & 0x80) != 0)
        {
            _shiftRegister = 0x10;
            _writeCount = 0;
            _control |= 0x0C;
            UpdateBankPointers();
            return;
        }

        _shiftRegister = (byte)((_shiftRegister >> 1) | ((val & 1) << 4));
        _writeCount++;

        if (_writeCount == 5)
        {
            int reg = (addr >> 13) & 3; // bits 14-13 select register
            switch (reg)
            {
                case 0: _control = _shiftRegister; break;
                case 1: _chrBank0 = _shiftRegister; break;
                case 2: _chrBank1 = _shiftRegister; break;
                case 3: _prgBank = (byte)(_shiftRegister & 0x0F); break;
            }
            _shiftRegister = 0x10;
            _writeCount = 0;
            UpdateBankPointers();
        }
    }

    private void UpdateBankPointers()
    {
        int prgMode = (_control >> 2) & 3;
        int lowIdx, highIdx;
        switch (prgMode)
        {
            case 0:
            case 1:
                lowIdx = (_prgBank & 0xFE) % _prgBankCount;
                highIdx = ((_prgBank & 0xFE) | 1) % _prgBankCount;
                break;
            case 2:
                lowIdx = 0;
                highIdx = _prgBank % _prgBankCount;
                break;
            default: // case 3
                lowIdx = _prgBank % _prgBankCount;
                highIdx = _prgBankCount - 1;
                break;
        }
        _lowBank = _prgBanks[lowIdx];
        _highBank = _prgBanks[highIdx];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadPrg(ushort addr) =>
        addr < 0xC000 ? _lowBank[addr & 0x3FFF] : _highBank[addr & 0x3FFF];

    public byte ReadChr(ushort addr) => _chrRam[addr & 0x1FFF];

    public void WriteChr(ushort addr, byte val) => _chrRam[addr & 0x1FFF] = val;
}
