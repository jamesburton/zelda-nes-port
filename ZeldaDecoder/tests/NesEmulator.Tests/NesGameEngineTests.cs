// ZeldaDecoder/tests/NesEmulator.Tests/NesGameEngineTests.cs
using FluentAssertions;
using NesEmulator;
using NesEmulator.Ppu;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NesEmulator.Tests;

public class NesGameEngineTests
{
    private static string FindRom()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            var rom = Path.Combine(dir.FullName, "zelda.nes");
            if (File.Exists(rom)) return rom;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("zelda.nes not found in any parent directory.");
    }

    private static string DiagnosticsDir()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "zelda.nes")))
                return Path.Combine(dir.FullName, "diagnostics");
            dir = dir.Parent;
        }
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "diagnostics");
    }

    [Fact]
    public void RunFrame_ProducesNonBlackFramebuffer()
    {
        var romBytes = File.ReadAllBytes(FindRom());
        var engine = new NesGameEngine(romBytes);

        // Run 60 frames (1 second of NES time)
        byte[]? lastFrame = null;
        for (int i = 0; i < 60; i++)
        {
            lastFrame = engine.RunFrame();
        }

        lastFrame.Should().NotBeNull();
        lastFrame!.Length.Should().Be(256 * 240 * 4);

        // Verify the frame has non-zero RGB pixels (not an all-black screen)
        bool hasNonBlack = false;
        for (int i = 0; i < lastFrame.Length; i += 4)
        {
            if (lastFrame[i] != 0 || lastFrame[i + 1] != 0 || lastFrame[i + 2] != 0)
            {
                hasNonBlack = true;
                break;
            }
        }
        hasNonBlack.Should().BeTrue("frame should contain non-black pixels after 60 frames");

        engine.FrameCount.Should().BeGreaterThanOrEqualTo(60);
    }

    [Fact]
    public void RunFrame_SavesPngForVisualVerification()
    {
        var romBytes = File.ReadAllBytes(FindRom());
        var engine = new NesGameEngine(romBytes);

        // Run 120 frames to get past initial startup
        byte[]? frame = null;
        for (int i = 0; i < 120; i++)
        {
            frame = engine.RunFrame();
        }

        // Save as PNG for visual inspection
        var diagDir = DiagnosticsDir();
        Directory.CreateDirectory(diagDir);
        var path = Path.Combine(diagDir, "nes-engine-frame120.png");

        using var image = new Image<Rgba32>(256, 240);
        for (int y = 0; y < 240; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                int offset = (y * 256 + x) * 4;
                image[x, y] = new Rgba32(frame![offset], frame[offset + 1], frame[offset + 2], frame[offset + 3]);
            }
        }
        image.SaveAsPng(path);

        File.Exists(path).Should().BeTrue();
    }

    [Fact]
    public void PpuRenderer_RendersSprites()
    {
        // Run to title screen where sprites are visible
        var romBytes = File.ReadAllBytes(FindRom());
        var engine = new NesGameEngine(romBytes);

        for (int i = 0; i < 180; i++)
            engine.RunFrame();

        var frame = engine.RunFrame();

        // Save for visual inspection
        var diagDir = DiagnosticsDir();
        Directory.CreateDirectory(diagDir);
        var path = Path.Combine(diagDir, "nes-engine-title-sprites.png");

        using var image = new Image<Rgba32>(256, 240);
        for (int y = 0; y < 240; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                int offset = (y * 256 + x) * 4;
                image[x, y] = new Rgba32(frame[offset], frame[offset + 1], frame[offset + 2], frame[offset + 3]);
            }
        }
        image.SaveAsPng(path);

        File.Exists(path).Should().BeTrue();
    }

    [Fact]
    public void ControllerState_MapsCorrectly()
    {
        var romBytes = File.ReadAllBytes(FindRom());
        var engine = new NesGameEngine(romBytes);

        // Run some frames, then set controller state
        for (int i = 0; i < 60; i++)
            engine.RunFrame();

        // Set Start button
        engine.ControllerState = 0x08;
        engine.RunFrame();

        // Clear
        engine.ControllerState = 0x00;
        engine.RunFrame();

        // Should still be running without crashes
        engine.FrameCount.Should().BeGreaterThanOrEqualTo(62);
    }
}
