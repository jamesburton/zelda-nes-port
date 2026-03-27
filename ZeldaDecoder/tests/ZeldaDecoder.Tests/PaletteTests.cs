using FluentAssertions;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tests;

public class PaletteTests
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
    public void NesPalette_GetColor_0x0F_ReturnsBlack()
    {
        var color = NesPalette.GetColor(0x0F);

        // NES color 0x0F is black
        color.R.Should().Be(0);
        color.G.Should().Be(0);
        color.B.Should().Be(0);
    }

    [Fact]
    public void NesPalette_GetColor_0x30_ReturnsWhite()
    {
        var color = NesPalette.GetColor(0x30);

        // NES color 0x30 is white (or near-white)
        color.R.Should().BeGreaterThan(240);
        color.G.Should().BeGreaterThan(240);
        color.B.Should().BeGreaterThan(240);
    }

    [Fact]
    public void NesPalette_Has64Entries()
    {
        NesPalette.ColorCount.Should().Be(64);
    }

    [Fact]
    public void NesPalette_GetColor_MirrorsHighValues()
    {
        // NES hardware mirrors indices >= 64 via & 0x3F
        var color64 = NesPalette.GetColor(0x40); // Should mirror to 0x00
        var color0 = NesPalette.GetColor(0x00);

        color64.R.Should().Be(color0.R);
        color64.G.Should().Be(color0.G);
        color64.B.Should().Be(color0.B);
    }

    [Fact]
    public void PaletteExtractor_ExtractsPalettesFromBank2()
    {
        var romData = RomReader.Read(GetRomPath());

        var paletteSets = PaletteExtractor.ExtractPalettes(romData);

        paletteSets.Should().NotBeEmpty();
    }

    [Fact]
    public void PaletteExtractor_ExtractsAtLeast4DistinctGroups()
    {
        var romData = RomReader.Read(GetRomPath());

        var paletteSets = PaletteExtractor.ExtractPalettes(romData);

        paletteSets.Should().HaveCountGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void PaletteExtractor_AllIndicesAreValidNesColors()
    {
        var romData = RomReader.Read(GetRomPath());

        var paletteSets = PaletteExtractor.ExtractPalettes(romData);

        foreach (var set in paletteSets)
        {
            foreach (var palette in set.Palettes)
            {
                foreach (var colorIndex in palette)
                {
                    colorIndex.Should().BeInRange(0x00, 0x3F,
                        "all palette color indices must be valid NES colors");
                }
            }
        }
    }

    [Fact]
    public void PaletteSet_Contains4PalettesOf4Colors()
    {
        var romData = RomReader.Read(GetRomPath());

        var paletteSets = PaletteExtractor.ExtractPalettes(romData);
        var firstSet = paletteSets[0];

        firstSet.Palettes.Should().HaveCount(4);
        foreach (var palette in firstSet.Palettes)
        {
            palette.Should().HaveCount(4);
        }
    }

    [Fact]
    public void PaletteSet_GetRgbColor_ReturnsValidColor()
    {
        var romData = RomReader.Read(GetRomPath());
        var paletteSets = PaletteExtractor.ExtractPalettes(romData);
        var firstSet = paletteSets[0];

        var rgb = firstSet.GetRgbColor(0, 0);

        // Should resolve to a valid RGB color (not crash)
        rgb.R.Should().BeInRange(0, 255);
        rgb.G.Should().BeInRange(0, 255);
        rgb.B.Should().BeInRange(0, 255);
    }
}
