// ZeldaDecoder/src/NesEmulator/Ppu/PpuSnapshot.cs
namespace NesEmulator.Ppu;

/// <summary>
/// Immutable snapshot of full PPU state at a point in time.
/// </summary>
public sealed class PpuSnapshot
{
    public byte[] PatternTable0 { get; init; } = Array.Empty<byte>(); // $0000-$0FFF (4KB)
    public byte[] PatternTable1 { get; init; } = Array.Empty<byte>(); // $1000-$1FFF (4KB)
    public byte[] Nametable0 { get; init; } = Array.Empty<byte>();    // $2000-$23FF (1KB)
    public byte[] Nametable1 { get; init; } = Array.Empty<byte>();    // $2400-$27FF (1KB)
    public byte[] Palette { get; init; } = Array.Empty<byte>();       // $3F00-$3F1F (32 bytes)
    public byte[] Oam { get; init; } = Array.Empty<byte>();           // 256 bytes
    public byte Ctrl { get; init; }
    public byte Mask { get; init; }
    public int FrameCount { get; init; }

    public static PpuSnapshot Capture(Ppu2C02 ppu)
    {
        var patternTable0 = new byte[0x1000];
        Array.Copy(ppu.Vram, 0x0000, patternTable0, 0, 0x1000);

        var patternTable1 = new byte[0x1000];
        Array.Copy(ppu.Vram, 0x1000, patternTable1, 0, 0x1000);

        var nametable0 = new byte[0x0400];
        Array.Copy(ppu.Vram, 0x2000, nametable0, 0, 0x0400);

        var nametable1 = new byte[0x0400];
        Array.Copy(ppu.Vram, 0x2400, nametable1, 0, 0x0400);

        var palette = new byte[0x20];
        Array.Copy(ppu.Vram, 0x3F00, palette, 0, 0x20);

        var oam = new byte[256];
        Array.Copy(ppu.Oam, 0, oam, 0, 256);

        return new PpuSnapshot
        {
            PatternTable0 = patternTable0,
            PatternTable1 = patternTable1,
            Nametable0 = nametable0,
            Nametable1 = nametable1,
            Palette = palette,
            Oam = oam,
            Ctrl = ppu.Ctrl,
            Mask = ppu.Mask,
            FrameCount = ppu.FrameCount,
        };
    }
}
