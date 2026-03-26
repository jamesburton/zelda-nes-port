namespace ZeldaGame.Audio;

/// <summary>
/// Identifies a music track.
/// </summary>
public enum MusicTrackId
{
    None,
    Overworld,
    Dungeon,
    Title,
    GameOver,
    Triforce,
    Ending
}

/// <summary>
/// A single note event in a music track channel.
/// </summary>
/// <param name="Channel">Channel index (0-3).</param>
/// <param name="NoteIndex">Index into NesFrequencyTable.NoteFrequencies, or -1 for rest.</param>
/// <param name="Volume">Volume 0.0-1.0.</param>
/// <param name="DurationFrames">Duration in frames at 60fps.</param>
/// <param name="DutyCycle">Pulse duty cycle 0-3 (12.5%, 25%, 50%, 75%).</param>
public record NoteEvent(int Channel, int NoteIndex, double Volume, int DurationFrames, int DutyCycle);

/// <summary>
/// A music track with per-channel note event arrays and loop points.
/// </summary>
/// <param name="ChannelEvents">Note events per channel (up to 4 arrays).</param>
/// <param name="LoopPoints">Per-channel loop-back index.</param>
public record MusicTrack(NoteEvent[][] ChannelEvents, int[] LoopPoints);

/// <summary>
/// Hardcoded NES Zelda music data for all tracks.
/// </summary>
public static class MusicData
{
    // Shorthand helpers
    private static int N(int octave, int note) => NesFrequencyTable.NoteIndex(octave, note);
    private const int REST = -1;

    // Duty cycles
    private const int D50 = 2;  // 50% duty (square)
    private const int D25 = 1;  // 25% duty
    private const int D12 = 0;  // 12.5% duty

    public static MusicTrack GetTrack(MusicTrackId id) => id switch
    {
        MusicTrackId.Overworld => OverworldTrack,
        MusicTrackId.Dungeon => DungeonTrack,
        MusicTrackId.Title => TitleTrack,
        MusicTrackId.GameOver => GameOverTrack,
        MusicTrackId.Triforce => TriforceTrack,
        MusicTrackId.Ending => EndingTrack,
        _ => OverworldTrack
    };

