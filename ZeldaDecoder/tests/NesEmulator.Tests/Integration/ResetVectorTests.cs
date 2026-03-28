// ZeldaDecoder/tests/NesEmulator.Tests/Integration/ResetVectorTests.cs
using FluentAssertions;
using NesEmulator;

namespace NesEmulator.Tests.Integration;

public class ResetVectorTests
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

    [Fact]
    public void Reset_SetsPC_ToValidPrgRange()
    {
        var nes = new Nes(FindRom());
        nes.Reset();

        nes.Cpu.PC.Should().BeInRange(0xC000, 0xFFFF,
            "reset vector should point into PRG ROM ($C000-$FFFF)");
    }

    [Fact]
    public void RunOneFrame_DoesNotCrash()
    {
        var nes = new Nes(FindRom());
        nes.Reset();

        var act = () => nes.RunFrames(1);
        act.Should().NotThrow("running 1 frame should not crash");
    }
}
