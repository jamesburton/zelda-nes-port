namespace ZeldaDecoder.Audio;

/// <summary>
/// NES audio channels.
/// </summary>
public enum AudioChannel
{
    Pulse1,
    Pulse2,
    Triangle,
    Noise,
    DMC
}

/// <summary>
/// A single note event in a music sequence.
/// </summary>
public record NoteEvent
{
    public required int Pitch { get; init; }
    public required int Duration { get; init; }
    public required int Volume { get; init; }
    public required AudioChannel Channel { get; init; }
    public required int RomOffset { get; init; }
}

/// <summary>
/// A music track with per-channel sequence data.
/// </summary>
public record MusicTrack
{
    public required int TrackId { get; init; }
    public required string Name { get; init; }
    public required Dictionary<AudioChannel, List<NoteEvent>> Channels { get; init; }
    public int? LoopPoint { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}

/// <summary>
/// A sound effect.
/// </summary>
public record SoundEffect
{
    public required int EffectId { get; init; }
    public required string Name { get; init; }
    public required List<NoteEvent> Events { get; init; }
    public required int RomOffset { get; init; }
    public required byte[] RawBytes { get; init; }
}

/// <summary>
/// Aggregated audio data from the ROM.
/// </summary>
public record AudioDataCollection
{
    public required List<MusicTrack> Tracks { get; init; }
    public required List<SoundEffect> SoundEffects { get; init; }
}
