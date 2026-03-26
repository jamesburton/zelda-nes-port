using ZeldaGame.Engine;

namespace ZeldaGame.Game.HUD;

/// <summary>
/// Direction of the inventory scroll transition.
/// </summary>
public enum InventoryTransitionDirection
{
    Opening,
    Closing
}

/// <summary>
/// Manages the vertical scroll animation when opening/closing the inventory screen.
/// The game screen scrolls up (opening) or down (closing) over 16 frames,
/// revealing/hiding the inventory subscreen below the HUD.
/// Total scroll distance: 176 pixels (game area height below HUD).
/// 11 pixels per frame x 16 frames = 176 pixels.
/// </summary>
public sealed class InventoryTransition
{
    private const int TotalFrames = 16;
    private const int TotalScrollPixels = 176;
    private const int PixelsPerFrame = 11; // 176 / 16 = 11

    public InventoryTransitionDirection Direction { get; }

    /// <summary>
    /// Current scroll offset in pixels. 0 = game screen fully visible, 176 = inventory fully visible.
    /// </summary>
    public int ScrollOffset { get; private set; }

    /// <summary>
    /// True when the transition animation is complete.
    /// </summary>
    public bool IsComplete { get; private set; }

    private int _frameCount;

    public InventoryTransition(InventoryTransitionDirection direction)
    {
        Direction = direction;
        if (direction == InventoryTransitionDirection.Opening)
        {
            ScrollOffset = 0;
        }
        else
        {
            ScrollOffset = TotalScrollPixels;
        }
    }

    /// <summary>
    /// Advances the transition by one frame.
    /// </summary>
    public void Update()
    {
        if (IsComplete) return;

        _frameCount++;

        if (Direction == InventoryTransitionDirection.Opening)
        {
            ScrollOffset = Math.Min(TotalScrollPixels, _frameCount * PixelsPerFrame);
        }
        else
        {
            ScrollOffset = Math.Max(0, TotalScrollPixels - _frameCount * PixelsPerFrame);
        }

        if (_frameCount >= TotalFrames)
        {
            IsComplete = true;
            // Clamp to exact targets
            ScrollOffset = Direction == InventoryTransitionDirection.Opening ? TotalScrollPixels : 0;
        }
    }

    /// <summary>
    /// Renders the transition effect: offsets the game area and reveals inventory content.
    /// </summary>
    public void Render(PixelBuffer buffer, int hudHeight)
    {
        // The caller should render game content offset by ScrollOffset
        // and inventory content in the revealed space.
        // This method is called by GameState.Render for positioning guidance.
    }
}
