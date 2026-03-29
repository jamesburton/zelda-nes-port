// ZeldaDecoder/src/NesEmulator/NesGameEngine.cs
using NesEmulator.Ppu;

namespace NesEmulator;

/// <summary>
/// Wraps the NES emulator for real-time use as a game engine.
/// Each call to RunFrame() executes one NES frame (~29781 CPU cycles)
/// and renders the PPU state to a 256x240 RGBA framebuffer.
/// </summary>
public sealed class NesGameEngine
{
    private readonly Nes _nes;
    private readonly byte[] _frameBuffer = new byte[256 * 240 * 4];

    /// <summary>
    /// Controller 1 state byte. Bits: 0=A, 1=B, 2=Select, 3=Start, 4=Up, 5=Down, 6=Left, 7=Right.
    /// </summary>
    public byte ControllerState
    {
        get => _nes.Bus.ControllerState;
        set => _nes.Bus.ControllerState = value;
    }

    public NesGameEngine(byte[] romFile)
    {
        _nes = new Nes(romFile);

        // Disable all tracing/diagnostics for live gameplay performance.
        // These are useful for analysis but add massive overhead per instruction.
        _nes.Cpu.Trace = null;
        _nes.Cpu.Breakpoints = null;
        _nes.Cpu.CallGraph = null;
        _nes.Bus.Watch = null;
        _nes.Ppu.WriteLog = null;

        _nes.Reset();
    }

    /// <summary>
    /// Run one NES frame and render the PPU output to an RGBA framebuffer.
    /// Returns the internal buffer (not a copy) for zero-allocation rendering.
    /// </summary>
    public byte[] RunFrame()
    {
        _nes.RunFrames(1);
        PpuRenderer.RenderFrame(_nes.Ppu, _frameBuffer);
        return _frameBuffer;
    }

    /// <summary>
    /// Number of frames the PPU has completed since reset.
    /// </summary>
    public int FrameCount => _nes.Ppu.FrameCount;
}
