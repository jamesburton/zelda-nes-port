using FluentAssertions;
using ZeldaGame.Audio;

namespace ZeldaGame.Tests.Audio;

public class NesApuTests
{
    [Fact]
    [Trait("Category", "Phase4")]
    public void NesApu_Has4Channels()
    {
        var apu = new NesApu();
        apu.Channels.Should().HaveCount(4);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void Channels_DefaultToZeroVolumeAndInactive()
    {
        var apu = new NesApu();

        foreach (var ch in apu.Channels)
        {
            ch.Frequency.Should().Be(0);
            ch.Volume.Should().Be(0);
            ch.DutyCycle.Should().Be(0);
            ch.Active.Should().BeFalse();
            ch.SfxActive.Should().BeFalse();
        }
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void SfxActive_CanBeSetPerChannel()
    {
        var apu = new NesApu();

        apu.Channels[1].SfxActive = true;

        apu.Channels[0].SfxActive.Should().BeFalse();
        apu.Channels[1].SfxActive.Should().BeTrue();
        apu.Channels[2].SfxActive.Should().BeFalse();
        apu.Channels[3].SfxActive.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void ChannelType_EnumHas4Values()
    {
        Enum.GetValues<ChannelType>().Should().HaveCount(4);
        ((int)ChannelType.Pulse1).Should().Be(0);
        ((int)ChannelType.Pulse2).Should().Be(1);
        ((int)ChannelType.Triangle).Should().Be(2);
        ((int)ChannelType.Noise).Should().Be(3);
    }
}
