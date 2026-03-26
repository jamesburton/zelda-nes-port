namespace ZeldaGame.Audio;

/// <summary>
/// NES NTSC frequency table covering octaves 1-6.
/// Based on NES APU formula: f = 1789773 / (16 * (period + 1))
/// Indices map to standard note positions (A1=0, A#1=1, ... B6=last).
/// </summary>
public static class NesFrequencyTable
{
    /// <summary>Rest / silence frequency.</summary>
    public const double Rest = 0.0;

    /// <summary>
    /// Note frequencies in Hz from A1 through B6.
    /// 6 octaves x 12 notes = 72 entries.
    /// </summary>
    public static readonly double[] NoteFrequencies =
    {
        // Octave 1: A1-B1
        55.00, 58.27, 61.74,  65.41,  69.30,  73.42,  77.78,  82.41,  87.31,  92.50,  98.00, 103.83,
        // Octave 2: A2-B2 (index 12-23)
        110.00, 116.54, 123.47, 130.81, 138.59, 146.83, 155.56, 164.81, 174.61, 185.00, 196.00, 207.65,
        // Octave 3: A3-B3 (index 24-35)
        220.00, 233.08, 246.94, 261.63, 277.18, 293.66, 311.13, 329.63, 349.23, 369.99, 392.00, 415.30,
        // Octave 4: A4-B4 (index 36-47)
        440.00, 466.16, 493.88, 523.25, 554.37, 587.33, 622.25, 659.26, 698.46, 739.99, 783.99, 830.61,
        // Octave 5: A5-B5 (index 48-59)
        880.00, 932.33, 987.77, 1046.50, 1108.73, 1174.66, 1244.51, 1318.51, 1396.91, 1479.98, 1567.98, 1661.22,
        // Octave 6: A6-B6 (index 60-71)
        1760.00, 1864.66, 1975.53, 2093.00, 2217.46, 2349.32, 2489.02, 2637.02, 2793.83, 2959.96, 3135.96, 3322.44
    };

    // Named note index helpers (relative to A in each octave)
    // Within each octave: A=0, A#=1, B=2, C=3, C#=4, D=5, D#=6, E=7, F=8, F#=9, G=10, G#=11
    // To get a note: octave * 12 + noteOffset  (octave 1 = 0, octave 2 = 1, etc.)

    public const int A = 0, As = 1, B = 2, C = 3, Cs = 4, D = 5, Ds = 6, E = 7, F = 8, Fs = 9, G = 10, Gs = 11;

    /// <summary>Get frequency index for a note in a given octave (1-6).</summary>
    public static int NoteIndex(int octave, int note) => (octave - 1) * 12 + note;
}
