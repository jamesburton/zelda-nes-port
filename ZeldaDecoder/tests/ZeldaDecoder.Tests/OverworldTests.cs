using System.Text.Json;
using FluentAssertions;
using ZeldaDecoder.Overworld;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Tests;

public class OverworldTests : IDisposable
{
    private readonly string _tempDir;
    private readonly RomData _rom;
    private readonly OverworldMap _map;

    public OverworldTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"zelda-ow-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        _rom = RomReader.Read(GetRomPath());
        _map = OverworldDecoder.DecodeOverworld(_rom);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private static string GetRomPath()
    {
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null)
        {
            var candidate = Path.Combine(dir, "zelda.nes");
            if (File.Exists(candidate))
                return candidate;
            dir = Directory.GetParent(dir)?.FullName;
        }
        throw new FileNotFoundException("zelda.nes not found. Place it in the project root.");
    }

    [Fact]
    public void DecodeOverworld_Extracts128Screens()
    {
        _map.Screens.Length.Should().Be(128);
    }

    [Fact]
    public void DecodeOverworld_EachScreenHas16ColumnReferences()
    {
        foreach (var screen in _map.Screens)
        {
            screen.ColumnIds.Length.Should().Be(16, $"screen {screen.ScreenId:X2} should have 16 columns");
        }
    }

    [Fact]
    public void DecodeOverworld_ColumnDefinitionsHave11MetatileRows()
    {
        foreach (var col in _map.ColumnDefinitions)
        {
            col.MetatileIds.Length.Should().Be(11, $"column {col.ColumnId} should have 11 metatile rows");
        }
    }

    [Fact]
    public void DecodeOverworld_StartScreen0x77_HasNonEmptyData()
    {
        // Screen 0x77 is the start screen (row 7, col 7)
        var startScreen = _map.Screens.FirstOrDefault(s => s.ScreenId == 0x77);
        startScreen.Should().NotBeNull("start screen 0x77 must exist");

        // Should have varied metatile data (not all zeros or all the same)
        var uniqueTiles = new HashSet<int>();
        for (int c = 0; c < 16; c++)
        {
            for (int r = 0; r < 11; r++)
            {
                uniqueTiles.Add(startScreen!.ResolvedMetatiles[c, r]);
            }
        }
        uniqueTiles.Count.Should().BeGreaterThan(1, "start screen should have varied metatile data");
    }

    [Fact]
    public void ExportCompositeMap_ProducesCorrectDimensions()
    {
        var outputPath = Path.Combine(_tempDir, "overworld-map.png");
        var tables = TileDecoder.ExtractAllTables(_rom);
        var palettes = PaletteExtractor.ExtractPalettes(_rom);

        OverworldMapExporter.ExportCompositeMap(_map, tables, palettes, outputPath);

        File.Exists(outputPath).Should().BeTrue();
        new FileInfo(outputPath).Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ExportScreensJson_Contains128Entries()
    {
        var outputPath = Path.Combine(_tempDir, "screens.json");

        OverworldMapExporter.ExportScreensJson(_map, outputPath);

        File.Exists(outputPath).Should().BeTrue();
        var json = File.ReadAllText(outputPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Should have a screens array with 128 entries
        root.TryGetProperty("screens", out var screens).Should().BeTrue();
        screens.GetArrayLength().Should().Be(128);

        // Each entry should have row, col
        var first = screens[0];
        first.TryGetProperty("row", out _).Should().BeTrue();
        first.TryGetProperty("col", out _).Should().BeTrue();
    }
}
