using FluentAssertions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using ZeldaDecoder.Export;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Tests;

public class SpriteSheetTests : IDisposable
{
    private readonly string _tempDir;
    private readonly RomData _rom;
    private readonly List<PatternTable> _tables;
    private readonly List<PaletteSet> _palettes;

    public SpriteSheetTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"zelda-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        _rom = RomReader.Read(GetRomPath());
        _tables = TileDecoder.ExtractAllTables(_rom);
        _palettes = PaletteExtractor.ExtractPalettes(_rom);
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
    public void ExportSpriteSheet_SingleTable_ProducesCorrectDimensions()
    {
        // 16x16 grid of 8x8 tiles = 128x128 at 1x scale
        var outputPath = Path.Combine(_tempDir, "test-sheet.png");
        var table = _tables[0];
        var palette = _palettes.First(p => p.Context == PaletteContext.Overworld);

        SpriteSheetExporter.ExportSpriteSheet(table, palette, outputPath);

        using var image = Image.Load<Rgba32>(outputPath);
        image.Width.Should().Be(128);
        image.Height.Should().Be(128);
    }

    [Fact]
    public void ExportSpriteSheet_ProducesValidPng()
    {
        var outputPath = Path.Combine(_tempDir, "valid-sheet.png");
        var table = _tables[0];
        var palette = _palettes.First(p => p.Context == PaletteContext.Overworld);

        SpriteSheetExporter.ExportSpriteSheet(table, palette, outputPath);

        File.Exists(outputPath).Should().BeTrue();
        new FileInfo(outputPath).Length.Should().BeGreaterThan(0);

        // Should be readable as valid PNG
        using var image = Image.Load<Rgba32>(outputPath);
        image.Width.Should().BeGreaterThan(0);
        image.Height.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ExportSpriteSheet_PaletteIndex0_IsTransparent()
    {
        var outputPath = Path.Combine(_tempDir, "transparent-sheet.png");
        var table = _tables[0];
        var palette = _palettes.First(p => p.Context == PaletteContext.Overworld);

        SpriteSheetExporter.ExportSpriteSheet(table, palette, outputPath);

        using var image = Image.Load<Rgba32>(outputPath);
        // There should be some transparent pixels (color index 0 areas)
        bool hasTransparent = false;
        image.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    if (row[x].A == 0)
                    {
                        hasTransparent = true;
                        return;
                    }
                }
                if (hasTransparent) return;
            }
        });
        hasTransparent.Should().BeTrue("palette index 0 should produce transparent pixels");
    }

    [Fact]
    public void ExportSpriteSheet_Scale2_ProducesDoubleDimensions()
    {
        var outputPath = Path.Combine(_tempDir, "scaled-sheet.png");
        var table = _tables[0];
        var palette = _palettes.First(p => p.Context == PaletteContext.Overworld);

        SpriteSheetExporter.ExportSpriteSheet(table, palette, outputPath, scale: 2);

        using var image = Image.Load<Rgba32>(outputPath);
        image.Width.Should().Be(256);
        image.Height.Should().Be(256);
    }

    [Fact]
    public void OutputManager_EnsureDirectories_CreatesStructure()
    {
        var root = Path.Combine(_tempDir, "output");

        OutputManager.EnsureDirectories(root);

        Directory.Exists(Path.Combine(root, "graphics")).Should().BeTrue();
        Directory.Exists(Path.Combine(root, "overworld")).Should().BeTrue();
        Directory.Exists(Path.Combine(root, "dungeons")).Should().BeTrue();
        Directory.Exists(Path.Combine(root, "enemies")).Should().BeTrue();
        Directory.Exists(Path.Combine(root, "items")).Should().BeTrue();
        Directory.Exists(Path.Combine(root, "audio")).Should().BeTrue();
    }

    [Fact]
    public void ExportNamedSheets_ProducesAllFiveSheets()
    {
        var outputRoot = Path.Combine(_tempDir, "named-output");
        OutputManager.EnsureDirectories(outputRoot);

        SpriteSheetExporter.ExportNamedSheets(_rom, _tables, _palettes, outputRoot);

        var graphicsDir = Path.Combine(outputRoot, "graphics");
        File.Exists(Path.Combine(graphicsDir, "overworld-tiles.png")).Should().BeTrue();
        File.Exists(Path.Combine(graphicsDir, "dungeon-tiles.png")).Should().BeTrue();
        File.Exists(Path.Combine(graphicsDir, "sprites.png")).Should().BeTrue();
        File.Exists(Path.Combine(graphicsDir, "hud.png")).Should().BeTrue();
        File.Exists(Path.Combine(graphicsDir, "title-screen.png")).Should().BeTrue();

        // All should be valid PNGs with non-zero size
        foreach (var file in Directory.GetFiles(graphicsDir, "*.png"))
        {
            new FileInfo(file).Length.Should().BeGreaterThan(0, $"{Path.GetFileName(file)} should not be empty");
        }
    }
}
