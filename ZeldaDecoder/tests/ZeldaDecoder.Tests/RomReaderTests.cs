using FluentAssertions;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tests;

public class RomReaderTests
{
    private static string GetRomPath()
    {
        // Walk up from test output directory to find zelda.nes in project root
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
    public void Read_ZeldaNes_ReturnsCorrectHeader()
    {
        var romData = RomReader.Read(GetRomPath());

        romData.Header.PrgRomBanks.Should().Be(8);
        romData.Header.ChrRomBanks.Should().Be(0);
        romData.Header.Mapper.Should().Be(1);
        romData.Header.HasBatterySram.Should().BeTrue();
        romData.Header.Mirroring.Should().Be(Mirroring.Horizontal);
        romData.Header.HasTrainer.Should().BeFalse();
    }

    [Fact]
    public void Read_ZeldaNes_ReturnsEightPrgBanks()
    {
        var romData = RomReader.Read(GetRomPath());

        romData.PrgBanks.Should().HaveCount(8);
        foreach (var bank in romData.PrgBanks)
        {
            bank.Data.Should().HaveCount(16384);
        }
    }

    [Fact]
    public void Read_ZeldaNes_PrgBank0HasCorrectFirstBytes()
    {
        var romData = RomReader.Read(GetRomPath());

        // Bank 0 starts at offset 16 in the ROM file
        romData.PrgBanks[0].BankIndex.Should().Be(0);
        romData.PrgBanks[0].RomOffset.Should().Be(16);
        // First bytes should not be all zeros (Bank 0 contains tile data)
        romData.PrgBanks[0].Data.Take(16).Should().Contain(b => b != 0);
    }

    [Fact]
    public void Read_InvalidPath_ThrowsFileNotFoundException()
    {
        var act = () => RomReader.Read("nonexistent_rom.nes");

        act.Should().Throw<FileNotFoundException>()
            .WithMessage("*nonexistent_rom.nes*");
    }

    [Fact]
    public void Read_TruncatedFile_ThrowsInvalidDataException()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            // Write just the magic bytes, not enough for a full header
            File.WriteAllBytes(tempFile, new byte[] { 0x4E, 0x45, 0x53, 0x1A, 0x08 });

            var act = () => RomReader.Read(tempFile);

            act.Should().Throw<InvalidDataException>()
                .WithMessage("*truncated*or*header*");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void Read_InvalidMagicBytes_ThrowsInvalidDataException()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(tempFile, new byte[131088]); // Right size, wrong magic

            var act = () => RomReader.Read(tempFile);

            act.Should().Throw<InvalidDataException>()
                .WithMessage("*iNES*magic*");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void Read_ZeldaNes_HeaderHasCorrectRawBytesAndOffset()
    {
        var romData = RomReader.Read(GetRomPath());

        romData.Header.RomOffset.Should().Be(0);
        romData.Header.RawBytes.Should().HaveCount(16);
        // iNES magic bytes
        romData.Header.RawBytes[0].Should().Be(0x4E); // 'N'
        romData.Header.RawBytes[1].Should().Be(0x45); // 'E'
        romData.Header.RawBytes[2].Should().Be(0x53); // 'S'
        romData.Header.RawBytes[3].Should().Be(0x1A);
    }
}
