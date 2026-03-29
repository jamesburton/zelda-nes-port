// ZeldaDecoder/src/NesEmulator/Memory/MemoryBus.cs
using System.Runtime.CompilerServices;
using NesEmulator.Memory.Mapper;
using NesEmulator.Ppu;

namespace NesEmulator.Memory;

public sealed class MemoryBus
{
    private readonly byte[] _ram = new byte[0x800]; // 2KB internal RAM
    private readonly byte[] _sram = new byte[0x2000]; // 8KB SRAM
    public readonly Ppu2C02 Ppu;
    public readonly Mmc1Mapper Mapper;

    // Controller 1 state: bit 0=A, 1=B, 2=Select, 3=Start, 4=Up, 5=Down, 6=Left, 7=Right
    public byte ControllerState;
    private byte _controllerShift;
    private bool _controllerStrobe;

    public MemoryWatch? Watch { get; set; }
    public ushort CurrentPC { get; set; }

    public long CpuCycle
    {
        get => Ppu.CpuCycle;
        set => Ppu.CpuCycle = value;
    }

    public MemoryBus(Ppu2C02 ppu, Mmc1Mapper mapper)
    {
        Ppu = ppu;
        Mapper = mapper;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte Read(ushort addr)
    {
        // Ordered by frequency: PRG ROM reads (instruction fetch) are most common
        if (addr >= 0x8000)
        {
            byte value = Mapper.ReadPrg(addr);
            if (Watch != null) Watch.OnAccess(Ppu.CpuCycle, addr, value, false, CurrentPC);
            return value;
        }
        if (addr < 0x2000)
        {
            byte value = _ram[addr & 0x7FF];
            if (Watch != null) Watch.OnAccess(Ppu.CpuCycle, addr, value, false, CurrentPC);
            return value;
        }
        return ReadSlow(addr);
    }

    private byte ReadSlow(ushort addr)
    {
        byte value;
        if (addr < 0x4000) value = Ppu.ReadRegister(addr);
        else if (addr == 0x4016)
        {
            if (_controllerStrobe)
            {
                value = (byte)(ControllerState & 1);
            }
            else
            {
                byte bit = (byte)(_controllerShift & 1);
                _controllerShift >>= 1;
                value = bit;
            }
        }
        else if (addr < 0x4020) value = 0;
        else if (addr >= 0x6000) value = _sram[addr - 0x6000]; // addr < 0x8000 guaranteed (handled above)
        else value = 0;

        if (Watch != null) Watch.OnAccess(Ppu.CpuCycle, addr, value, false, CurrentPC);
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write(ushort addr, byte val)
    {
        if (Watch != null) Watch.OnAccess(Ppu.CpuCycle, addr, val, true, CurrentPC);
        if (addr < 0x2000) { _ram[addr & 0x7FF] = val; return; }
        if (addr >= 0x8000) { Mapper.WriteSerial(addr, val); return; }
        WriteSlow(addr, val);
    }

    private void WriteSlow(ushort addr, byte val)
    {
        if (addr < 0x4000) { Ppu.WriteRegister(addr, val); return; }
        if (addr == 0x4014) // OAM DMA
        {
            var page = new byte[256];
            ushort baseAddr = (ushort)(val << 8);
            for (int i = 0; i < 256; i++) page[i] = Read((ushort)(baseAddr + i));
            Ppu.OamDma(page, baseAddr);
            return;
        }
        if (addr == 0x4016)
        {
            bool newStrobe = (val & 1) != 0;
            if (_controllerStrobe && !newStrobe)
            {
                _controllerShift = ControllerState;
            }
            _controllerStrobe = newStrobe;
            return;
        }
        if (addr < 0x4020) return;
        if (addr >= 0x6000) { _sram[addr - 0x6000] = val; return; } // addr < 0x8000 guaranteed
    }
}
