namespace ZeldaGame.Audio;

/// <summary>
/// Facade coordinating MusicEngine + SfxEngine with correct tick ordering.
/// Provides the public API for all audio operations.
/// </summary>
public class AudioManager
{
    public MusicEngine MusicEngine { get; }
    public SfxEngine SfxEngine { get; }

    private bool _muted;
    private double _musicVolume = 1.0;
    private double _sfxVolume = 1.0;

    // Optional tick hooks for testing tick order
    private readonly Action? _onSfxTick;
    private readonly Action? _onMusicTick;

    /// <summary>Singleton instance for global access (matching GameLoop pattern).</summary>
    public static AudioManager? Instance { get; set; }

    /// <summary>
    /// Create an AudioManager with an injectable JS bridge delegate (for testing).
    /// </summary>
    public AudioManager(
        Action<int, double, double, int> sendToJs,
        Action? onSfxTick = null,
        Action? onMusicTick = null)
    {
        MusicEngine = new MusicEngine(sendToJs);
        SfxEngine = new SfxEngine(MusicEngine, sendToJs);
        _onSfxTick = onSfxTick;
        _onMusicTick = onMusicTick;
    }

    /// <summary>
    /// Tick audio engines. SFX ticks FIRST, then music (critical ordering).
    /// </summary>
    public void Tick()
    {
        _onSfxTick?.Invoke();
        SfxEngine.Tick();

        _onMusicTick?.Invoke();
        MusicEngine.Tick();
    }

    /// <summary>Start playing a music track.</summary>
    public void PlayTrack(MusicTrackId trackId) => MusicEngine.PlayTrack(trackId);

    /// <summary>Stop music playback.</summary>
    public void StopMusic() => MusicEngine.Stop();

    /// <summary>Play a sound effect.</summary>
    public void PlaySfx(SfxId sfxId) => SfxEngine.PlaySfx(sfxId);

    /// <summary>Check if a specific SFX is playing.</summary>
    public bool IsSfxPlaying(SfxId sfxId) => SfxEngine.IsPlaying(sfxId);

    /// <summary>Set muted state.</summary>
    public void SetMuted(bool muted)
    {
        _muted = muted;
    }

    /// <summary>Set music volume (0.0-1.0).</summary>
    public void SetMusicVolume(double volume) => _musicVolume = Math.Clamp(volume, 0, 1);

    /// <summary>Set SFX volume (0.0-1.0).</summary>
    public void SetSfxVolume(double volume) => _sfxVolume = Math.Clamp(volume, 0, 1);

    /// <summary>Whether audio is muted.</summary>
    public bool IsMuted => _muted;

    /// <summary>Current music volume.</summary>
    public double MusicVolume => _musicVolume;

    /// <summary>Current SFX volume.</summary>
    public double SfxVolume => _sfxVolume;
}
