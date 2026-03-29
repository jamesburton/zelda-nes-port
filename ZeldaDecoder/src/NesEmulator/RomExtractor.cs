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
    /// Simulates controller input to navigate from the title screen to gameplay,
    /// returning a PPU snapshot of the game-start screen.
    /// </summary>
    public PpuSnapshot RunToGameplay()
    {
        _nes.Reset();

        // Phase 1: Let title screen animation play out (~180 frames)
        _nes.RunFrames(180);

        // Phase 2: Press Start to leave title screen -> file select
        PressButton(0x08, 2);
        _nes.RunFrames(60);

        // Phase 3: Press Start to select first (empty) slot -> name entry
        PressButton(0x08, 2);
        _nes.RunFrames(60);

        // Phase 4: Name entry screen. The controller works but the game
        // ignores Start on this screen and d-pad only navigates within the
        // letter grid (not to REGISTER/END).
        //
        // Workaround: directly set the game mode to skip name registration.
        // Write a name to the save data area in working RAM, then set
        // game mode to "file select" with the file ready to play.
        //
        // Zelda 1 RAM layout for save data in working memory:
        //   $0630-$0637: File 1 name (8 bytes)
        //   $0638-$063F: File 2 name
        //   $0640-$0647: File 3 name
        //   $24 = blank tile
        //
        // Write name "LINK" to save slot 1
        byte[] name = { 0x15, 0x12, 0x17, 0x14, 0x24, 0x24, 0x24, 0x24 };
        for (int i = 0; i < 8; i++)
            _nes.Bus.Write((ushort)(0x0630 + i), name[i]);

        // Also write to SRAM so the game recognizes the save
        ushort[] sramBases = { 0x6000, 0x6500, 0x6A00 };
        foreach (var sramBase in sramBases)
        {
            for (int i = 0; i < 8; i++)
                _nes.Bus.Write((ushort)(sramBase + i), name[i]);
        }

        // Set game mode to file select (mode 4) so we can press Start
        // to load the game. First, set sub-mode appropriately.
        _nes.Bus.Write(0x12, 0x01); // Mode 1 = title/file select preparation
        _nes.Bus.Write(0x13, 0x00);

        // Run frames to let the game process the mode change
        _nes.RunFrames(120);

        // Now try pressing Start to select the file and start gameplay
        for (int attempt = 0; attempt < 10; attempt++)
        {
            PressButton(0x08, 3);
            _nes.RunFrames(60);
            byte mode = _nes.Bus.Read(0x12);
            if (mode == 0x05 || mode == 0x06) break; // Gameplay or screen loading
        }

        // Run more frames for gameplay to render
        _nes.RunFrames(240);

        return _nes.Snapshot();
    }

    /// <summary>
    /// Presses a controller button for a given number of frames, then releases.
    /// </summary>
    private void PressButton(byte button, int frames)
    {
        _nes.Bus.ControllerState = button;
        _nes.RunFrames(frames);
        _nes.Bus.ControllerState = 0;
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
    /// Exports nametable data as a JSON file for direct rendering in the Blazor engine.
    /// The nametable contains the exact tile arrangement the PPU uses to render the screen.
    /// </summary>
    public static void ExportNametableJson(PpuSnapshot snapshot, string path, int screenId = -1)
    {
        // Extract tile IDs from the nametable (32x30 = 960 entries)
        var tileIds = new int[960];
        for (int i = 0; i < 960 && i < snapshot.Nametable0.Length; i++)
        {
            tileIds[i] = snapshot.Nametable0[i];
        }

        // Extract attribute table (64 bytes at offset $3C0 within the nametable)
        var attributes = new int[64];
        for (int i = 0; i < 64 && (0x3C0 + i) < snapshot.Nametable0.Length; i++)
        {
            attributes[i] = snapshot.Nametable0[0x3C0 + i];
        }

        // Extract palette (32 bytes)
        var palette = new int[32];
        for (int i = 0; i < 32 && i < snapshot.Palette.Length; i++)
        {
            palette[i] = snapshot.Palette[i];
        }

        // Determine BG pattern table from PPUCTRL bit 4
        int patternTableIndex = (snapshot.Ctrl & 0x10) != 0 ? 1 : 0;

        var screen = new
        {
            screenId,
            tileIds,
            attributes,
            palette,
            patternTableIndex
        };

        var wrapper = new { screens = new[] { screen } };

        var json = JsonSerializer.Serialize(wrapper, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    /// <summary>
    /// Renders a PPU snapshot to a 256x240 RGBA framebuffer (256*240*4 = 245760 bytes).
    /// This captures the exact screen as the NES would display it, including all
    /// nametable tiles with correct palette and attribute data.
    /// </summary>
    public static byte[] RenderFrameBuffer(PpuSnapshot snapshot)
    {
        var tiles = DecodeTiles(snapshot);
        int patternBase = (snapshot.Ctrl & 0x10) != 0 ? 256 : 0;
        var buffer = new byte[256 * 240 * 4];

        for (int tileY = 0; tileY < 30; tileY++)
        {
            for (int tileX = 0; tileX < 32; tileX++)
            {
                int ntIndex = tileY * 32 + tileX;
                int tileId = snapshot.Nametable0[ntIndex] + patternBase;

                int attrIndex = (tileY / 4) * 8 + (tileX / 4);
                byte attr = snapshot.Nametable0[0x3C0 + attrIndex];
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
                            nesColor = snapshot.Palette[0];
                        else
                            nesColor = snapshot.Palette[paletteIndex * 4 + colorIdx];

                        nesColor &= 0x3F;
                        var (r, g, b) = NesSystemPalette.Colors[nesColor];

                        int px = tileX * 8 + col;
                        int py = tileY * 8 + row;
                        int offset = (py * 256 + px) * 4;
                        buffer[offset] = r;
                        buffer[offset + 1] = g;
                        buffer[offset + 2] = b;
                        buffer[offset + 3] = 255;
                    }
                }
            }
        }

        return buffer;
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
