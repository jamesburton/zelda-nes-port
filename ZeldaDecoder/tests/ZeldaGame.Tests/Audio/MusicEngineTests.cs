using FluentAssertions;
using ZeldaGame.Audio;

namespace ZeldaGame.Tests.Audio;

public class MusicEngineTests
{
    private readonly List<(int Channel, double Frequency, double Volume, int DutyCycle)> _sentCommands = new();

    private MusicEngine CreateEngine()
    {
        return new MusicEngine((ch, freq, vol, duty) =>
            _sentCommands.Add((ch, freq, vol, duty)));
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void PlayTrack_StartsPlaying()
    {
        var engine = CreateEngine();

        engine.PlayTrack(MusicTrackId.Overworld);

        engine.IsPlaying.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Stop_SilencesAllChannels()
    {
        var engine = CreateEngine();
        engine.PlayTrack(MusicTrackId.Overworld);

        engine.Stop();

        engine.IsPlaying.Should().BeFalse();
        // Should have sent volume 0 to all 4 channels
        _sentCommands.Where(c => c.Volume == 0).Should().HaveCountGreaterThanOrEqualTo(4);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Tick_AdvancesNotePosition()
    {
        var engine = CreateEngine();
        engine.PlayTrack(MusicTrackId.Overworld);

        // Tick enough times to advance past first note
        _sentCommands.Clear();
        for (int i = 0; i < 120; i++)
            engine.Tick();

        // Should have sent commands as notes advance
        _sentCommands.Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Tick_SkipsSfxActiveChannels()
    {
        var engine = CreateEngine();
        engine.PlayTrack(MusicTrackId.Overworld);
        engine.StealChannel(0); // Steal Pulse1

        _sentCommands.Clear();
        for (int i = 0; i < 120; i++)
            engine.Tick();

        // Channel 0 should not receive any commands while stolen
        _sentCommands.Where(c => c.Channel == 0).Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void StealChannel_SetsSfxActive()
    {
        var engine = CreateEngine();
        engine.PlayTrack(MusicTrackId.Overworld);

        engine.StealChannel(1);

        engine.Apu.Channels[1].SfxActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void ReleaseChannel_ClearsSfxActive()
    {
        var engine = CreateEngine();
        engine.PlayTrack(MusicTrackId.Overworld);
        engine.StealChannel(1);

        engine.ReleaseChannel(1);

        engine.Apu.Channels[1].SfxActive.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void TrackLoops_WhenReachingEnd()
    {
        var engine = CreateEngine();
        // Use a short track - GameOver
        engine.PlayTrack(MusicTrackId.GameOver);

        // Tick many times to ensure it wraps
        for (int i = 0; i < 600; i++)
            engine.Tick();

        // Engine should still be playing (looped, not stopped)
        engine.IsPlaying.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void PlayTrack_SendsInitialNoteCommands()
    {
        var engine = CreateEngine();

        engine.PlayTrack(MusicTrackId.Overworld);

        // PlayTrack should send the initial note for each active channel
        _sentCommands.Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void MusicData_HasRequiredTracks()
    {
        // Verify all required tracks exist and have data
        var tracks = new[] { MusicTrackId.Overworld, MusicTrackId.Dungeon, MusicTrackId.Title, MusicTrackId.GameOver };

        foreach (var trackId in tracks)
        {
            var track = MusicData.GetTrack(trackId);
            track.Should().NotBeNull();
            track.ChannelEvents.Should().NotBeNull();
            track.ChannelEvents.Length.Should().BeGreaterThanOrEqualTo(1);
        }
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void NesFrequencyTable_HasEntries()
    {
        NesFrequencyTable.NoteFrequencies.Should().NotBeEmpty();
        NesFrequencyTable.NoteFrequencies.Length.Should().BeGreaterThanOrEqualTo(48);
        NesFrequencyTable.Rest.Should().Be(0.0);
    }
}
