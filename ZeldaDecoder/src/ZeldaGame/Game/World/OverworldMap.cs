using ZeldaGame.Data;

namespace ZeldaGame.Game.World;

/// <summary>
/// Direction for screen transitions.
/// </summary>
public enum TransitionDirection
{
    Up,
    Down,
    Left,
    Right
}

/// <summary>
/// Manages the 16x8 grid of overworld screens.
/// Tracks current screen position and provides neighbor access.
/// </summary>
public sealed class OverworldMap
{
    public const int GridCols = 16;
    public const int GridRows = 8;
    public const int TotalScreens = GridCols * GridRows; // 128

    private readonly ScreenEntry?[,] _screens = new ScreenEntry?[GridCols, GridRows];

    public int CurrentRow { get; private set; } = 7;
    public int CurrentCol { get; private set; } = 7;

    public void Initialize(ScreenEntry[] screens)
    {
        foreach (var screen in screens)
        {
            if (screen.Col >= 0 && screen.Col < GridCols &&
                screen.Row >= 0 && screen.Row < GridRows)
            {
                _screens[screen.Col, screen.Row] = screen;
            }
        }
    }

    public ScreenEntry? GetCurrentScreen()
    {
        return GetScreen(CurrentRow, CurrentCol);
    }

    public ScreenEntry? GetScreen(int row, int col)
    {
        if (col < 0 || col >= GridCols || row < 0 || row >= GridRows)
            return null;
        return _screens[col, row];
    }

    public ScreenEntry? GetAdjacentScreen(TransitionDirection direction)
    {
        return direction switch
        {
            TransitionDirection.Up => GetScreen(CurrentRow - 1, CurrentCol),
            TransitionDirection.Down => GetScreen(CurrentRow + 1, CurrentCol),
            TransitionDirection.Left => GetScreen(CurrentRow, CurrentCol - 1),
            TransitionDirection.Right => GetScreen(CurrentRow, CurrentCol + 1),
            _ => null
        };
    }

    public void MoveToScreen(int row, int col)
    {
        if (col >= 0 && col < GridCols && row >= 0 && row < GridRows)
        {
            CurrentRow = row;
            CurrentCol = col;
        }
    }
}
