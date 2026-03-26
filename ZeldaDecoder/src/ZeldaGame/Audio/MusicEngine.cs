namespace ZeldaGame.Audio;

/// <summary>
/// Tick-driven music sequencer. Each frame, advances note positions on all 4 channels
/// and sends frequency/volume/duty commands to the JS audio bridge.
/// Uses an injectable action delegate for testability without a browser context.
/// </summary>
public class MusicEngine
{
    private readonly Action<int, double, double, int> _sendToJs;
    private MusicTrack? _currentTrack;
    private int[] _positions = new int[4];
    private int[] _framesRemaining = new int[4];

    public NesApu Apu { get; } = new();
    public bool IsPlaying { get; private set; }

    /// <summary>
    /// Create a MusicEngine with an injectable JS bridge delegate.
    /// </summary>
    /// <param name="sendToJs">Action(channel, frequency, volume, dutyCycle)</param>
    public MusicEngine(Action<int, double, double, int> sendToJs)
    {
        _sendToJs = sendToJs;
    }

    /// <summary>
    /// Start playing a music track.
    /// </summary>
    public void PlayTrack(MusicTrackId id)
    {
        if (id == MusicTrackId.None)
        {
            Stop();
            return;
        }

        _currentTrack = MusicData.GetTrack(id);
        IsPlaying = true;

        for (int ch = 0; ch < _currentTrack.ChannelEvents.Length; ch++)
        {
            _positions[ch] = 0;
            _framesRemaining[ch] = 0;
            Apu.Channels[ch].SfxActive = false;
        }

        // Send initial notes
        for (int ch = 0; ch < _currentTrack.ChannelEvents.Length; ch++)
        {
            if (_currentTrack.ChannelEvents[ch].Length > 0)
            {
                SendNote(ch, _currentTrack.ChannelEvents[ch][0]);
            }
        }
    }

    /// <summary>
    /// Stop all music playback, silence all channels.
    /// </summary>
    public void Stop()
    {
        IsPlaying = false;
        _currentTrack = null;

        for (int ch = 0; ch < 4; ch++)
        {
            _sendToJs(ch, 0, 0, 0);
            Apu.Channels[ch].Volume = 0;
            Apu.Channels[ch].Active = false;
        }
    }

    /// <summary>
    /// Called each frame. Decrements frame counters and advances to next notes.
    /// </summary>
    public void Tick()
    {
        if (!IsPlaying || _currentTrack == null) return;

        for (int ch = 0; ch < _currentTrack.ChannelEvents.Length; ch++)
        {
            if (Apu.Channels[ch].SfxActive) continue;

            var events = _currentTrack.ChannelEvents[ch];
            if (events.Length == 0) continue;

            _framesRemaining[ch]--;
            if (_framesRemaining[ch] <= 0)
            {
                // Advance to next note
                _positions[ch]++;
                if (_positions[ch] >= events.Length)
                {
                    // Loop back
                    int loopPoint = ch < _currentTrack.LoopPoints.Length
                        ? _currentTrack.LoopPoints[ch]
                        : 0;
                    _positions[ch] = loopPoint;
                }

                SendNote(ch, events[_positions[ch]]);
            }
        }
    }

    /// <summary>
    /// Mark a channel as stolen by SFX (music skips it).
    /// </summary>
    public void StealChannel(int ch)
    {
        if (ch >= 0 && ch < 4)
            Apu.Channels[ch].SfxActive = true;
    }

    /// <summary>
    /// Release a channel back to music after SFX completes.
    /// </summary>
    public void ReleaseChannel(int ch)
    {
        if (ch >= 0 && ch < 4)
            Apu.Channels[ch].SfxActive = false;
    }

    private void SendNote(int ch, NoteEvent note)
    {
        _framesRemaining[ch] = note.DurationFrames;

        double freq = note.NoteIndex >= 0 && note.NoteIndex < NesFrequencyTable.NoteFrequencies.Length
            ? NesFrequencyTable.NoteFrequencies[note.NoteIndex]
            : 0;

        Apu.Channels[ch].Frequency = freq;
        Apu.Channels[ch].Volume = note.Volume;
        Apu.Channels[ch].DutyCycle = note.DutyCycle;
        Apu.Channels[ch].Active = note.Volume > 0;

        _sendToJs(ch, freq, note.Volume, note.DutyCycle);
    }
}
