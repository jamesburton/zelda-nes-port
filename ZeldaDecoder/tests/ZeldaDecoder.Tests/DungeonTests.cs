using System.Text.Json;
using FluentAssertions;
using ZeldaDecoder.Dungeons;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Tests;

public class DungeonTests : IDisposable
{
    private readonly string _tempDir;
    private readonly RomData _rom;
    private readonly DungeonData _dungeonData;

    public DungeonTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"zelda-dg-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        _rom = RomReader.Read(GetRomPath());
        _dungeonData = DungeonDecoder.DecodeDungeons(_rom);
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
    public void DecodeDungeons_ExtractsAtLeast42RoomTemplates()
    {
        _dungeonData.RoomTemplates.Length.Should().BeGreaterThanOrEqualTo(42);
    }

    [Fact]
    public void DecodeDungeons_EachRoomHas12x7MetatileGrid()
    {
        foreach (var room in _dungeonData.RoomTemplates)
        {
            room.Metatiles.GetLength(0).Should().Be(12, $"room {room.RoomTemplateId} should have 12 columns");
            room.Metatiles.GetLength(1).Should().Be(7, $"room {room.RoomTemplateId} should have 7 rows");
        }
    }

    [Fact]
    public void DecodeDungeons_Quest1Has9Dungeons()
    {
        _dungeonData.Quest1Dungeons.Length.Should().Be(9);
    }

    [Fact]
    public void DecodeDungeons_Quest2Has9Dungeons()
    {
        _dungeonData.Quest2Dungeons.Length.Should().Be(9);
    }

    [Fact]
    public void DecodeDungeons_RoomDoorStatesExtracted()
    {
        foreach (var room in _dungeonData.RoomTemplates)
        {
            room.DoorStates.Should().ContainKey("North");
            room.DoorStates.Should().ContainKey("South");
            room.DoorStates.Should().ContainKey("East");
            room.DoorStates.Should().ContainKey("West");
        }
    }

    [Fact]
    public void ExportDungeonJson_ProducesValidQuestFiles()
    {
        DungeonExporter.ExportDungeonJson(_dungeonData, _tempDir);

        var quest1Path = Path.Combine(_tempDir, "quest1.json");
        var quest2Path = Path.Combine(_tempDir, "quest2.json");

        File.Exists(quest1Path).Should().BeTrue();
        File.Exists(quest2Path).Should().BeTrue();

        // Validate quest1.json structure
        var json1 = File.ReadAllText(quest1Path);
        using var doc1 = JsonDocument.Parse(json1);
        doc1.RootElement.TryGetProperty("dungeons", out var dungeons1).Should().BeTrue();
        dungeons1.GetArrayLength().Should().Be(9);

        // Validate quest2.json structure
        var json2 = File.ReadAllText(quest2Path);
        using var doc2 = JsonDocument.Parse(json2);
        doc2.RootElement.TryGetProperty("dungeons", out var dungeons2).Should().BeTrue();
        dungeons2.GetArrayLength().Should().Be(9);
    }
}
