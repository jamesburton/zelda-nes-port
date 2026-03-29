namespace NesEmulator.Memory.Mapper;

/// <summary>
/// Mapper 4 (MMC3): Complex PRG/CHR switching with scanline counter IRQ.
/// 8 bank registers. PRG: two switchable 8KB + two fixed 8KB.
/// CHR: six switchable 1KB/2KB banks.
/// </summary>
public sealed class Mmc3Mapper : IMapper
{
    private readonly byte[] _prgRom;
    private readonly byte[] _chrData;
    private readonly int _prgBankCount8K;
    private readonly int _chrBankCount1K;
    private readonly bool _usesChrRom;

    // Bank select register ($8000)
    private int _bankSelect;
    private bool _prgMode; // false: $8000 switchable, $C000 fixed; true: $8000 fixed, $C000 switchable
    private bool _chrA12Inversion; // false: 2KB at $0000, 1KB at $1000; true: reversed

    // 8 bank registers (R0-R7)
    private readonly int[] _bankRegisters = new int[8];

    // IRQ
    private byte _irqLatch;
    private byte _irqCounter;
    private bool _irqEnabled;
    private bool _irqPending;
    private bool _irqReload;

    // Precomputed bank offsets for fast reads
    private int _prgBank0Offset;
    private int _prgBank1Offset;
    private int _prgBank2Offset;
    private int _prgBank3Offset;
    private readonly int[] _chrBankOffsets = new int[8]; // 8 x 1KB banks

    public bool IrqPending => _irqPending;
    public bool UsesChrRom => _usesChrRom;

    public Mmc3Mapper(byte[] prgRom, byte[] chrRom)
    {
        _prgRom = prgRom;
        _prgBankCount8K = prgRom.Length / 0x2000;
        _usesChrRom = chrRom.Length > 0;
        _chrData = _usesChrRom ? chrRom : new byte[0x2000]; // CHR RAM fallback
        _chrBankCount1K = Math.Max(1, _chrData.Length / 0x400);

        UpdatePrgBanks();
        UpdateChrBanks();
    }

    public byte ReadPrg(ushort addr)
    {
        int offset = addr switch
        {
            < 0xA000 => _prgBank0Offset + (addr & 0x1FFF),
            < 0xC000 => _prgBank1Offset + (addr & 0x1FFF),
            < 0xE000 => _prgBank2Offset + (addr & 0x1FFF),
            _        => _prgBank3Offset + (addr & 0x1FFF),
        };
        return _prgRom[offset % _prgRom.Length];
    }

    public void WritePrg(ushort addr, byte val)
    {
        bool isEven = (addr & 1) == 0;
        switch (addr & 0xE000)
        {
            case 0x8000:
                if (isEven)
                {
                    _bankSelect = val & 0x07;
                    _prgMode = (val & 0x40) != 0;
                    _chrA12Inversion = (val & 0x80) != 0;
                    UpdatePrgBanks();
                    UpdateChrBanks();
                }
                else
                {
                    _bankRegisters[_bankSelect] = val;
                    if (_bankSelect <= 5)
                        UpdateChrBanks();
                    else
                        UpdatePrgBanks();
                }
                break;

            case 0xA000:
                if (isEven)
                {
                    // Mirroring: val & 1 -> 0=vertical, 1=horizontal
                    // (mirroring not fully implemented in this PPU)
                }
                else
                {
                    // PRG RAM protect — ignored for now
                }
                break;

            case 0xC000:
                if (isEven)
                    _irqLatch = val;
                else
                {
                    _irqCounter = 0;
                    _irqReload = true;
                }
                break;

            case 0xE000:
                if (isEven)
                {
                    _irqEnabled = false;
                    _irqPending = false;
                }
                else
                {
                    _irqEnabled = true;
                }
                break;
        }
    }

    public byte ReadChr(ushort addr)
    {
        int bank1K = (addr >> 10) & 7;
        int offset = _chrBankOffsets[bank1K] + (addr & 0x3FF);
        return _chrData[offset % _chrData.Length];
    }

    public void WriteChr(ushort addr, byte val)
    {
        if (!_usesChrRom)
            _chrData[addr & 0x1FFF] = val;
    }

    public void ScanlineTick()
    {
        if (_irqCounter == 0 || _irqReload)
        {
            _irqCounter = _irqLatch;
            _irqReload = false;
        }
        else
        {
            _irqCounter--;
        }

        if (_irqCounter == 0 && _irqEnabled)
        {
            _irqPending = true;
        }
    }

    private void UpdatePrgBanks()
    {
        int r6 = _bankRegisters[6] % _prgBankCount8K;
        int r7 = _bankRegisters[7] % _prgBankCount8K;
        int secondLast = (_prgBankCount8K - 2) % _prgBankCount8K;
        int last = (_prgBankCount8K - 1) % _prgBankCount8K;

        if (!_prgMode)
        {
            // Mode 0: $8000=R6, $A000=R7, $C000=second-last, $E000=last
            _prgBank0Offset = r6 * 0x2000;
            _prgBank1Offset = r7 * 0x2000;
            _prgBank2Offset = secondLast * 0x2000;
            _prgBank3Offset = last * 0x2000;
        }
        else
        {
            // Mode 1: $8000=second-last, $A000=R7, $C000=R6, $E000=last
            _prgBank0Offset = secondLast * 0x2000;
            _prgBank1Offset = r7 * 0x2000;
            _prgBank2Offset = r6 * 0x2000;
            _prgBank3Offset = last * 0x2000;
        }
    }

    private void UpdateChrBanks()
    {
        int r0 = _bankRegisters[0] & 0xFE; // 2KB bank (bit 0 ignored)
        int r1 = _bankRegisters[1] & 0xFE;
        int r2 = _bankRegisters[2];
        int r3 = _bankRegisters[3];
        int r4 = _bankRegisters[4];
        int r5 = _bankRegisters[5];

        if (!_chrA12Inversion)
        {
            // 2KB at $0000, $0800; 1KB at $1000, $1400, $1800, $1C00
            _chrBankOffsets[0] = (r0 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[1] = ((r0 + 1) % _chrBankCount1K) * 0x400;
            _chrBankOffsets[2] = (r1 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[3] = ((r1 + 1) % _chrBankCount1K) * 0x400;
            _chrBankOffsets[4] = (r2 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[5] = (r3 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[6] = (r4 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[7] = (r5 % _chrBankCount1K) * 0x400;
        }
        else
        {
            // 1KB at $0000, $0400, $0800, $0C00; 2KB at $1000, $1800
            _chrBankOffsets[0] = (r2 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[1] = (r3 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[2] = (r4 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[3] = (r5 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[4] = (r0 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[5] = ((r0 + 1) % _chrBankCount1K) * 0x400;
            _chrBankOffsets[6] = (r1 % _chrBankCount1K) * 0x400;
            _chrBankOffsets[7] = ((r1 + 1) % _chrBankCount1K) * 0x400;
        }
    }
}
