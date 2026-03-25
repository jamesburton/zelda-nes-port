using ZeldaGame.Engine;

namespace ZeldaGame.Game.Transitions;

public enum CascadeWipePhase
{
    WipingOut,
    WipingIn,
    Complete
}

/// <summary>
/// NES-faithful column-by-column cascade wipe for cave/dungeon entry.
/// 32 columns (256px / 8px), each column takes 2 frames to wipe.
/// WipingOut: darkens columns left-to-right to black.
/// WipingIn: reveals new scene columns left-to-right.
/// Total: 128 frames (64 out + 64 in).
/// </summary>
public sealed class CascadeWipe
{
    public const int ColumnCount = 32;
    public const int FramesPerColumn = 2;
    public const int PhaseFrames = ColumnCount * FramesPerColumn; // 64
    public const int ColumnWidth = 8; // pixels per column
    public const int HudHeight = 56;
    public const int GameAreaHeight = 176;

    private int _frameCount;
    private CascadeWipePhase _phase = CascadeWipePhase.WipingOut;
    private bool _wipeOutCallbackFired;

    public CascadeWipePhase Phase => _phase;
    public bool IsComplete => _phase == CascadeWipePhase.Complete;
    public int FrameCount => _frameCount;

    /// <summary>
    /// Number of columns fully wiped in current phase.
    /// </summary>
    public int WipedColumns => _frameCount / FramesPerColumn;

    /// <summary>
    /// Callback invoked when WipingOut completes (load new scene here).
    /// </summary>
    public Action? OnWipeOutComplete { get; set; }

    public void Update()
    {
        _frameCount++;

        if (_phase == CascadeWipePhase.WipingOut && _frameCount >= PhaseFrames)
        {
            if (!_wipeOutCallbackFired)
            {
                _wipeOutCallbackFired = true;
                OnWipeOutComplete?.Invoke();
            }
            _phase = CascadeWipePhase.WipingIn;
            _frameCount = 0;
        }
        else if (_phase == CascadeWipePhase.WipingIn && _frameCount >= PhaseFrames)
        {
            _phase = CascadeWipePhase.Complete;
        }
    }

    /// <summary>
    /// Renders the cascade wipe effect to the pixel buffer.
    /// During WipingOut: darkens columns left-to-right in the game area.
    /// During WipingIn: columns of new scene are expected to already be rendered;
    /// this blacks out the columns that haven't been revealed yet.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        int wipedCols = WipedColumns;

        switch (_phase)
        {
            case CascadeWipePhase.WipingOut:
                // Black out columns that have been wiped (left to right)
                for (int col = 0; col < wipedCols && col < ColumnCount; col++)
                {
                    BlackOutColumn(buffer, col);
                }
                break;

            case CascadeWipePhase.WipingIn:
                // Black out columns that haven't been revealed yet (right side still black)
                for (int col = wipedCols; col < ColumnCount; col++)
                {
                    BlackOutColumn(buffer, col);
                }
                break;
        }
    }

    /// <summary>
    /// Fills a single 8px-wide column in the game area with black.
    /// </summary>
    private static void BlackOutColumn(PixelBuffer buffer, int columnIndex)
    {
        int startX = columnIndex * ColumnWidth;
        int startY = HudHeight;
        int endY = HudHeight + GameAreaHeight;

        for (int y = startY; y < endY; y++)
        {
            for (int x = startX; x < startX + ColumnWidth && x < PixelBuffer.Width; x++)
            {
                buffer.SetPixel(x, y, 0x00, 0x00, 0x00, 0xFF);
            }
        }
    }
}
