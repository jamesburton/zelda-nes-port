// ZeldaDecoder/src/NesEmulator/Memory/Mapper/Mmc1Mapper.cs
namespace NesEmulator.Memory.Mapper;

public sealed class Mmc1Mapper
{
    private readonly byte[][] _prgBanks;
    private readonly int _prgBankCount;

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

    public Mmc1Mapper(byte[] prgRom)
    {
        _prgBankCount = prgRom.Length / 0x4000;
        _prgBanks = new byte[_prgBankCount][];
        for (int i = 0; i < _prgBankCount; i++)
        {
            _prgBanks[i] = new byte[0x4000];
            Array.Copy(prgRom, i * 0x4000, _prgBanks[i], 0, 0x4000);
        }
        _control = 0x0C; // PRG mode 3 (fix last bank at $C000)
    }

    public void WriteSerial(ushort addr, byte val)
    {
        if ((val & 0x80) != 0)
        {
            _shiftRegister = 0x10;
            _writeCount = 0;
            _control |= 0x0C;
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
        }
    }

    public byte ReadPrg(ushort addr)
    {
        int prgMode = (_control >> 2) & 3;
        int bank;
        if (addr < 0xC000)
        {
            bank = prgMode switch
            {
                0 or 1 => _prgBank & 0xFE,          // 32KB mode: even bank at $8000
                2 => 0,                               // Fix first bank at $8000
                3 => _prgBank % _prgBankCount,        // Switchable at $8000
                _ => 0
            };
        }
        else
        {
            bank = prgMode switch
            {
                0 or 1 => (_prgBank & 0xFE) | 1,     // 32KB mode: odd bank at $C000
                2 => _prgBank % _prgBankCount,        // Switchable at $C000
                3 => _prgBankCount - 1,               // Fix last bank at $C000
                _ => _prgBankCount - 1
            };
        }
        bank %= _prgBankCount;
        return _prgBanks[bank][addr & 0x3FFF];
    }
}
