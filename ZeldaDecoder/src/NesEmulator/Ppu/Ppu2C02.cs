// ZeldaDecoder/src/NesEmulator/Ppu/Ppu2C02.cs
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

    public byte ReadRegister(ushort addr)
    {
        switch (addr & 7)
        {
            case 2: // PPUSTATUS
                byte status = (byte)(Status & 0xE0);
                Status &= 0x7F; // clear vblank flag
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
            case 0: Ctrl = val; break;   // PPUCTRL
            case 1: Mask = val; break;   // PPUMASK
            case 3: OamAddr = val; break; // OAMADDR
            case 4: Oam[OamAddr++] = val; break; // OAMDATA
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
                WriteVram(_vramAddr, val);
                _vramAddr += (ushort)((Ctrl & 0x04) != 0 ? 32 : 1);
                break;
        }
    }

    public void OamDma(byte[] page)
    {
        Array.Copy(page, 0, Oam, 0, 256);
    }

    private byte ReadVram(ushort addr)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) return Vram[0x3F00 + (addr & 0x1F)]; // palette mirroring
        if (addr >= 0x3000) addr -= 0x1000; // nametable mirroring
        return Vram[addr];
    }

    private void WriteVram(ushort addr, byte val)
    {
        addr &= 0x3FFF;
        if (addr >= 0x3F00) { Vram[0x3F00 + (addr & 0x1F)] = val; return; }
        if (addr >= 0x3000) addr -= 0x1000;
        Vram[addr] = val;
    }

    public void Tick()
    {
        Cycle++;
        if (Cycle >= 341) { Cycle = 0; Scanline++; }
        if (Scanline == 241 && Cycle == 1)
        {
            Status |= 0x80; // set vblank
            if ((Ctrl & 0x80) != 0) NmiOccurred = true;
            FrameCount++;
        }
        if (Scanline >= 262) { Scanline = 0; }
    }
}
