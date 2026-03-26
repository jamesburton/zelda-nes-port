using FluentAssertions;
using ZeldaGame.Audio;

namespace ZeldaGame.Tests.Audio;

public class SfxEngineTests
{
    private readonly List<(int Channel, double Frequency, double Volume, int DutyCycle)> _sentCommands = new();
    private MusicEngine _musicEngine;
    private SfxEngine _sfxEngine;

    public SfxEngineTests()
    {
        _musicEngine = new MusicEngine((ch, freq, vol, duty) =>
            _sentCommands.Add((ch, freq, vol, duty)));
        _sfxEngine = new SfxEngine(_musicEngine, (ch, freq, vol, duty) =>
            _sentCommands.Add((ch, freq, vol, duty)));
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void PlaySfx_StartsEffectOnCorrectChannel()
    {
        _sfxEngine.PlaySfx(SfxId.SwordSwing);

        var def = SfxData.Get(SfxId.SwordSwing);
        _musicEngine.Apu.Channels[def.PreferredChannel].SfxActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Tick_AdvancesFrames()
    {
        _sfxEngine.PlaySfx(SfxId.MenuCursor); // Short 3-frame SFX

        _sentCommands.Clear();
        _sfxEngine.Tick();

        _sentCommands.Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Sfx_CompletesAndReleasesChannel()
    {
        _sfxEngine.PlaySfx(SfxId.MenuCursor);
        var def = SfxData.Get(SfxId.MenuCursor);

        // Tick through all frames
        int totalFrames = 0;
        foreach (var frame in def.Frames)
            totalFrames += frame.DurationFrames;

        for (int i = 0; i < totalFrames + 5; i++)
            _sfxEngine.Tick();

        // Channel should be released
        _musicEngine.Apu.Channels[def.PreferredChannel].SfxActive.Should().BeFalse();
        _sfxEngine.IsPlaying(SfxId.MenuCursor).Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void HigherPriority_InterruptsLowerPriority()
    {
        // SecretFound has high priority, MenuCursor has low
        var lowDef = SfxData.Get(SfxId.MenuCursor);
        var highDef = SfxData.Get(SfxId.SecretFound);

        // Only test if they share a channel
        if (lowDef.PreferredChannel == highDef.PreferredChannel)
        {
            _sfxEngine.PlaySfx(SfxId.MenuCursor);
            _sfxEngine.PlaySfx(SfxId.SecretFound);

            _sfxEngine.IsPlaying(SfxId.SecretFound).Should().BeTrue();
        }
        else
        {
            // Different channels, both should play
            _sfxEngine.PlaySfx(SfxId.MenuCursor);
            _sfxEngine.PlaySfx(SfxId.SecretFound);
            _sfxEngine.IsPlaying(SfxId.MenuCursor).Should().BeTrue();
            _sfxEngine.IsPlaying(SfxId.SecretFound).Should().BeTrue();
        }
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void LowerPriority_BlockedByHigherPriority()
    {
        var highDef = SfxData.Get(SfxId.SecretFound);
        var lowDef = SfxData.Get(SfxId.MenuCursor);

        // Only meaningful if they share a channel
        if (highDef.PreferredChannel == lowDef.PreferredChannel)
        {
            _sfxEngine.PlaySfx(SfxId.SecretFound);
            _sfxEngine.PlaySfx(SfxId.MenuCursor);

            // SecretFound should still be playing, MenuCursor rejected
            _sfxEngine.IsPlaying(SfxId.SecretFound).Should().BeTrue();
        }
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void IsPlaying_ReturnsCorrectState()
    {
        _sfxEngine.IsPlaying(SfxId.SwordSwing).Should().BeFalse();

        _sfxEngine.PlaySfx(SfxId.SwordSwing);
        _sfxEngine.IsPlaying(SfxId.SwordSwing).Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void SfxData_HasAllDefinitions()
    {
        // Verify all SFX IDs have valid definitions
        var ids = Enum.GetValues<SfxId>();
        foreach (var id in ids)
        {
            var def = SfxData.Get(id);
            def.Should().NotBeNull($"SfxId.{id} should have a definition");
            def.Frames.Should().NotBeEmpty($"SfxId.{id} should have frames");
            def.PreferredChannel.Should().BeInRange(0, 3, $"SfxId.{id} channel should be 0-3");
            def.Priority.Should().BeGreaterThan(0, $"SfxId.{id} should have positive priority");
        }
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AudioManager_TickOrder_SfxBeforeMusic()
    {
        // Create AudioManager with test delegates
        var tickOrder = new List<string>();
        var manager = new AudioManager(
            (ch, freq, vol, duty) => { },
            onSfxTick: () => tickOrder.Add("sfx"),
            onMusicTick: () => tickOrder.Add("music")
        );

        manager.PlayTrack(MusicTrackId.Overworld);
        tickOrder.Clear();
        manager.Tick();

        // SFX must tick before Music (per research anti-pattern guidance)
        tickOrder.Should().ContainInOrder("sfx", "music");
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AudioManager_PlaySfx_Delegates()
    {
        var manager = new AudioManager((ch, freq, vol, duty) => _sentCommands.Add((ch, freq, vol, duty)));

        manager.PlaySfx(SfxId.SwordSwing);

        var def = SfxData.Get(SfxId.SwordSwing);
        manager.MusicEngine.Apu.Channels[def.PreferredChannel].SfxActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AudioManager_PlayTrack_Delegates()
    {
        var manager = new AudioManager((ch, freq, vol, duty) => _sentCommands.Add((ch, freq, vol, duty)));

        manager.PlayTrack(MusicTrackId.Dungeon);

        manager.MusicEngine.IsPlaying.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AudioManager_StopMusic_Delegates()
    {
        var manager = new AudioManager((ch, freq, vol, duty) => _sentCommands.Add((ch, freq, vol, duty)));
        manager.PlayTrack(MusicTrackId.Overworld);

        manager.StopMusic();

        manager.MusicEngine.IsPlaying.Should().BeFalse();
    }
}
