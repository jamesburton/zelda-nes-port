// ZeldaDecoder/tests/NesEmulator.Tests/Integration/GameplayIntegrationTests.cs
using FluentAssertions;
using NesEmulator;
using NesEmulator.Ppu;

namespace NesEmulator.Tests.Integration;

/// <summary>
/// Integration tests that verify the emulator extracts correct gameplay data:
/// nametable tile content, sprite tile data, and palette integrity.
/// These tests require zelda.nes in the repo root and are skipped if it is absent.
/// </summary>
public class GameplayIntegrationTests
{
    private static string? TryFindRom()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            var rom = Path.Combine(dir.FullName, "zelda.nes");
            if (File.Exists(rom)) return rom;
            dir = dir.Parent;
        }
        return null;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "zelda.nes")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Repo root (containing zelda.nes) not found.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 1. Starting screen nametable (screen 119) content verification
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void StartingScreen_HasCorrectNametableData()
    {
        var path = Path.Combine(FindRepoRoot(),
            "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "overworld",
            "nametable-screens.json");

        File.Exists(path).Should().BeTrue("nametable-screens.json must exist (run ExportNametableScreensJson_CreatesFile first)");

        var json = File.ReadAllText(path);
        var data = System.Text.Json.JsonSerializer.Deserialize<NametableScreensFileModel>(json,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        data.Should().NotBeNull();
        data!.Screens.Should().NotBeEmpty("at least screen 119 must be present");

        var screen119 = data.Screens.FirstOrDefault(s => s.ScreenId == 119);
        screen119.Should().NotBeNull("screen 119 (game start) must be in nametable-screens.json");
        screen119!.TileIds.Length.Should().Be(960,
            "nametable is 32x30 = 960 tiles");
        screen119.Attributes.Length.Should().Be(64,
            "attribute table is 64 bytes");
        screen119.Palette.Length.Should().Be(32,
            "palette is 32 bytes (4 BG + 4 sprite, 4 colors each)");

        // Background tile 36 (0x24) is the open-ground fill for Zelda overworld.
        // It should appear frequently in the nametable (top rows of screen are open).
        int count36 = screen119.TileIds.Count(t => t == 36);
        count36.Should().BeGreaterThan(50,
            "tile 36 (open ground) should appear many times in the start screen nametable");
    }

    [Fact]
    public void StartingScreen_PatternTableIndex_IsOne()
    {
        // Zelda overworld uses pattern table 1 ($1000-$1FFF) for background.
        var path = Path.Combine(FindRepoRoot(),
            "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "overworld",
            "nametable-screens.json");

        File.Exists(path).Should().BeTrue("nametable-screens.json must exist");

        var json = File.ReadAllText(path);
        var data = System.Text.Json.JsonSerializer.Deserialize<NametableScreensFileModel>(json,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var screen119 = data!.Screens.FirstOrDefault(s => s.ScreenId == 119);
        screen119.Should().NotBeNull();
        screen119!.PatternTableIndex.Should().Be(1,
            "Zelda overworld BG uses pattern table 1 (PPUCTRL bit 4 = 1)");
    }

    [Fact]
    public void StartingScreen_Palette_HasGreenishColor()
    {
        // The overworld palette must include at least one green-dominant color (trees/grass).
        var path = Path.Combine(FindRepoRoot(),
            "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "overworld",
            "nametable-screens.json");

        File.Exists(path).Should().BeTrue("nametable-screens.json must exist");

        var json = File.ReadAllText(path);
        var data = System.Text.Json.JsonSerializer.Deserialize<NametableScreensFileModel>(json,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var screen119 = data!.Screens.FirstOrDefault(s => s.ScreenId == 119);
        screen119.Should().NotBeNull();

        bool hasGreenish = false;
        for (int i = 0; i < 16 && i < screen119!.Palette.Length; i++)
        {
            int nesIdx = screen119.Palette[i] & 0x3F;
            var (r, g, b) = NesSystemPalette.Colors[nesIdx];
            if (g > r + 20 && g > b + 20 && g > 80)
            {
                hasGreenish = true;
                break;
            }
        }

        hasGreenish.Should().BeTrue(
            "start screen background palette should have a green-dominant NES color (trees/grass)");
    }

    [Fact]
    public void StartingScreen_NametableHasDiversity()
    {
        var path = Path.Combine(FindRepoRoot(),
            "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data", "overworld",
            "nametable-screens.json");

        File.Exists(path).Should().BeTrue("nametable-screens.json must exist");

        var json = File.ReadAllText(path);
        var data = System.Text.Json.JsonSerializer.Deserialize<NametableScreensFileModel>(json,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var screen119 = data!.Screens.FirstOrDefault(s => s.ScreenId == 119);
        screen119.Should().NotBeNull();

        int uniqueTileIds = screen119!.TileIds.Distinct().Count();
        uniqueTileIds.Should().BeGreaterThanOrEqualTo(20,
            $"the start screen nametable should use >= 20 unique tile IDs (got {uniqueTileIds}); " +
            "an all-zeros result indicates the nametable was not loaded correctly");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. Emulator gameplay extraction (requires zelda.nes)
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void RunToGameplay_SpriteTiles_HaveNonZeroPixels()
    {
        var romPath = TryFindRom();
        if (romPath == null) return; // Skip gracefully when ROM is absent

        var extractor = new RomExtractor(romPath);
        var snap = extractor.RunToGameplay();
        var tiles = RomExtractor.DecodeTiles(snap);

        // Pattern table 0 holds sprite tiles (index 0-255).
        // Link's down-facing top-left sprite starts around tile 0x0C.
        // It should contain non-zero pixels (i.e. not a blank tile).
        bool anyNonBlank = false;
        for (int t = 0; t < 64 && t < 256; t++) // check first 64 sprite tiles
        {
            if (tiles[t].Any(b => b != 0))
            {
                anyNonBlank = true;
                break;
            }
        }

        anyNonBlank.Should().BeTrue(
            "at least one of the first 64 sprite tiles (pattern table 0) should have non-zero pixels at gameplay");
    }

    [Fact]
    public void RunToGameplay_BackgroundTiles_HaveNonZeroPixels()
    {
        var romPath = TryFindRom();
        if (romPath == null) return;

        var extractor = new RomExtractor(romPath);
        var snap = extractor.RunToGameplay();
        var tiles = RomExtractor.DecodeTiles(snap);

        // Pattern table 1 holds BG tiles (index 256-511).
        // At gameplay, the overworld tile set should have many non-blank tiles.
        int nonBlankBgTiles = 0;
        for (int t = 256; t < 512; t++)
        {
            if (tiles[t].Any(b => b != 0))
                nonBlankBgTiles++;
        }

        nonBlankBgTiles.Should().BeGreaterThan(30,
            "pattern table 1 (BG tiles) should have many non-blank tiles at overworld gameplay");
    }

    [Fact]
    public void RunToGameplay_Nametable_HasScreenContent()
    {
        var romPath = TryFindRom();
        if (romPath == null) return;

        var extractor = new RomExtractor(romPath);
        var snap = extractor.RunToGameplay();

        var tileIds = snap.Nametable0.Take(960).ToArray();

        // Tile 36 (0x24) is the open ground fill; it should appear many times.
        int count36 = tileIds.Count(t => t == 36);
        count36.Should().BeGreaterThan(50,
            "tile 36 (open ground) should dominate the start screen nametable");

        // The nametable should not be all zeros or all identical.
        int distinct = tileIds.Distinct().Count();
        distinct.Should().BeGreaterThanOrEqualTo(20,
            $"the overworld start screen should use >= 20 distinct tile IDs (got {distinct})");
    }

    [Fact]
    public void RunToGameplay_PpuCtrl_IndicatesPatternTable1ForBg()
    {
        var romPath = TryFindRom();
        if (romPath == null) return;

        var extractor = new RomExtractor(romPath);
        var snap = extractor.RunToGameplay();

        // PPUCTRL bit 4 = 1 means BG uses pattern table at $1000.
        bool bgUsesTable1 = (snap.Ctrl & 0x10) != 0;
        bgUsesTable1.Should().BeTrue(
            "Zelda overworld background uses pattern table 1 (PPUCTRL bit 4 must be set at gameplay)");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helper models for JSON deserialization (minimal, no external dependency)
    // ─────────────────────────────────────────────────────────────────────────

    private sealed class NametableScreensFileModel
    {
        public NametableScreenModel[] Screens { get; set; } = Array.Empty<NametableScreenModel>();
    }

    private sealed class NametableScreenModel
    {
        public int ScreenId { get; set; } = -1;
        public int[] TileIds { get; set; } = Array.Empty<int>();
        public int[] Attributes { get; set; } = Array.Empty<int>();
        public int[] Palette { get; set; } = Array.Empty<int>();
        public int PatternTableIndex { get; set; }
    }
}
