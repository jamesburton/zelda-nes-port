using System.Runtime.Versioning;
using ZeldaGame.Audio;
using ZeldaGame.Game;

namespace ZeldaGame.Engine;

/// <summary>
/// Fixed timestep game loop. Accumulates delta time and runs Update() at a fixed rate,
/// then Render() once per frame. Designed to be called from requestAnimationFrame via JS interop.
/// </summary>
public sealed class GameLoop
{
    public const double TargetFrameTime = 1000.0 / 60.0; // 16.67ms
    private const double MaxDelta = 100.0; // Clamp large deltas

    private readonly GameState _gameState;
    private readonly PixelBuffer _pixelBuffer = new();

    private double _lastTimestamp;
    private double _accumulator;
    private bool _initialized;

    // Counters for testing
    public int UpdateCount { get; private set; }
    public int RenderCount { get; private set; }

    public PixelBuffer PixelBuffer => _pixelBuffer;

    public static GameLoop? Instance { get; private set; }

    public GameLoop(GameState gameState)
    {
        _gameState = gameState;
        Instance = this;
    }

    /// <summary>
    /// Called each frame by requestAnimationFrame via JS interop.
    /// </summary>
    public void Tick(double timestamp)
    {
        if (!_initialized)
        {
            _lastTimestamp = timestamp;
            _initialized = true;
            return;
        }

        double delta = timestamp - _lastTimestamp;
        _lastTimestamp = timestamp;

        // Clamp large deltas (tab was backgrounded, etc.)
        if (delta > MaxDelta)
            delta = MaxDelta;

        _accumulator += delta;

        // Fixed timestep updates
        var inputState = InputManager.Instance.GetState();
        while (_accumulator >= TargetFrameTime)
        {
            _gameState.Update(inputState, TargetFrameTime);
            _accumulator -= TargetFrameTime;
            UpdateCount++;
        }

        // Tick audio after update, before render (per plan)
        AudioManager.Instance?.Tick();

        // Render once per frame
        _gameState.Render(_pixelBuffer);
        RenderCount++;

        // Push pixel buffer to canvas
        if (OperatingSystem.IsBrowser())
        {
            JsInterop.RenderFrame(_pixelBuffer.AsSegment());
        }

        // Track input edge detection
        InputManager.Instance.EndFrame();
    }

    /// <summary>
    /// Initialize and start the game loop via JS interop.
    /// Only call this in a browser context.
    /// </summary>
    [SupportedOSPlatform("browser")]
    public void Start()
    {
        JsInterop.InitCanvas(PixelBuffer.Width, PixelBuffer.Height);
        JsInterop.StartGameLoop();
    }
}
