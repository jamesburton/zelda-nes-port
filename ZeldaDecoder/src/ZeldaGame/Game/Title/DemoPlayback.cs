using ZeldaGame.Engine;

namespace ZeldaGame.Game.Title;

/// <summary>
/// Pre-scripted input sequence for attract mode / demo playback.
/// Feeds a simple overworld walk pattern for ~15 seconds.
/// </summary>
public sealed class DemoPlayback
{
    /// <summary>
    /// Pre-scripted demo sequence: (direction, duration in frames).
    /// Simple path: walk right, up, right, down, left.
    /// </summary>
    private static readonly (Direction Direction, int Frames)[] Script = new[]
    {
        (Direction.Right, 60),
        (Direction.Up, 30),
        (Direction.Right, 90),
        (Direction.Down, 30),
        (Direction.Left, 60),
    };

    private int _currentStep;
    private int _stepFrame;

    /// <summary>
    /// True when the demo sequence has completed.
    /// </summary>
    public bool IsComplete => _currentStep >= Script.Length;

    /// <summary>
    /// Advances the demo by one frame and returns the current input state.
    /// </summary>
    public InputState Tick()
    {
        if (IsComplete)
            return new InputState(new bool[8], new bool[8]);

        var (direction, _) = Script[_currentStep];

        // Build input state for current direction
        var current = new bool[8];
        var previous = new bool[8];

        switch (direction)
        {
            case Direction.Up: current[(int)NesButton.Up] = true; break;
            case Direction.Down: current[(int)NesButton.Down] = true; break;
            case Direction.Left: current[(int)NesButton.Left] = true; break;
            case Direction.Right: current[(int)NesButton.Right] = true; break;
        }

        _stepFrame++;
        if (_stepFrame >= Script[_currentStep].Frames)
        {
            _currentStep++;
            _stepFrame = 0;
        }

        return new InputState(current, previous);
    }

    /// <summary>
    /// Resets the demo playback to the beginning.
    /// </summary>
    public void Reset()
    {
        _currentStep = 0;
        _stepFrame = 0;
    }
}
