// ZeldaDecoder/tests/NesEmulator.Tests/GameAnalyzerTests.cs
using FluentAssertions;
using NesEmulator;

namespace NesEmulator.Tests;

public class GameAnalyzerTests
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
    public void GameAnalyzer_ProducesAllOutputFiles()
    {
        var romPath = FindRom();
        var outputDir = DiagnosticsDir();

        var analyzer = new GameAnalyzer(romPath);
        analyzer.Run(outputDir);

        // Verify report
        var reportPath = Path.Combine(outputDir, "rom-analysis.md");
        File.Exists(reportPath).Should().BeTrue("rom-analysis.md should be created");
        var reportText = File.ReadAllText(reportPath);
        reportText.Should().Contain("CHR-RAM", "report should have CHR-RAM section");
        reportText.Should().Contain("Call Graph", "report should have call graph section");
        reportText.Should().Contain("Memory Map", "report should have memory map section");
        reportText.Should().Contain("Bank Switching", "report should have bank switching section");
        reportText.Should().Contain("Level Data", "report should have level data section");

        // Verify raw CSV files
        var ppuCsvPath = Path.Combine(outputDir, "ppu-writes.csv");
        File.Exists(ppuCsvPath).Should().BeTrue("ppu-writes.csv should be created");
        new FileInfo(ppuCsvPath).Length.Should().BeGreaterThan(0, "PPU writes CSV should not be empty");

        var callCsvPath = Path.Combine(outputDir, "call-graph.csv");
        File.Exists(callCsvPath).Should().BeTrue("call-graph.csv should be created");
        new FileInfo(callCsvPath).Length.Should().BeGreaterThan(0, "call graph CSV should not be empty");
    }
}
