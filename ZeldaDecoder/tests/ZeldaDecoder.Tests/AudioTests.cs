using FluentAssertions;
using ZeldaDecoder.Audio;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tests;

public class AudioTests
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
    public void DecodeAudio_ReturnsAtLeastThreeTracks()
    {
        var rom = RomReader.Read(GetRomPath());
        var audio = AudioDecoder.DecodeAudio(rom);
        audio.Tracks.Should().HaveCountGreaterThanOrEqualTo(3,
            "Zelda should have at least overworld, dungeon, and title tracks");
    }

    [Fact]
    public void DecodeAudio_TracksHaveMultipleChannels()
    {
        var rom = RomReader.Read(GetRomPath());
        var audio = AudioDecoder.DecodeAudio(rom);

        foreach (var track in audio.Tracks)
        {
            track.Channels.Should().NotBeEmpty("each track should have channel data");
            track.Channels.Values.Should().AllSatisfy(events =>
                events.Should().NotBeEmpty("each channel should have note events"));
        }
    }

    [Fact]
    public void DecodeAudio_SoundEffectsNonEmpty()
    {
        var rom = RomReader.Read(GetRomPath());
        var audio = AudioDecoder.DecodeAudio(rom);
        audio.SoundEffects.Should().NotBeEmpty("Zelda has many sound effects");
    }

    [Fact]
    public void DecodeAudio_TracksIncludeRomMetadata()
    {
        var rom = RomReader.Read(GetRomPath());
        var audio = AudioDecoder.DecodeAudio(rom);

        foreach (var track in audio.Tracks)
        {
            track.RomOffset.Should().BeGreaterThan(0);
            track.RawBytes.Should().NotBeEmpty();
        }
    }

    [Fact]
    public void DecodeAudio_TracksHaveKnownNames()
    {
        var rom = RomReader.Read(GetRomPath());
        var audio = AudioDecoder.DecodeAudio(rom);

        var names = audio.Tracks.Select(t => t.Name).ToList();
        names.Should().Contain("Overworld");
        names.Should().Contain("Dungeon");
        names.Should().Contain("Title");
    }
}
