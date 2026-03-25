using FluentAssertions;
using ZeldaDecoder.Enemies;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tests;

public class EnemyTests
{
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
    public void DecodeEnemyTypes_ReturnsNonEmptyList()
    {
        var rom = RomReader.Read(GetRomPath());
        var types = EnemyDecoder.DecodeEnemyTypes(rom);
        types.Should().NotBeEmpty("enemy types should be extracted from ROM");
    }

    [Fact]
    public void DecodeEnemyTypes_EachHasHealthDamageSpeed()
    {
        var rom = RomReader.Read(GetRomPath());
        var types = EnemyDecoder.DecodeEnemyTypes(rom);

        foreach (var et in types)
        {
            et.TypeId.Should().BeGreaterThanOrEqualTo(0);
            et.Name.Should().NotBeNullOrWhiteSpace();
            et.Health.Should().BeGreaterThanOrEqualTo(0);
            et.Damage.Should().BeGreaterThanOrEqualTo(0);
            et.Speed.Should().BeGreaterThanOrEqualTo(0);
        }
    }

    [Fact]
    public void DecodeEnemyTypes_ContainsKnownEnemies()
    {
        var rom = RomReader.Read(GetRomPath());
        var types = EnemyDecoder.DecodeEnemyTypes(rom);
        var names = types.Select(t => t.Name).ToList();

        // Zelda has well-known enemy types
        names.Should().Contain("Octorok");
        names.Should().Contain("Moblin");
    }

    [Fact]
    public void DecodeEnemyTypes_IncludeRomMetadata()
    {
        var rom = RomReader.Read(GetRomPath());
        var types = EnemyDecoder.DecodeEnemyTypes(rom);

        foreach (var et in types)
        {
            et.RomOffset.Should().BeGreaterThan(0);
            et.RawBytes.Should().NotBeEmpty();
        }
    }

    [Fact]
    public void DecodeEnemyPlacements_ReturnsNonEmptyForOverworld()
    {
        var rom = RomReader.Read(GetRomPath());
        var placements = EnemyDecoder.DecodeEnemyPlacements(rom);
        placements.Should().NotBeEmpty("overworld screens should have enemy placements");
    }

    [Fact]
    public void DecodeEnemyPlacements_HasValidPositionData()
    {
        var rom = RomReader.Read(GetRomPath());
        var placements = EnemyDecoder.DecodeEnemyPlacements(rom);

        foreach (var p in placements)
        {
            p.ScreenId.Should().BeGreaterThanOrEqualTo(0);
            p.EnemyTypeId.Should().BeGreaterThanOrEqualTo(0);
            p.SpawnX.Should().BeGreaterThanOrEqualTo(0);
            p.SpawnY.Should().BeGreaterThanOrEqualTo(0);
            p.Count.Should().BeGreaterThan(0);
        }
    }

    [Fact]
    public void DecodeEnemyPlacements_IncludeRomMetadata()
    {
        var rom = RomReader.Read(GetRomPath());
        var placements = EnemyDecoder.DecodeEnemyPlacements(rom);

        foreach (var p in placements)
        {
            p.RomOffset.Should().BeGreaterThan(0);
            p.RawBytes.Should().NotBeEmpty();
        }
    }

    [Fact]
    public void DecodeEnemyPlacements_CoverMultipleScreens()
    {
        var rom = RomReader.Read(GetRomPath());
        var placements = EnemyDecoder.DecodeEnemyPlacements(rom);

        var uniqueScreens = placements.Select(p => p.ScreenId).Distinct().Count();
        uniqueScreens.Should().BeGreaterThan(10, "enemies should appear on many screens");
    }
}