    /// <summary>
    /// Overworld theme - iconic Zelda melody.
    /// Pulse1: melody, Pulse2: harmony, Triangle: bass
    /// </summary>
    private static readonly MusicTrack OverworldTrack = new(
        new[]
        {
            // Channel 0 (Pulse1) - Melody
            new NoteEvent[]
            {
                new(0, N(4, NesFrequencyTable.As), 0.8, 8, D50),   // Bb4
                new(0, N(4, NesFrequencyTable.F), 0.8, 4, D50),    // F4
                new(0, N(4, NesFrequencyTable.F), 0.8, 4, D50),    // F4
                new(0, N(4, NesFrequencyTable.As), 0.8, 4, D50),   // Bb4
                new(0, REST, 0.0, 2, D50),
                new(0, N(4, NesFrequencyTable.Gs), 0.8, 4, D50),   // Ab4
                new(0, N(4, NesFrequencyTable.As), 0.8, 8, D50),   // Bb4
                new(0, N(5, NesFrequencyTable.C), 0.8, 8, D50),    // C5
                new(0, N(5, NesFrequencyTable.D), 0.8, 8, D50),    // D5
                new(0, N(5, NesFrequencyTable.Ds), 0.8, 12, D50),  // Eb5
                new(0, N(5, NesFrequencyTable.F), 0.8, 8, D50),    // F5
                new(0, N(5, NesFrequencyTable.D), 0.8, 4, D50),    // D5
                new(0, N(5, NesFrequencyTable.C), 0.8, 8, D50),    // C5
                new(0, N(4, NesFrequencyTable.As), 0.8, 4, D50),   // Bb4
                new(0, N(5, NesFrequencyTable.C), 0.8, 4, D50),    // C5
                new(0, N(4, NesFrequencyTable.As), 0.8, 8, D50),   // Bb4
                new(0, N(4, NesFrequencyTable.Gs), 0.8, 4, D50),   // Ab4
                new(0, N(4, NesFrequencyTable.F), 0.8, 4, D50),    // F4
                new(0, N(4, NesFrequencyTable.Gs), 0.8, 8, D50),   // Ab4
                new(0, N(4, NesFrequencyTable.F), 0.8, 12, D50),   // F4
                new(0, REST, 0.0, 8, D50),
            },
            // Channel 1 (Pulse2) - Harmony
            new NoteEvent[]
            {
                new(1, N(3, NesFrequencyTable.F), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.D), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.F), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.Gs), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.As), 0.5, 8, D25),
                new(1, N(4, NesFrequencyTable.C), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.As), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.Gs), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.F), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.Gs), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.F), 0.5, 8, D25),
                new(1, N(3, NesFrequencyTable.D), 0.5, 8, D25),
                new(1, REST, 0.0, 8, D25),
            },
            // Channel 2 (Triangle) - Bass
            new NoteEvent[]
            {
                new(2, N(2, NesFrequencyTable.As), 0.7, 16, 0),
                new(2, N(2, NesFrequencyTable.F), 0.7, 16, 0),
                new(2, N(2, NesFrequencyTable.Gs), 0.7, 16, 0),
                new(2, N(2, NesFrequencyTable.As), 0.7, 16, 0),
                new(2, N(3, NesFrequencyTable.C), 0.7, 16, 0),
                new(2, N(2, NesFrequencyTable.As), 0.7, 16, 0),
                new(2, N(2, NesFrequencyTable.Gs), 0.7, 16, 0),
                new(2, N(2, NesFrequencyTable.F), 0.7, 16, 0),
            },
        },
        new[] { 0, 0, 0 }
    );

    /// <summary>
    /// Dungeon theme - minor key, ominous repeating pattern.
    /// </summary>
    private static readonly MusicTrack DungeonTrack = new(
        new[]
        {
            // Channel 0 (Pulse1) - Eerie melody
            new NoteEvent[]
            {
                new(0, N(3, NesFrequencyTable.Gs), 0.7, 12, D25),
                new(0, N(3, NesFrequencyTable.A), 0.7, 4, D25),
                new(0, N(3, NesFrequencyTable.Gs), 0.7, 12, D25),
                new(0, REST, 0.0, 4, D25),
                new(0, N(3, NesFrequencyTable.Gs), 0.7, 12, D25),
                new(0, N(3, NesFrequencyTable.G), 0.7, 4, D25),
                new(0, N(3, NesFrequencyTable.Gs), 0.7, 12, D25),
                new(0, REST, 0.0, 4, D25),
                new(0, N(3, NesFrequencyTable.Gs), 0.7, 6, D25),
                new(0, N(4, NesFrequencyTable.C), 0.7, 6, D25),
                new(0, N(4, NesFrequencyTable.Ds), 0.7, 6, D25),
                new(0, N(4, NesFrequencyTable.C), 0.7, 6, D25),
                new(0, N(3, NesFrequencyTable.Gs), 0.7, 12, D25),
                new(0, REST, 0.0, 8, D25),
            },
            // Channel 1 (Pulse2) - Counter melody
            new NoteEvent[]
            {
                new(1, N(3, NesFrequencyTable.Ds), 0.4, 16, D12),
                new(1, N(3, NesFrequencyTable.E), 0.4, 16, D12),
                new(1, N(3, NesFrequencyTable.Ds), 0.4, 16, D12),
                new(1, N(3, NesFrequencyTable.C), 0.4, 16, D12),
                new(1, N(3, NesFrequencyTable.Ds), 0.4, 16, D12),
                new(1, REST, 0.0, 16, D12),
            },
            // Channel 2 (Triangle) - Bass drone
            new NoteEvent[]
            {
                new(2, N(2, NesFrequencyTable.Gs), 0.6, 32, 0),
                new(2, N(2, NesFrequencyTable.E), 0.6, 32, 0),
                new(2, N(2, NesFrequencyTable.Gs), 0.6, 32, 0),
            },
        },
        new[] { 0, 0, 0 }
    );

    /// <summary>
    /// Title screen fanfare.
    /// </summary>
    private static readonly MusicTrack TitleTrack = new(
        new[]
        {
            // Channel 0 (Pulse1) - Fanfare melody
            new NoteEvent[]
            {
                new(0, N(4, NesFrequencyTable.A), 0.9, 8, D50),
                new(0, N(4, NesFrequencyTable.E), 0.9, 8, D50),
                new(0, N(4, NesFrequencyTable.A), 0.9, 4, D50),
                new(0, N(4, NesFrequencyTable.B), 0.9, 4, D50),
                new(0, N(5, NesFrequencyTable.Cs), 0.9, 8, D50),
                new(0, N(5, NesFrequencyTable.D), 0.9, 8, D50),
                new(0, N(5, NesFrequencyTable.E), 0.9, 16, D50),
                new(0, REST, 0.0, 8, D50),
                new(0, N(4, NesFrequencyTable.Gs), 0.9, 8, D50),
                new(0, N(4, NesFrequencyTable.A), 0.9, 8, D50),
                new(0, N(4, NesFrequencyTable.B), 0.9, 4, D50),
                new(0, N(5, NesFrequencyTable.C), 0.9, 4, D50),
                new(0, N(5, NesFrequencyTable.D), 0.9, 8, D50),
                new(0, N(5, NesFrequencyTable.E), 0.9, 16, D50),
                new(0, REST, 0.0, 16, D50),
            },
            // Channel 1 (Pulse2) - Harmony
            new NoteEvent[]
            {
                new(1, N(3, NesFrequencyTable.A), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.E), 0.5, 16, D25),
                new(1, N(4, NesFrequencyTable.A), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.D), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.E), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.A), 0.5, 16, D25),
                new(1, REST, 0.0, 16, D25),
            },
            // Channel 2 (Triangle) - Bass
            new NoteEvent[]
            {
                new(2, N(2, NesFrequencyTable.A), 0.7, 32, 0),
                new(2, N(2, NesFrequencyTable.E), 0.7, 32, 0),
                new(2, N(2, NesFrequencyTable.D), 0.7, 32, 0),
            },
        },
        new[] { 0, 0, 0 }
    );

    /// <summary>
    /// Game over - short descending phrase.
    /// </summary>
    private static readonly MusicTrack GameOverTrack = new(
        new[]
        {
            // Channel 0 (Pulse1) - Descending phrase
            new NoteEvent[]
            {
                new(0, N(5, NesFrequencyTable.E), 0.8, 8, D50),
                new(0, N(5, NesFrequencyTable.D), 0.8, 8, D50),
                new(0, N(5, NesFrequencyTable.C), 0.8, 8, D50),
                new(0, N(4, NesFrequencyTable.B), 0.8, 8, D50),
                new(0, N(4, NesFrequencyTable.A), 0.8, 8, D50),
                new(0, N(4, NesFrequencyTable.Gs), 0.8, 8, D50),
                new(0, N(4, NesFrequencyTable.A), 0.8, 16, D50),
                new(0, REST, 0.0, 30, D50),
            },
            // Channel 1 (Pulse2) - Harmony
            new NoteEvent[]
            {
                new(1, N(4, NesFrequencyTable.C), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.A), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.E), 0.5, 16, D25),
                new(1, N(3, NesFrequencyTable.A), 0.5, 24, D25),
                new(1, REST, 0.0, 30, D25),
            },
            // Channel 2 (Triangle) - Bass
            new NoteEvent[]
            {
                new(2, N(2, NesFrequencyTable.A), 0.6, 32, 0),
                new(2, N(2, NesFrequencyTable.E), 0.6, 32, 0),
                new(2, N(2, NesFrequencyTable.A), 0.6, 30, 0),
            },
        },
        new[] { 0, 0, 0 }
    );

    /// <summary>
    /// Triforce acquisition fanfare.
    /// </summary>
    private static readonly MusicTrack TriforceTrack = new(
        new[]
        {
            new NoteEvent[]
            {
                new(0, N(4, NesFrequencyTable.A), 0.9, 6, D50),
                new(0, N(4, NesFrequencyTable.B), 0.9, 6, D50),
                new(0, N(5, NesFrequencyTable.Cs), 0.9, 6, D50),
                new(0, N(5, NesFrequencyTable.D), 0.9, 6, D50),
                new(0, N(5, NesFrequencyTable.E), 0.9, 6, D50),
                new(0, N(5, NesFrequencyTable.Fs), 0.9, 6, D50),
                new(0, N(5, NesFrequencyTable.Gs), 0.9, 6, D50),
                new(0, N(6, NesFrequencyTable.A), 0.9, 24, D50),
                new(0, REST, 0.0, 30, D50),
            },
            new NoteEvent[]
            {
                new(1, N(3, NesFrequencyTable.A), 0.5, 12, D25),
                new(1, N(4, NesFrequencyTable.Cs), 0.5, 12, D25),
                new(1, N(4, NesFrequencyTable.E), 0.5, 12, D25),
                new(1, N(4, NesFrequencyTable.A), 0.5, 24, D25),
                new(1, REST, 0.0, 30, D25),
            },
            new NoteEvent[]
            {
                new(2, N(2, NesFrequencyTable.A), 0.7, 24, 0),
                new(2, N(3, NesFrequencyTable.A), 0.7, 24, 0),
                new(2, REST, 0.0, 30, 0),
            },
        },
        new[] { 0, 0, 0 }
    );

    /// <summary>
    /// Ending theme - triumphant.
    /// </summary>
    private static readonly MusicTrack EndingTrack = new(
        new[]
        {
            new NoteEvent[]
            {
                new(0, N(5, NesFrequencyTable.C), 0.9, 8, D50),
                new(0, N(5, NesFrequencyTable.E), 0.9, 8, D50),
                new(0, N(5, NesFrequencyTable.G), 0.9, 8, D50),
                new(0, N(6, NesFrequencyTable.C), 0.9, 16, D50),
                new(0, N(5, NesFrequencyTable.G), 0.9, 8, D50),
                new(0, N(6, NesFrequencyTable.C), 0.9, 24, D50),
                new(0, REST, 0.0, 16, D50),
            },
            new NoteEvent[]
            {
                new(1, N(4, NesFrequencyTable.E), 0.5, 16, D25),
                new(1, N(4, NesFrequencyTable.G), 0.5, 16, D25),
                new(1, N(5, NesFrequencyTable.C), 0.5, 16, D25),
                new(1, N(5, NesFrequencyTable.E), 0.5, 24, D25),
                new(1, REST, 0.0, 16, D25),
            },
            new NoteEvent[]
            {
                new(2, N(2, NesFrequencyTable.C), 0.7, 32, 0),
                new(2, N(3, NesFrequencyTable.C), 0.7, 32, 0),
                new(2, REST, 0.0, 16, 0),
            },
        },
        new[] { 0, 0, 0 }
    );
}
