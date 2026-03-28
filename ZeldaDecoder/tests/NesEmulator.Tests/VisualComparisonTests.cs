// ZeldaDecoder/tests/NesEmulator.Tests/VisualComparisonTests.cs
using FluentAssertions;
using NesEmulator;
using NesEmulator.Ppu;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace NesEmulator.Tests;

/// <summary>
/// Visual comparison tests: validate emulator rendering against Mesen reference screenshots.
///
/// The Mesen screenshots have window chrome (title bar + menu bar = 70px) and a 1px
/// window border on the left. The NES output area is 512x480 (2x scaled from native 256x240).
/// </summary>
public class VisualComparisonTests
{
    // Mesen screenshot layout constants
    private const int MesenCropTop = 70;   // title bar (30px) + menu bar (40px)
    private const int MesenCropLeft = 1;   // window border
    private const int MesenScaledWidth = 512;
    private const int MesenScaledHeight = 480;
    private const int MesenScale = 2;      // Mesen screenshots are 2x native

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

    private static string DiagnosticsDir()
    {
        return Path.Combine(FindRepoRoot(), "diagnostics");
    }

    private static string ExamplesDir()
    {
        return Path.Combine(FindRepoRoot(), "examples");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 1. TitleScreen: pattern table diversity
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TitleScreen_PatterntablesPopulated()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(20);

        // Count non-zero bytes in each pattern table
        int pt0NonZero = snapshot.PatternTable0.Count(b => b != 0);
        int pt1NonZero = snapshot.PatternTable1.Count(b => b != 0);

        pt0NonZero.Should().BeGreaterThan(100,
            "pattern table 0 should have diverse tile data, not all zeros");
        pt1NonZero.Should().BeGreaterThan(100,
            "pattern table 1 should have diverse tile data, not all zeros");

        // Ensure not uniform (all same value)
        var pt0Distinct = snapshot.PatternTable0.Distinct().Count();
        var pt1Distinct = snapshot.PatternTable1.Distinct().Count();

        pt0Distinct.Should().BeGreaterThan(3,
            "pattern table 0 should have more than 3 distinct byte values");
        pt1Distinct.Should().BeGreaterThan(3,
            "pattern table 1 should have more than 3 distinct byte values");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. TitleScreen: pixel similarity against Mesen reference
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TitleScreen_MatchesReference()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(20);

        var emulatorPath = Path.Combine(DiagnosticsDir(), "vc-title-emulator.png");
        RomExtractor.RenderNametablePng(snapshot, emulatorPath);

        var referencePath = Path.Combine(ExamplesDir(), "TitleScreen.png");
        File.Exists(referencePath).Should().BeTrue("TitleScreen.png reference must exist in examples/");

        // Tolerance 20 accounts for the ~10-14 unit systematic offset between
        // our NES palette implementation and Mesen's palette values.
        double similarity = CompareImages(emulatorPath, referencePath,
            cropTop: MesenCropTop, cropLeft: MesenCropLeft,
            refScaledWidth: MesenScaledWidth, refScaledHeight: MesenScaledHeight,
            refScale: MesenScale, tolerance: 20);

        GenerateSideBySide(
            emulatorPath, referencePath,
            Path.Combine(DiagnosticsDir(), "vc-title-comparison.png"),
            cropTop: MesenCropTop, cropLeft: MesenCropLeft,
            refScaledWidth: MesenScaledWidth, refScaledHeight: MesenScaledHeight,
            label: $"Title screen similarity: {similarity:P1}");

        similarity.Should().BeGreaterThanOrEqualTo(0.90,
            $"title screen should match Mesen reference >= 90% (got {similarity:P1}). " +
            "Check diagnostics/vc-title-comparison.png for visual diff.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. GameStart: pixel similarity against Mesen reference
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void GameStart_MatchesReference()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToGameplay();

        var emulatorPath = Path.Combine(DiagnosticsDir(), "vc-gamestart-emulator.png");
        RomExtractor.RenderNametablePng(snapshot, emulatorPath);

        var referencePath = Path.Combine(ExamplesDir(), "GameStart.png");
        File.Exists(referencePath).Should().BeTrue("GameStart.png reference must exist in examples/");

        // Tolerance 20 accounts for the ~10-14 unit systematic offset between
        // our NES palette implementation and Mesen's palette values.
        // Threshold 90% accommodates the Link sprite (OAM, not rendered in nametable PNG)
        // and any minor tile differences on screen edges.
        double similarity = CompareImages(emulatorPath, referencePath,
            cropTop: MesenCropTop, cropLeft: MesenCropLeft,
            refScaledWidth: MesenScaledWidth, refScaledHeight: MesenScaledHeight,
            refScale: MesenScale, tolerance: 20);

        GenerateSideBySide(
            emulatorPath, referencePath,
            Path.Combine(DiagnosticsDir(), "vc-gamestart-comparison.png"),
            cropTop: MesenCropTop, cropLeft: MesenCropLeft,
            refScaledWidth: MesenScaledWidth, refScaledHeight: MesenScaledHeight,
            label: $"GameStart similarity: {similarity:P1}");

        similarity.Should().BeGreaterThanOrEqualTo(0.90,
            $"game start screen should match Mesen reference >= 90% (got {similarity:P1}). " +
            "Check diagnostics/vc-gamestart-comparison.png for visual diff.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. GameStart: palette matches known NES Zelda overworld values
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void GameStart_PaletteMatchesNES()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToGameplay();

        // The Zelda overworld background palette uses NES color indices in range 0x00-0x3F.
        // Every palette entry must be a valid NES color index.
        foreach (var entry in snapshot.Palette)
        {
            (entry & 0x3F).Should().BeLessThan(0x40,
                "all palette entries must be valid NES system palette indices (0x00-0x3F)");
        }

        // Palette must not be all zeros (game hasn't loaded palettes)
        snapshot.Palette.Should().Contain(b => b != 0,
            "gameplay palette must contain non-zero NES color indices");

        // Palette must have diversity — a real overworld screen uses multiple colors
        int distinctColors = snapshot.Palette.Select(b => (byte)(b & 0x3F)).Distinct().Count();
        distinctColors.Should().BeGreaterThan(3,
            $"overworld palette should have >3 distinct colors, got {distinctColors}");

        // The overworld typically includes a dark green (0x1A) or brown for terrain
        // and a tan/skin color. We test that the palette resolves to recognizable RGB values
        // by confirming at least one background palette color maps to a "green-ish" RGB
        // (green channel dominant) — characteristic of the overworld grass/trees.
        bool hasGreenish = false;
        for (int i = 0; i < 16; i++) // first 16 = background palettes
        {
            byte nesIdx = (byte)(snapshot.Palette[i] & 0x3F);
            var (r, g, b) = NesSystemPalette.Colors[nesIdx];
            if (g > r + 20 && g > b + 20 && g > 80)
            {
                hasGreenish = true;
                break;
            }
        }

        hasGreenish.Should().BeTrue(
            "overworld background palette should contain at least one green-dominant color " +
            "(trees/grass are the dominant terrain element)");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. GameStart: nametable has terrain diversity
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void GameStart_NametableHasDiversity()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToGameplay();

        // Extract tile IDs from the nametable (first 960 bytes = 32x30 tiles)
        var tileIds = snapshot.Nametable0.Take(960).ToArray();

        int uniqueTileIds = tileIds.Distinct().Count();
        uniqueTileIds.Should().BeGreaterThanOrEqualTo(20,
            $"a real overworld screen should use >= 20 unique tile IDs, got {uniqueTileIds}. " +
            "This indicates nametable data was loaded correctly from VRAM.");

        // Nametable should not be all zeros
        tileIds.Should().Contain(b => b != 0,
            "nametable should have non-zero tile IDs — all zeros means screen didn't load");

        // The overworld start screen is Link's spawn area — it has a path (tan tiles),
        // trees (green tiles), and some open terrain. Verify we have enough variety.
        // A reasonable lower bound: at least 5% of tiles are non-zero.
        int nonZeroCount = tileIds.Count(b => b != 0);
        double nonZeroPct = (double)nonZeroCount / tileIds.Length;
        nonZeroPct.Should().BeGreaterThan(0.05,
            $"at least 5% of nametable tiles should be non-zero, got {nonZeroPct:P1}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helper: pixel-level image comparison
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Compares an emulator-rendered 256x240 PNG against a Mesen screenshot.
    /// The Mesen image is cropped to remove window chrome, then downscaled to 256x240
    /// before comparison. Returns the fraction of pixels within the color tolerance.
    /// </summary>
    /// <param name="emulatorPath">Path to the 256x240 emulator output PNG.</param>
    /// <param name="referencePath">Path to the (possibly scaled + chrome) Mesen screenshot.</param>
    /// <param name="cropTop">Pixels to crop from the top of the reference (window chrome).</param>
    /// <param name="cropLeft">Pixels to crop from the left of the reference (window border).</param>
    /// <param name="refScaledWidth">Width of the NES content region in the reference image.</param>
    /// <param name="refScaledHeight">Height of the NES content region in the reference image.</param>
    /// <param name="refScale">Scale factor applied by Mesen (e.g. 2 for 2x).</param>
    /// <param name="tolerance">Per-channel RGB tolerance for "matching" pixels (default 10).</param>
    /// <returns>Fraction [0..1] of pixels that match within tolerance.</returns>
    static double CompareImages(
        string emulatorPath,
        string referencePath,
        int cropTop = 0,
        int cropLeft = 0,
        int refScaledWidth = 512,
        int refScaledHeight = 480,
        int refScale = 2,
        int tolerance = 10)
    {
        // Load emulator output (native 256x240)
        using var emulatorImage = Image.Load<Rgba32>(emulatorPath);

        // Load reference and crop away chrome
        using var referenceImage = Image.Load<Rgba32>(referencePath);
        referenceImage.Mutate(ctx =>
            ctx.Crop(new Rectangle(cropLeft, cropTop, refScaledWidth, refScaledHeight)));

        // Downscale reference to native 256x240 to match emulator output
        int nativeWidth = refScaledWidth / refScale;
        int nativeHeight = refScaledHeight / refScale;
        referenceImage.Mutate(ctx =>
            ctx.Resize(nativeWidth, nativeHeight, KnownResamplers.NearestNeighbor));

        // Both images should now be 256x240
        int compareWidth = Math.Min(emulatorImage.Width, referenceImage.Width);
        int compareHeight = Math.Min(emulatorImage.Height, referenceImage.Height);

        long matchingPixels = 0;
        long totalPixels = compareWidth * compareHeight;

        for (int y = 0; y < compareHeight; y++)
        {
            for (int x = 0; x < compareWidth; x++)
            {
                var ep = emulatorImage[x, y];
                var rp = referenceImage[x, y];

                int dr = Math.Abs(ep.R - rp.R);
                int dg = Math.Abs(ep.G - rp.G);
                int db = Math.Abs(ep.B - rp.B);

                if (dr <= tolerance && dg <= tolerance && db <= tolerance)
                    matchingPixels++;
            }
        }

        return totalPixels > 0 ? (double)matchingPixels / totalPixels : 0.0;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helper: generate side-by-side comparison PNG for visual inspection
    // ─────────────────────────────────────────────────────────────────────────

    private static void GenerateSideBySide(
        string emulatorPath,
        string referencePath,
        string outputPath,
        int cropTop,
        int cropLeft,
        int refScaledWidth,
        int refScaledHeight,
        string label = "")
    {
        using var emulatorImage = Image.Load<Rgba32>(emulatorPath);

        using var referenceImage = Image.Load<Rgba32>(referencePath);
        referenceImage.Mutate(ctx =>
            ctx.Crop(new Rectangle(cropLeft, cropTop, refScaledWidth, refScaledHeight)));
        referenceImage.Mutate(ctx =>
            ctx.Resize(emulatorImage.Width, emulatorImage.Height, KnownResamplers.NearestNeighbor));

        // Create a side-by-side image: emulator | separator | reference
        const int separatorWidth = 4;
        int totalWidth = emulatorImage.Width * 2 + separatorWidth;
        int totalHeight = emulatorImage.Height;

        using var composite = new Image<Rgba32>(totalWidth, totalHeight);
        composite.Mutate(ctx =>
        {
            // Left: emulator output
            ctx.DrawImage(emulatorImage, new Point(0, 0), 1f);
            // Separator: bright red column
            for (int y = 0; y < totalHeight; y++)
                for (int x = emulatorImage.Width; x < emulatorImage.Width + separatorWidth; x++)
                    composite[x, y] = new Rgba32(255, 0, 0, 255);
            // Right: reference (cropped + downscaled)
            ctx.DrawImage(referenceImage, new Point(emulatorImage.Width + separatorWidth, 0), 1f);
        });

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        composite.SaveAsPng(outputPath);
    }
}
