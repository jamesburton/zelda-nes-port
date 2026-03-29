// ZeldaDecoder/src/NesEmulator/Ppu/Ppu2C02.cs
using System.Runtime.CompilerServices;

namespace NesEmulator.Ppu;

public sealed class Ppu2C02
{
    public readonly byte[] Vram = new byte[0x4000];   // 16KB VRAM (pattern tables + nametables + palettes)
    public readonly byte[] Oam = new byte[256];        // OAM (sprite data)
    public byte OamAddr;

    // Registers
    public byte Ctrl;     // $2000 PPUCTRL
    public byte Mask;     // $2001 PPUMASK
    public byte Status;   // $2002 PPUSTATUS

    // Internal state
    private ushort _vramAddr;
    private ushort _tempAddr;
    private byte _fineX;
    private bool _writeToggle; // false = first write, true = second write
    private byte _dataBuffer;

    public int Scanline { get; set; }
    public int Cycle { get; set; }
    public int FrameCount { get; set; }
    public bool NmiOccurred { get; set; }

    public PpuWriteLog? WriteLog { get; set; }
    public long CpuCycle { get; set; }

    /// <summary>
    /// When set, PPU reads from pattern table ($0000-$1FFF) go through this delegate
    /// instead of the internal VRAM array. Used for CHR ROM mappers.
    /// </summary>
    public Func<ushort, byte>? ChrRead { get; set; }

    /// <summary>
    /// When set, PPU writes to pattern table ($0000-$1FFF) go through this delegate.
    /// </summary>
    public Action<ushort, byte>? ChrWrite { get; set; }

    private bool _sprite0HitThisFrame;

    public byte ReadRegister(ushort addr)
    {
        switch (addr & 7)
        {
            case 2: // PPUSTATUS
                byte status = (byte)(Status & 0xE0);
                Status &= 0x3F; // clear both vblank (bit 7) and sprite 0 hit (bit 6)
                _writeToggle = false;
                return status;
            case 4: // OAMDATA
                return Oam[OamAddr];
            case 7: // PPUDATA
                byte data;
                if (_vramAddr >= 0x3F00)
                    data = ReadVram(_vramAddr); // palette reads are unbuffered
                else
                {
                    data = _dataBuffer;
                    _dataBuffer = ReadVram(_vramAddr);
                }
                _vramAddr += (ushort)((Ctrl & 0x04) != 0 ? 32 : 1);
                return data;
            default:
                return 0;
        }
    }

    public void WriteRegister(ushort addr, byte val)
    {
        switch (addr & 7)
        {
            case 0: // PPUCTRL
                Ctrl = val;
                WriteLog?.Record(new PpuWriteLog.PpuWrite(CpuCycle, PpuWriteLog.WriteType.Register, addr, val));
                break;
            case 1: // PPUMASK
                Mask = val;
                WriteLog?.Record(new PpuWriteLog.PpuWrite(CpuCycle, PpuWriteLog.WriteType.Register, addr, val));
                break;
            case 3: OamAddr = val; break; // OAMADDR
            case 4: // OAMDATA
                WriteLog?.Record(new PpuWriteLog.PpuWrite(CpuCycle, PpuWriteLog.WriteType.OamData, OamAddr, val));
                Oam[OamAddr++] = val;
                break;
            case 5: // PPUSCROLL
                if (!_writeToggle) _fineX = (byte)(val & 0x07);
                _writeToggle = !_writeToggle;
                break;
            case 6: // PPUADDR
                if (!_writeToggle)
                    _tempAddr = (ushort)((_tempAddr & 0x00FF) | ((val & 0x3F) << 8));
                else
                {
                    _tempAddr = (ushort)((_tempAddr & 0xFF00) | val);
                    _vramAddr = _tempAddr;
                }
                _writeToggle = !_writeToggle;
                break;
            case 7: // PPUDATA
            {
                var writeType = (_vramAddr & 0x3FFF) >= 0x3F00
                    ? PpuWriteLog.WriteType.PaletteData
                    : PpuWriteLog.WriteType.VramData;
                WriteLog?.Record(new PpuWriteLog.PpuWrite(CpuCycle, writeType, _vramAddr, val));
                WriteVram(_vramAddr, val);
                _vramAddr += (ushort)((Ctrl & 0x04) != 0 ? 32 : 1);
                break;
            }
        }
    }

    public void OamDma(byte[] page, ushort sourcePage = 0)
    {
        for (int i = 0; i < 256; i++)
        {
            Oam[i] = page[i];
            WriteLog?.Record(new PpuWriteLog.PpuWrite(CpuCycle, PpuWriteLog.WriteType.OamDma,
                (ushort)i, page[i], (ushort)(sourcePage + i)));
        }
    }

    private byte ReadVram(ushort addr)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) return Vram[0x3F00 + (addr & 0x1F)]; // palette mirroring
        if (addr >= 0x3000) addr -= 0x1000; // nametable mirroring
        if (addr < 0x2000 && ChrRead != null) return ChrRead(addr);
        return Vram[addr];
    }

    private void WriteVram(ushort addr, byte val)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) { Vram[0x3F00 + (addr & 0x1F)] = val; return; }
        if (addr >= 0x3000) addr -= 0x1000;
        if (addr < 0x2000 && ChrWrite != null) { ChrWrite(addr, val); return; }
        Vram[addr] = val;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Tick()
    {
        if (++Cycle >= 341)
        {
            Cycle = 0;
            if (++Scanline >= 262)
                Scanline = 0;

            // Only check scanline events at cycle 0 (will be cycle 1 next tick),
            // but we just wrapped — handle events for the NEW scanline at cycle 0.
            // Events fire at cycle 1/2, so defer to the cycle check below.
        }

        // Fast path: most ticks have no events (cycle != 1 and cycle != 2)
        if (Cycle == 1)
        {
            if (Scanline == 241)
            {
                Status |= 0x80; // set vblank
                if ((Ctrl & 0x80) != 0) NmiOccurred = true;
                FrameCount++;
            }
            else if (Scanline == 261) // pre-render scanline
            {
                _sprite0HitThisFrame = false;
                Status &= 0x3F; // clear vblank and sprite 0 hit
            }
        }
        else if (Cycle == 2 && !_sprite0HitThisFrame && Scanline == Oam[0] + 1)
        {
            Status |= 0x40; // sprite 0 hit
            _sprite0HitThisFrame = true;
        }
    }
}
