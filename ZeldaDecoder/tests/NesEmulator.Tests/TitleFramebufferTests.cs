// ZeldaDecoder/tests/NesEmulator.Tests/TitleFramebufferTests.cs
using FluentAssertions;
using NesEmulator;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace NesEmulator.Tests;

/// <summary>
/// Generates and validates the title screen framebuffer used by the Blazor game engine.
/// GameCanvas.razor fetches game-data/title-framebuffer.bin as a text response and calls
/// Convert.FromBase64String(), so the file must contain base64-encoded RGBA pixel data.
/// </summary>
public class TitleFramebufferTests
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

    /// <summary>
    /// Runs the emulator to frame 60 (title screen with Zelda logo and "PUSH START BUTTON" visible),
    /// renders a 256x240 RGBA framebuffer, saves it as base64 text for the Blazor engine,
    /// and saves a companion PNG for visual comparison.
    /// </summary>
    [Fact]
    public void ExportTitleFramebuffer()
    {
        var extractor = new RomExtractor(FindRom());
        var snapshot = extractor.RunToFrame(60);

        // ── 1. Render the raw RGBA framebuffer ──────────────────────────────
        var rgbaBytes = RomExtractor.RenderFrameBuffer(snapshot);

        rgbaBytes.Should().HaveCount(256 * 240 * 4,
            "RenderFrameBuffer must return exactly 256*240*4 = 245760 bytes");

        // Framebuffer must not be all-black — the title screen has color
        rgbaBytes.Should().Contain(b => b != 0,
            "title screen framebuffer must contain non-zero pixels");

        // ── 2. Save as base64 text to wwwroot/game-data/title-framebuffer.bin ──
        var repoRoot = FindRepoRoot();
        var gameDataDir = Path.Combine(repoRoot, "ZeldaDecoder", "src", "ZeldaGame", "wwwroot", "game-data");
        Directory.CreateDirectory(gameDataDir);

        var framebufferPath = Path.Combine(gameDataDir, "title-framebuffer.bin");
        var base64 = Convert.ToBase64String(rgbaBytes);
        File.WriteAllText(framebufferPath, base64);

        File.Exists(framebufferPath).Should().BeTrue("title-framebuffer.bin must be written");
        new FileInfo(framebufferPath).Length.Should().BeGreaterThan(0,
            "title-framebuffer.bin must not be empty");

        // Verify the round-trip: base64 → bytes → same length
        var roundTripped = Convert.FromBase64String(File.ReadAllText(framebufferPath));
        roundTripped.Should().HaveCount(256 * 240 * 4,
            "round-trip base64 decode must yield 245760 bytes");

        // ── 3. Save companion PNG to diagnostics/ for visual inspection ──────
        var diagnosticsDir = Path.Combine(repoRoot, "diagnostics");
        Directory.CreateDirectory(diagnosticsDir);

        var pngPath = Path.Combine(diagnosticsDir, "title-framebuffer.png");
        SaveRgbaAsPng(rgbaBytes, pngPath);

        File.Exists(pngPath).Should().BeTrue("companion PNG must be written");
        new FileInfo(pngPath).Length.Should().BeGreaterThan(0, "PNG must not be empty");

        // ── 4. Visual similarity against examples/TitleScreen.png ────────────
        var referencePath = Path.Combine(repoRoot, "examples", "TitleScreen.png");
        if (File.Exists(referencePath))
        {
            double similarity = CompareRgbaAgainstMesenReference(rgbaBytes, referencePath);

            // Save side-by-side comparison
            var comparisonPath = Path.Combine(diagnosticsDir, "title-framebuffer-comparison.png");
            GenerateSideBySide(pngPath, referencePath, comparisonPath,
                label: $"Title framebuffer similarity: {similarity:P1}");

            similarity.Should().BeGreaterThanOrEqualTo(0.85,
                $"title screen framebuffer should match TitleScreen.png reference >= 85% " +
                $"(got {similarity:P1}). Check diagnostics/title-framebuffer-comparison.png");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static void SaveRgbaAsPng(byte[] rgba, string path)
    {
        using var image = new Image<Rgba32>(256, 240);
        for (int y = 0; y < 240; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                int offset = (y * 256 + x) * 4;
                image[x, y] = new Rgba32(rgba[offset], rgba[offset + 1], rgba[offset + 2], rgba[offset + 3]);
            }
        }
        image.SaveAsPng(path);
    }

    private static double CompareRgbaAgainstMesenReference(
        byte[] rgba,
        string referencePath,
        int cropTop = 70,   // Mesen: title bar (30px) + menu bar (40px)
        int cropLeft = 1,   // Mesen: window border
        int refScaledWidth = 512,
        int refScaledHeight = 480,
        int refScale = 2,
        int tolerance = 20)
    {
        // Build emulator image from raw RGBA
        using var emulatorImage = new Image<Rgba32>(256, 240);
        for (int y = 0; y < 240; y++)
            for (int x = 0; x < 256; x++)
            {
                int offset = (y * 256 + x) * 4;
                emulatorImage[x, y] = new Rgba32(rgba[offset], rgba[offset + 1], rgba[offset + 2], rgba[offset + 3]);
            }

        using var referenceImage = Image.Load<Rgba32>(referencePath);

        // Crop Mesen chrome, then downscale to native 256x240
        referenceImage.Mutate(ctx =>
            ctx.Crop(new Rectangle(cropLeft, cropTop, refScaledWidth, refScaledHeight)));
        referenceImage.Mutate(ctx =>
            ctx.Resize(refScaledWidth / refScale, refScaledHeight / refScale,
                       KnownResamplers.NearestNeighbor));

        int compareWidth  = Math.Min(emulatorImage.Width,  referenceImage.Width);
        int compareHeight = Math.Min(emulatorImage.Height, referenceImage.Height);
        long matching = 0;
        long total    = compareWidth * compareHeight;

        for (int y = 0; y < compareHeight; y++)
        {
            for (int x = 0; x < compareWidth; x++)
            {
                var ep = emulatorImage[x, y];
                var rp = referenceImage[x, y];
                if (Math.Abs(ep.R - rp.R) <= tolerance &&
                    Math.Abs(ep.G - rp.G) <= tolerance &&
                    Math.Abs(ep.B - rp.B) <= tolerance)
                    matching++;
            }
        }

        return total > 0 ? (double)matching / total : 0.0;
    }

    private static void GenerateSideBySide(
        string emulatorPng,
        string referencePath,
        string outputPath,
        int cropTop = 70,
        int cropLeft = 1,
        int refScaledWidth = 512,
        int refScaledHeight = 480,
        string label = "")
    {
        using var emulatorImage = Image.Load<Rgba32>(emulatorPng);

        using var referenceImage = Image.Load<Rgba32>(referencePath);
        referenceImage.Mutate(ctx =>
            ctx.Crop(new Rectangle(cropLeft, cropTop, refScaledWidth, refScaledHeight)));
        referenceImage.Mutate(ctx =>
            ctx.Resize(emulatorImage.Width, emulatorImage.Height,
                       KnownResamplers.NearestNeighbor));

        const int separatorWidth = 4;
        int totalWidth  = emulatorImage.Width * 2 + separatorWidth;
        int totalHeight = emulatorImage.Height;

        using var composite = new Image<Rgba32>(totalWidth, totalHeight);
        composite.Mutate(ctx =>
        {
            ctx.DrawImage(emulatorImage, new Point(0, 0), 1f);
            for (int y = 0; y < totalHeight; y++)
                for (int x = emulatorImage.Width; x < emulatorImage.Width + separatorWidth; x++)
                    composite[x, y] = new Rgba32(255, 0, 0, 255);
            ctx.DrawImage(referenceImage, new Point(emulatorImage.Width + separatorWidth, 0), 1f);
        });

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        composite.SaveAsPng(outputPath);
    }
}
