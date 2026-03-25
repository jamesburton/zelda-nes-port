using System.Text.Json;
using FluentAssertions;
using ZeldaDecoder.Audio;
using ZeldaDecoder.Dungeons;
using ZeldaDecoder.Enemies;
using ZeldaDecoder.Export;
using ZeldaDecoder.Items;
using ZeldaDecoder.Overworld;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Tests;

public class EndToEndTests : IDisposable
{
    private readonly string _outputDir;
    private readonly string _romPath;

    public EndToEndTests()
    {
        _outputDir = Path.Combine(Path.GetTempPath(), $"zelda-decoder-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_outputDir);
        _romPath = GetRomPath();
    }

    public void Dispose()
    {
        if (Directory.Exists(_outputDir))
        {
            try { Directory.Delete(_outputDir, recursive: true); } catch { }
        }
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
    public void AllDecoders_ProduceManifestJson()
    {
        // Run all decoders and generate manifest
        var rom = RomReader.Read(_romPath);
        var tables = TileDecoder.ExtractAllTables(rom);
        var palettes = PaletteExtractor.ExtractPalettes(rom);

        OutputManager.EnsureDirectories(_outputDir);
        SpriteSheetExporter.ExportNamedSheets(rom, tables, palettes, _outputDir, 1);

        var overworld = OverworldDecoder.DecodeOverworld(rom);
        OverworldMapExporter.ExportScreensJson(overworld,
            OutputManager.GetPath(_outputDir, "overworld", "screens.json"));
        OverworldMapExporter.ExportCompositeMap(overworld, tables, palettes,
            OutputManager.GetPath(_outputDir, "overworld", "overworld-map.png"), 1);

        var dungeons = DungeonDecoder.DecodeDungeons(rom);
        DungeonExporter.ExportDungeonJson(dungeons,
            OutputManager.GetPath(_outputDir, "dungeons", ""));
        DungeonExporter.ExportRoomPreviews(dungeons, tables, palettes,
            OutputManager.GetPath(_outputDir, "dungeons", ""), 1);

        var enemyTypes = EnemyDecoder.DecodeEnemyTypes(rom);
        var enemyPlacements = EnemyDecoder.DecodeEnemyPlacements(rom);
        JsonExporter.Export(new { types = enemyTypes },
            OutputManager.GetPath(_outputDir, "enemies", "enemies.json"));
        JsonExporter.Export(new { placements = enemyPlacements },
            OutputManager.GetPath(_outputDir, "enemies", "placements.json"));

        var items = ItemDecoder.DecodeItems(rom);
        JsonExporter.Export(new { shops = items.Shops, dungeonItems = items.DungeonItems },
            OutputManager.GetPath(_outputDir, "items", "items.json"));
        JsonExporter.Export(new { caves = items.Caves },
            OutputManager.GetPath(_outputDir, "items", "caves.json"));

        var audio = AudioDecoder.DecodeAudio(rom);
        JsonExporter.Export(new { tracks = audio.Tracks, soundEffects = audio.SoundEffects },
            OutputManager.GetPath(_outputDir, "audio", "sequences.json"));

        // Export palettes.json
        JsonExporter.Export(new { palettes = palettes.Select(p => new
        {
            context = p.Context.ToString(),
            romOffset = p.RomOffset,
            palettes = p.Palettes.Select(pal => pal.Select(c => $"0x{c:X2}").ToArray()).ToArray()
        })}, OutputManager.GetPath(_outputDir, "graphics", "palettes.json"));

        // Generate manifest
        var results = new DecoderResults
        {
            PatternTableCount = tables.Count,
            PaletteSetCount = palettes.Count,
            OverworldScreenCount = overworld.Screens.Length,
            RoomTemplateCount = dungeons.RoomTemplates.Length,
            EnemyTypeCount = enemyTypes.Count,
            EnemyPlacementCount = enemyPlacements.Count,
            ShopCount = items.Shops.Count,
            CaveCount = items.Caves.Count,
            DungeonItemCount = items.DungeonItems.Count,
            MusicTrackCount = audio.Tracks.Count,
            SoundEffectCount = audio.SoundEffects.Count,
            RomFile = "zelda.nes"
        };
        ManifestGenerator.GenerateManifest(_outputDir, results);

        // Verify manifest exists and is valid JSON
        var manifestPath = Path.Combine(_outputDir, "manifest.json");
        File.Exists(manifestPath).Should().BeTrue("manifest.json should be created");

        var manifestJson = File.ReadAllText(manifestPath);
        var manifest = JsonDocument.Parse(manifestJson);
        manifest.RootElement.GetProperty("files").GetArrayLength().Should().BeGreaterThan(0,
            "manifest should list exported files");
    }

    [Fact]
    public void AllDecoders_ProduceExpectedJsonFiles()
    {
        var rom = RomReader.Read(_romPath);
        var tables = TileDecoder.ExtractAllTables(rom);
        var palettes = PaletteExtractor.ExtractPalettes(rom);

        OutputManager.EnsureDirectories(_outputDir);

        var overworld = OverworldDecoder.DecodeOverworld(rom);
        OverworldMapExporter.ExportScreensJson(overworld,
            OutputManager.GetPath(_outputDir, "overworld", "screens.json"));

        var dungeons = DungeonDecoder.DecodeDungeons(rom);
        DungeonExporter.ExportDungeonJson(dungeons,
            OutputManager.GetPath(_outputDir, "dungeons", ""));

        var enemyTypes = EnemyDecoder.DecodeEnemyTypes(rom);
        var enemyPlacements = EnemyDecoder.DecodeEnemyPlacements(rom);
        JsonExporter.Export(new { types = enemyTypes },
            OutputManager.GetPath(_outputDir, "enemies", "enemies.json"));
        JsonExporter.Export(new { placements = enemyPlacements },
            OutputManager.GetPath(_outputDir, "enemies", "placements.json"));

        var items = ItemDecoder.DecodeItems(rom);
        JsonExporter.Export(new { shops = items.Shops, dungeonItems = items.DungeonItems },
            OutputManager.GetPath(_outputDir, "items", "items.json"));
        JsonExporter.Export(new { caves = items.Caves },
            OutputManager.GetPath(_outputDir, "items", "caves.json"));

        var audio = AudioDecoder.DecodeAudio(rom);
        JsonExporter.Export(new { tracks = audio.Tracks, soundEffects = audio.SoundEffects },
            OutputManager.GetPath(_outputDir, "audio", "sequences.json"));

        JsonExporter.Export(new { palettes },
            OutputManager.GetPath(_outputDir, "graphics", "palettes.json"));

        // Check all expected JSON files
        var expectedJsonFiles = new[]
        {
            "overworld/screens.json",
            "dungeons/quest1.json",
            "dungeons/quest2.json",
            "enemies/enemies.json",
            "enemies/placements.json",
            "items/items.json",
            "items/caves.json",
            "audio/sequences.json",
            "graphics/palettes.json"
        };

        foreach (var file in expectedJsonFiles)
        {
            var fullPath = Path.Combine(_outputDir, file);
            File.Exists(fullPath).Should().BeTrue($"{file} should exist");

            // Verify it's valid JSON
            var json = File.ReadAllText(fullPath);
            var act = () => JsonDocument.Parse(json);
            act.Should().NotThrow($"{file} should be valid JSON");
        }
    }

    [Fact]
    public void AllDecoders_ProduceExpectedPngFiles()
    {
        var rom = RomReader.Read(_romPath);
        var tables = TileDecoder.ExtractAllTables(rom);
        var palettes = PaletteExtractor.ExtractPalettes(rom);

        OutputManager.EnsureDirectories(_outputDir);
        SpriteSheetExporter.ExportNamedSheets(rom, tables, palettes, _outputDir, 1);

        var overworld = OverworldDecoder.DecodeOverworld(rom);
        OverworldMapExporter.ExportCompositeMap(overworld, tables, palettes,
            OutputManager.GetPath(_outputDir, "overworld", "overworld-map.png"), 1);

        // Check expected PNG files
        var graphicsDir = Path.Combine(_outputDir, "graphics");
        File.Exists(Path.Combine(graphicsDir, "overworld-tiles.png")).Should().BeTrue();
        File.Exists(Path.Combine(graphicsDir, "sprites.png")).Should().BeTrue();

        // Check overworld map
        File.Exists(Path.Combine(_outputDir, "overworld", "overworld-map.png")).Should().BeTrue();

        // All PNG files should be non-zero size
        foreach (var pngFile in Directory.GetFiles(_outputDir, "*.png", SearchOption.AllDirectories))
        {
            new FileInfo(pngFile).Length.Should().BeGreaterThan(0,
                $"{Path.GetFileName(pngFile)} should be non-zero size");
        }
    }

    [Fact]
    public void StrictMode_FailsFastOnError()
    {
        // Strict mode should cause immediate failure on decoder errors.
        // We test by creating a corrupt ROM-like file.
        var corruptPath = Path.Combine(_outputDir, "corrupt.nes");

        // Create a minimal valid iNES header but with truncated/corrupt PRG data
        var corruptData = new byte[16 + 16384]; // Header + 1 bank (valid header says 8 banks)
        corruptData[0] = 0x4E; // N
        corruptData[1] = 0x45; // E
        corruptData[2] = 0x53; // S
        corruptData[3] = 0x1A;
        corruptData[4] = 8;    // Claims 8 PRG banks but only has 1
        File.WriteAllBytes(corruptPath, corruptData);

        // RomReader should throw on truncated data
        var act = () => RomReader.Read(corruptPath);
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void JsonExporter_ProducesValidCamelCaseJson()
    {
        var testData = new { testField = "value", nestedObject = new { innerField = 42 } };
        var outputPath = Path.Combine(_outputDir, "test-export.json");

        JsonExporter.Export(testData, outputPath);

        File.Exists(outputPath).Should().BeTrue();
        var json = File.ReadAllText(outputPath);
        json.Should().Contain("testField");
        json.Should().Contain("nestedObject");
        json.Should().Contain("innerField");
    }
}
