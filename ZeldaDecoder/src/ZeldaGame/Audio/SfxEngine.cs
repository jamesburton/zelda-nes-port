namespace ZeldaGame.Audio;

/// <summary>
/// Sound effect engine with channel-stealing and priority system.
/// SFX temporarily take over music channels and release them when complete.
/// </summary>
public class SfxEngine
{
    private readonly MusicEngine _musicEngine;
    private readonly Action<int, double, double, int> _sendToJs;
    private readonly ActiveSfx?[] _activeEffects = new ActiveSfx?[4];

    /// <summary>
    /// Tracks an active sound effect on a channel.
    /// </summary>
    private class ActiveSfx
    {
        public SfxDefinition Definition { get; }
        public int FrameIndex { get; set; }
        public int FramesRemaining { get; set; }

        public ActiveSfx(SfxDefinition definition)
        {
            Definition = definition;
            FrameIndex = 0;
            FramesRemaining = definition.Frames[0].DurationFrames;
        }

        /// <summary>
        /// Advance to next frame. Returns false if SFX is complete.
        /// </summary>
        public bool Advance()
        {
            FrameIndex++;
            if (FrameIndex >= Definition.Frames.Length)
                return false;

            FramesRemaining = Definition.Frames[FrameIndex].DurationFrames;
            return true;
        }

        public SfxFrame CurrentFrame => Definition.Frames[FrameIndex];
    }

    public SfxEngine(MusicEngine musicEngine, Action<int, double, double, int> sendToJs)
    {
        _musicEngine = musicEngine;
        _sendToJs = sendToJs;
    }

    /// <summary>
    /// Play a sound effect. Higher priority SFX can interrupt lower priority on same channel.
    /// Lower priority is rejected if higher is active.
    /// </summary>
    public void PlaySfx(SfxId id)
    {
        var def = SfxData.Get(id);
        int ch = def.PreferredChannel;

        // Check priority
        if (_activeEffects[ch] != null && _activeEffects[ch]!.Definition.Priority > def.Priority)
            return; // Current effect has higher priority

        _activeEffects[ch] = new ActiveSfx(def);
        _musicEngine.StealChannel(ch);

        // Send initial frame
        var frame = def.Frames[0];
        _sendToJs(ch, frame.Frequency, frame.Volume, frame.DutyCycle);
    }

    /// <summary>
    /// Tick all active effects. Called each frame before MusicEngine.Tick().
    /// </summary>
    public void Tick()
    {
        for (int ch = 0; ch < 4; ch++)
        {
            var active = _activeEffects[ch];
            if (active == null) continue;

            active.FramesRemaining--;
            if (active.FramesRemaining <= 0)
            {
                if (!active.Advance())
                {
                    // SFX complete: release channel
                    _activeEffects[ch] = null;
                    _musicEngine.ReleaseChannel(ch);
                    _sendToJs(ch, 0, 0, 0); // Silence the channel
                    continue;
                }
            }

            // Send current frame to JS
            var frame = active.CurrentFrame;
            _sendToJs(ch, frame.Frequency, frame.Volume, frame.DutyCycle);
        }
    }

    /// <summary>
    /// Check if a specific SFX is currently playing.
    /// </summary>
    public bool IsPlaying(SfxId id)
    {
        for (int ch = 0; ch < 4; ch++)
        {
            if (_activeEffects[ch]?.Definition.Id == id)
                return true;
        }
        return false;
    }
}
