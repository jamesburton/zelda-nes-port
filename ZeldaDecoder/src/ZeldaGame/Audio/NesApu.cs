namespace ZeldaGame.Audio;

/// <summary>
/// NES APU channel types: 2 pulse (variable duty), 1 triangle, 1 noise.
/// </summary>
public enum ChannelType
{
    Pulse1 = 0,
    Pulse2 = 1,
    Triangle = 2,
    Noise = 3
}

/// <summary>
/// State of a single APU channel.
/// </summary>
public class ChannelState
{
    public double Frequency { get; set; }
    public double Volume { get; set; }
    public int DutyCycle { get; set; }
    public bool Active { get; set; }
    public bool SfxActive { get; set; }
}

/// <summary>
/// NES APU 4-channel state model.
/// </summary>
public class NesApu
{
    public ChannelState[] Channels { get; } = new ChannelState[4];

    public NesApu()
    {
        for (int i = 0; i < 4; i++)
            Channels[i] = new ChannelState();
    }
}
