// ZeldaDecoder/tests/NesEmulator.Tests/RomExtractorTests.cs
using FluentAssertions;
using NesEmulator;
using NesEmulator.Ppu;

namespace NesEmulator.Tests;

public class RomExtractorTests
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
    public void Run20Frames_PatternTablesHaveData()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(20);

        snapshot.PatternTable0.Should().Contain(b => b != 0,
            "pattern table 0 should have non-zero data after 20 frames");
        snapshot.PatternTable1.Should().Contain(b => b != 0,
            "pattern table 1 should have non-zero data after 20 frames");
    }

    [Fact]
    public void Run20Frames_PaletteHasData()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(20);

        snapshot.Palette.Should().Contain(b => b != 0,
            "palette should have non-zero data after 20 frames");
    }

    [Fact]
    public void DecodeTiles_Returns512Tiles()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(20);
        var tiles = RomExtractor.DecodeTiles(snapshot);

        tiles.Should().HaveCount(512);
        tiles.Should().OnlyContain(t => t.Length == 64);
    }

    [Fact]
    public void RenderNametablePng_CreatesFile()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(20);

        var path = Path.Combine(DiagnosticsDir(), "emulator-title.png");
        RomExtractor.RenderNametablePng(snapshot, path);

        File.Exists(path).Should().BeTrue("nametable PNG should be created");
        new FileInfo(path).Length.Should().BeGreaterThan(0, "PNG should not be empty");
    }

    [Fact]
    public void RunToGameplay_ProducesSnapshot()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToGameplay();

        snapshot.FrameCount.Should().BeGreaterThan(0, "emulator should have run multiple frames");
        snapshot.PatternTable0.Should().Contain(b => b != 0,
            "pattern table 0 should have data at gameplay");

        var pngPath = Path.Combine(DiagnosticsDir(), "emulator-gamestart.png");
        RomExtractor.RenderNametablePng(snapshot, pngPath);

        File.Exists(pngPath).Should().BeTrue("gameplay PNG should be created");
        new FileInfo(pngPath).Length.Should().BeGreaterThan(0, "PNG should not be empty");

        // Export gameplay tiles and palettes
        var graphicsDir = Path.Combine(DiagnosticsDir(), "..", "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "graphics");
        // Use a simpler relative path from the repo root
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "zelda.nes")))
            dir = dir.Parent;

        if (dir != null)
        {
            var gfxDir = Path.Combine(dir.FullName, "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "graphics");
            RomExtractor.ExportTilesJson(snapshot, Path.Combine(gfxDir, "gameplay-tiles.json"));
            RomExtractor.ExportPalettesJson(snapshot, Path.Combine(gfxDir, "gameplay-palettes.json"));
        }
    }

    [Fact]
    public void ExportNametableScreensJson_CreatesFile()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToGameplay();

        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "zelda.nes")))
            dir = dir.Parent;

        dir.Should().NotBeNull("repo root with zelda.nes must be found");

        var overworldDir = Path.Combine(dir!.FullName, "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "overworld");
        var outputPath = Path.Combine(overworldDir, "nametable-screens.json");

        // Screen 119 is the starting screen (row 7, col 7 in the 16x8 overworld grid)
        RomExtractor.ExportNametableJson(snapshot, outputPath, screenId: 119);

        File.Exists(outputPath).Should().BeTrue("nametable-screens.json should be created");
        new FileInfo(outputPath).Length.Should().BeGreaterThan(0, "file should not be empty");

        // Also export gameplay tiles and palettes (the active bank at gameplay start)
        var gfxDir = Path.Combine(dir.FullName, "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "graphics");
        RomExtractor.ExportTilesJson(snapshot, Path.Combine(gfxDir, "tiles.json"));
        RomExtractor.ExportPalettesJson(snapshot, Path.Combine(gfxDir, "palettes.json"));
    }
}
