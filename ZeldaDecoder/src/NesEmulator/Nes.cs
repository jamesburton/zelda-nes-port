// ZeldaDecoder/src/NesEmulator/Nes.cs
using NesEmulator.Cpu;
using NesEmulator.Memory;
using NesEmulator.Memory.Mapper;
using NesEmulator.Ppu;

namespace NesEmulator;

/// <summary>
/// Top-level NES system: loads an iNES ROM, wires CPU + PPU + Mapper, runs frames.
/// </summary>
public sealed class Nes
{
    public Cpu6502 Cpu { get; }
    public Ppu2C02 Ppu { get; }
    public MemoryBus Bus { get; }
    public IMapper Mapper { get; }
    public PpuWriteLog PpuLog { get; }
    public ExecutionTrace Trace => Cpu.Trace!;
    public Breakpoints Breakpoints => Cpu.Breakpoints!;
    public MemoryWatch MemoryWatch => Bus.Watch!;
    public CallGraph CallGraph => Cpu.CallGraph!;

    private const int CpuCyclesPerFrame = 29781; // ~341*262/3

    public Nes(byte[] romData)
    {
        // Parse iNES header
        if (romData.Length < 16 || romData[0] != 'N' || romData[1] != 'E' || romData[2] != 'S' || romData[3] != 0x1A)
            throw new InvalidOperationException("Invalid iNES ROM header.");

        int prgBankCount = romData[4];
        int chrBankCount = romData[5];
        bool hasTrainer = (romData[6] & 0x04) != 0;
        int mapperNumber = (romData[6] >> 4) | (romData[7] & 0xF0);

        int headerSize = 16;
        int trainerSize = hasTrainer ? 512 : 0;
        int prgSize = prgBankCount * 16384;
        int chrSize = chrBankCount * 8192;

        var prgRom = new byte[prgSize];
        Array.Copy(romData, headerSize + trainerSize, prgRom, 0, prgSize);

        var chrRom = new byte[chrSize];
        if (chrSize > 0)
        {
            int chrOffset = headerSize + trainerSize + prgSize;
            Array.Copy(romData, chrOffset, chrRom, 0, chrSize);
        }

        Mapper = MapperFactory.Create(mapperNumber, prgRom, chrRom);
        Ppu = new Ppu2C02();

        // For CHR ROM games, route PPU pattern table reads through mapper.
        // For CHR RAM games (like Zelda), the CPU writes CHR data to PPU VRAM directly.
        if (Mapper.UsesChrRom)
        {
            Ppu.ChrRead = addr => Mapper.ReadChr(addr);
            Ppu.ChrWrite = (addr, val) => Mapper.WriteChr(addr, val);
        }
        else if (chrSize > 0)
        {
            // CHR data provided but mapper says CHR RAM — copy into PPU VRAM
            int copyLen = Math.Min(chrSize, 0x2000);
            Array.Copy(chrRom, 0, Ppu.Vram, 0, copyLen);
        }

        Bus = new MemoryBus(Ppu, Mapper);
        Cpu = new Cpu6502(Bus);
        Cpu.Trace = new ExecutionTrace();
        Cpu.Breakpoints = new Breakpoints();
        Cpu.CallGraph = new CallGraph();
        Bus.Watch = new MemoryWatch();
        PpuLog = new PpuWriteLog();
        Ppu.WriteLog = PpuLog;
    }

    public Nes(string romPath) : this(File.ReadAllBytes(romPath)) { }

    public void Reset()
    {
        Cpu.Reset();
    }

    public void RunFrames(int count)
    {
        bool hasDebug = Cpu.Breakpoints != null || Bus.Watch != null;
        for (int f = 0; f < count; f++)
        {
            int startFrame = Ppu.FrameCount;
            if (hasDebug)
            {
                // Debug path: update CurrentPC/CpuCycle for watch/breakpoints
                while (Ppu.FrameCount == startFrame)
                {
                    Bus.CurrentPC = Cpu.PC;
                    Ppu.CpuCycle = Cpu.CycleCount;
                    Cpu.Step();

                    if (Cpu.BreakpointHit) return;

                    Ppu.Tick();
                    Ppu.Tick();
                    Ppu.Tick();

                    if (Ppu.NmiOccurred)
                    {
                        Ppu.NmiOccurred = false;
                        Nmi();
                    }
                }
            }
            else
            {
                // Fast path: skip per-step debug overhead
                while (Ppu.FrameCount == startFrame)
                {
                    Cpu.Step();

                    Ppu.Tick();
                    Ppu.Tick();
                    Ppu.Tick();

                    if (Ppu.NmiOccurred)
                    {
                        Ppu.NmiOccurred = false;
                        Nmi();
                    }
                }
            }
        }
    }

    public void RunSteps(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Bus.CurrentPC = Cpu.PC;
            Ppu.CpuCycle = Cpu.CycleCount;
            Cpu.Step();

            if (Cpu.BreakpointHit) return;

            Ppu.Tick();
            Ppu.Tick();
            Ppu.Tick();

            if (Ppu.NmiOccurred)
            {
                Ppu.NmiOccurred = false;
                Nmi();
            }
        }
    }

    public bool RunUntilBreak(int maxSteps)
    {
        for (int i = 0; i < maxSteps; i++)
        {
            Bus.CurrentPC = Cpu.PC;
            Ppu.CpuCycle = Cpu.CycleCount;
            Cpu.Step();

            if (Cpu.BreakpointHit) return true;

            Ppu.Tick();
            Ppu.Tick();
            Ppu.Tick();

            if (Ppu.NmiOccurred)
            {
                Ppu.NmiOccurred = false;
                Nmi();
            }
        }
        return false;
    }

    private void Nmi()
    {
        // Push PC high, PC low, then P
        Cpu.Push((byte)(Cpu.PC >> 8));
        Cpu.Push((byte)(Cpu.PC & 0xFF));
        Cpu.Push((byte)(Cpu.P | StatusFlags.Unused));
        Cpu.P |= StatusFlags.Interrupt;

        // Jump to NMI vector at $FFFA/$FFFB
        ushort lo = Cpu.Read(0xFFFA);
        ushort hi = Cpu.Read(0xFFFB);
        Cpu.PC = (ushort)(lo | (hi << 8));
    }

    public PpuSnapshot Snapshot() => PpuSnapshot.Capture(Ppu);
}
