// ZeldaDecoder/src/NesEmulator/RomExtractor.cs
using System.Text.Json;
using NesEmulator.Ppu;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NesEmulator;

/// <summary>
/// Drives the NES emulator to extract game data (tiles, palettes, nametables).
/// </summary>
public sealed class RomExtractor
{
    private readonly Nes _nes;

    public RomExtractor(string romPath)
    {
        _nes = new Nes(romPath);
    }

    public RomExtractor(byte[] romData)
    {
        _nes = new Nes(romData);
    }

    /// <summary>
    /// Resets the emulator and runs N frames, returning a PPU snapshot.
    /// </summary>
    public PpuSnapshot RunToFrame(int frameCount)
    {
        _nes.Reset();
        _nes.RunFrames(frameCount);
        return _nes.Snapshot();
    }

    /// <summary>
    /// Decodes pattern tables from a snapshot into tile pixel data.
    /// Returns byte[][] where each element is 64 bytes (8x8 pixels, 2-bit color indices).
    /// Index 0-255 = pattern table 0, 256-511 = pattern table 1.
    /// </summary>
    public static byte[][] DecodeTiles(PpuSnapshot snapshot)
    {
        var tiles = new byte[512][];
        DecodeTileTable(snapshot.PatternTable0, tiles, 0);
        DecodeTileTable(snapshot.PatternTable1, tiles, 256);
        return tiles;
    }

    private static void DecodeTileTable(byte[] table, byte[][] tiles, int startIndex)
    {
        for (int t = 0; t < 256; t++)
        {
            var pixels = new byte[64];
            int offset = t * 16; // each tile is 16 bytes (2 bit planes)
            for (int row = 0; row < 8; row++)
            {
                byte lo = table[offset + row];
                byte hi = table[offset + row + 8];
                for (int col = 0; col < 8; col++)
                {
                    int bit = 7 - col;
                    int colorIndex = ((lo >> bit) & 1) | (((hi >> bit) & 1) << 1);
                    pixels[row * 8 + col] = (byte)colorIndex;
                }
            }
            tiles[startIndex + t] = pixels;
        }
    }

    /// <summary>
    /// Exports tiles as JSON compatible with GameDataLoader format.
    /// </summary>
    public static void ExportTilesJson(PpuSnapshot snapshot, string path)
    {
        var tiles = DecodeTiles(snapshot);
        var tileArrays = new List<int[]>();
        foreach (var tile in tiles)
        {
            tileArrays.Add(Array.ConvertAll(tile, b => (int)b));
        }
        var json = JsonSerializer.Serialize(tileArrays, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    /// <summary>
    /// Exports PPU palette data as JSON.
    /// </summary>
    public static void ExportPalettesJson(PpuSnapshot snapshot, string path)
    {
        // 8 palettes: 4 background ($3F00-$3F0F) + 4 sprite ($3F10-$3F1F), 4 colors each
        var palettes = new List<string[]>();
        for (int p = 0; p < 8; p++)
        {
            var colors = new string[4];
            for (int c = 0; c < 4; c++)
            {
                colors[c] = $"0x{snapshot.Palette[p * 4 + c]:X2}";
            }
            palettes.Add(colors);
        }
        var json = JsonSerializer.Serialize(palettes, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    /// <summary>
    /// Renders a nametable as a PNG image for visual verification.
    /// Uses nametable 0 (32x30 tiles = 256x240 pixels).
    /// </summary>
    public static void RenderNametablePng(PpuSnapshot snapshot, string path)
    {
        var tiles = DecodeTiles(snapshot);

        // Determine which pattern table the background uses (PPUCTRL bit 4)
        int patternBase = (snapshot.Ctrl & 0x10) != 0 ? 256 : 0;

        using var image = new Image<Rgba32>(256, 240);

        for (int tileY = 0; tileY < 30; tileY++)
        {
            for (int tileX = 0; tileX < 32; tileX++)
            {
                int ntIndex = tileY * 32 + tileX;
                int tileId = snapshot.Nametable0[ntIndex] + patternBase;

                // Attribute table: each byte covers 4x4 tiles
                int attrIndex = (tileY / 4) * 8 + (tileX / 4);
                byte attr = snapshot.Nametable0[0x3C0 + attrIndex];
                // Select the 2-bit palette from the attribute byte
                int shift = ((tileY & 2) != 0 ? 4 : 0) + ((tileX & 2) != 0 ? 2 : 0);
                int paletteIndex = (attr >> shift) & 0x03;

                var tilePixels = tiles[tileId];
                for (int row = 0; row < 8; row++)
                {
                    for (int col = 0; col < 8; col++)
                    {
                        int colorIdx = tilePixels[row * 8 + col];
                        byte nesColor;
                        if (colorIdx == 0)
                            nesColor = snapshot.Palette[0]; // background color
                        else
                            nesColor = snapshot.Palette[paletteIndex * 4 + colorIdx];

                        nesColor &= 0x3F;
                        var (r, g, b) = NesSystemPalette.Colors[nesColor];
                        image[tileX * 8 + col, tileY * 8 + row] = new Rgba32(r, g, b, 255);
                    }
                }
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        image.SaveAsPng(path);
    }
}
