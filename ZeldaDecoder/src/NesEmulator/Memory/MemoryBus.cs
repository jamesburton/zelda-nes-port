// ZeldaDecoder/src/NesEmulator/Memory/MemoryBus.cs
using NesEmulator.Memory.Mapper;
using NesEmulator.Ppu;

namespace NesEmulator.Memory;

public sealed class MemoryBus
{
    private readonly byte[] _ram = new byte[0x800]; // 2KB internal RAM
    private readonly byte[] _sram = new byte[0x2000]; // 8KB SRAM
    public readonly Ppu2C02 Ppu;
    public readonly Mmc1Mapper Mapper;

    public MemoryBus(Ppu2C02 ppu, Mmc1Mapper mapper)
    {
        Ppu = ppu;
        Mapper = mapper;
    }

    public byte Read(ushort addr)
    {
        if (addr < 0x2000) return _ram[addr & 0x7FF];
        if (addr < 0x4000) return Ppu.ReadRegister(addr);
        if (addr < 0x4020) return 0; // APU/IO - return 0 for now
        if (addr >= 0x6000 && addr < 0x8000) return _sram[addr - 0x6000];
        if (addr >= 0x8000) return Mapper.ReadPrg(addr);
        return 0;
    }

    public void Write(ushort addr, byte val)
    {
        if (addr < 0x2000) { _ram[addr & 0x7FF] = val; return; }
        if (addr < 0x4000) { Ppu.WriteRegister(addr, val); return; }
        if (addr == 0x4014) // OAM DMA
        {
            var page = new byte[256];
            ushort baseAddr = (ushort)(val << 8);
            for (int i = 0; i < 256; i++) page[i] = Read((ushort)(baseAddr + i));
            Ppu.OamDma(page);
            return;
        }
        if (addr < 0x4020) return; // APU/IO - ignore for now
        if (addr >= 0x6000 && addr < 0x8000) { _sram[addr - 0x6000] = val; return; }
        if (addr >= 0x8000) { Mapper.WriteSerial(addr, val); return; }
    }
}
