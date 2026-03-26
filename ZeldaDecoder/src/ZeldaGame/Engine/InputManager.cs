namespace ZeldaGame.Engine;

public enum NesButton
{
    Up, Down, Left, Right, A, B, Start, Select
}

public enum Direction
{
    None, Up, Down, Left, Right
}

public enum ControlScheme
{
    ArrowsZX,
    WASDJK
}

/// <summary>
/// Tracks keyboard state and maps to NES controller buttons.
/// Supports two control schemes: ArrowsZX and WASDJK.
/// </summary>
public sealed class InputManager
{
    // ArrowsZX: ArrowUp=38, ArrowDown=40, ArrowLeft=37, ArrowRight=39, Z=90(B), X=88(A), Enter=13(Start), Shift=16(Select)
    // WASDJK:   W=87(Up), S=83(Down), A=65(Left), D=68(Right), J=74(B), K=75(A), Enter=13(Start), Shift=16(Select)

    private static readonly Dictionary<ControlScheme, Dictionary<int, NesButton>> KeyMappings = new()
    {
        [ControlScheme.ArrowsZX] = new Dictionary<int, NesButton>
        {
            [38] = NesButton.Up,
            [40] = NesButton.Down,
            [37] = NesButton.Left,
            [39] = NesButton.Right,
            [90] = NesButton.B,      // Z = Sword
            [88] = NesButton.A,      // X = Item
            [13] = NesButton.Start,  // Enter
            [16] = NesButton.Select  // Shift
        },
        [ControlScheme.WASDJK] = new Dictionary<int, NesButton>
        {
            [87] = NesButton.Up,     // W
            [83] = NesButton.Down,   // S
            [65] = NesButton.Left,   // A
            [68] = NesButton.Right,  // D
            [74] = NesButton.B,      // J = Sword
            [75] = NesButton.A,      // K = Item
            [13] = NesButton.Start,  // Enter
            [16] = NesButton.Select  // Shift
        }
    };

    private readonly HashSet<int> _keysDown = new();
    private readonly bool[] _currentButtons = new bool[8];
    private readonly bool[] _previousButtons = new bool[8];

    // Non-NES key edge detection (M=77, +=187/107, -=189/109)
    private readonly HashSet<int> _nonNesKeysJustPressed = new();
    private readonly HashSet<int> _nonNesKeysProcessed = new();

    private ControlScheme _activeScheme = ControlScheme.ArrowsZX;

    public ControlScheme ActiveScheme
    {
        get => _activeScheme;
        set
        {
            _activeScheme = value;
            UpdateButtonState();
        }
    }

    public static InputManager Instance { get; } = new();

    public void KeyDown(int keyCode)
    {
        _keysDown.Add(keyCode);
        UpdateButtonState();

        // Track non-NES keys for edge detection
        if (!_nonNesKeysProcessed.Contains(keyCode))
        {
            _nonNesKeysJustPressed.Add(keyCode);
            _nonNesKeysProcessed.Add(keyCode);
        }
    }

    public void KeyUp(int keyCode)
    {
        _keysDown.Remove(keyCode);
        UpdateButtonState();
        _nonNesKeysProcessed.Remove(keyCode);
    }

    /// <summary>
    /// Returns true if the given non-NES key was just pressed this frame (one-shot).
    /// Consumes the event so subsequent calls return false.
    /// </summary>
    public bool ConsumeKeyPress(int keyCode)
    {
        return _nonNesKeysJustPressed.Remove(keyCode);
    }

    /// <summary>
    /// Call at the end of each frame to track previous state for edge detection.
    /// </summary>
    public void EndFrame()
    {
        Array.Copy(_currentButtons, _previousButtons, _currentButtons.Length);
        _nonNesKeysJustPressed.Clear();
    }

    public InputState GetState()
    {
        return new InputState(_currentButtons, _previousButtons);
    }

    private void UpdateButtonState()
    {
        Array.Clear(_currentButtons, 0, _currentButtons.Length);

        var mapping = KeyMappings[ActiveScheme];
        foreach (var keyCode in _keysDown)
        {
            if (mapping.TryGetValue(keyCode, out var button))
            {
                _currentButtons[(int)button] = true;
            }
        }
    }
}

/// <summary>
/// Immutable snapshot of the current input state.
/// </summary>
public readonly struct InputState
{
    private readonly bool[] _current;
    private readonly bool[] _previous;

    public InputState(bool[] current, bool[] previous)
    {
        // Copy to make this a snapshot
        _current = (bool[])current.Clone();
        _previous = (bool[])previous.Clone();
    }

    /// <summary>
    /// Returns true if the button is currently held down.
    /// </summary>
    public bool IsPressed(NesButton button) => _current[(int)button];

    /// <summary>
    /// Returns true if the button was just pressed this frame (not held from previous frame).
    /// </summary>
    public bool IsButtonDown(NesButton button) =>
        _current[(int)button] && !_previous[(int)button];

    /// <summary>
    /// Returns the current D-pad direction. Priority: Up > Down > Left > Right.
    /// </summary>
    public Direction GetDirection()
    {
        if (_current[(int)NesButton.Up]) return Direction.Up;
        if (_current[(int)NesButton.Down]) return Direction.Down;
        if (_current[(int)NesButton.Left]) return Direction.Left;
        if (_current[(int)NesButton.Right]) return Direction.Right;
        return Direction.None;
    }
}
