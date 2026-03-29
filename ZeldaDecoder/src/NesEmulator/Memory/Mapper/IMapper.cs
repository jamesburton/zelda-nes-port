namespace NesEmulator.Memory.Mapper;

public interface IMapper
{
    byte ReadPrg(ushort addr);
    void WritePrg(ushort addr, byte val);
    byte ReadChr(ushort addr);
    void WriteChr(ushort addr, byte val);
    bool IrqPending { get; }
    void ScanlineTick() { } // for MMC3 scanline counter
    bool UsesChrRom { get; } // true if mapper has CHR ROM (not CHR RAM)
}
