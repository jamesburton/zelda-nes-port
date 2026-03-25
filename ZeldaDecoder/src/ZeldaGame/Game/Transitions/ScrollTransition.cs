using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Transitions;

/// <summary>
/// 16-frame directional scroll transition between overworld screens.
/// Each frame shifts the viewport by (totalPixels / 16) pixels.
/// Horizontal: 256px / 16 = 16px per frame.
/// Vertical: 176px / 16 = 11px per frame.
/// Renders both old and new screens offset by the scroll amount.
/// </summary>
public sealed class ScrollTransition
{
    public const int TotalFrames = 16;
    public const int GameAreaWidth = 256;
    public const int GameAreaHeight = 176;
    public const int HudHeight = 56;

    private readonly TransitionDirection _direction;
    private readonly int _oldRow;
    private readonly int _oldCol;
    private readonly int _newRow;
    private readonly int _newCol;

    public ScrollTransition(TransitionDirection direction, int oldRow, int oldCol, int newRow, int newCol)
    {
        _direction = direction;
        _oldRow = oldRow;
        _oldCol = oldCol;
        _newRow = newRow;
        _newCol = newCol;
    }

    public int FrameCount { get; private set; }
    public bool IsComplete => FrameCount >= TotalFrames;
    public TransitionDirection Direction => _direction;
    public int OldRow => _oldRow;
    public int OldCol => _oldCol;
    public int NewRow => _newRow;
    public int NewCol => _newCol;

    public void Update()
    {
        if (!IsComplete)
            FrameCount++;
    }

    /// <summary>
    /// Returns the horizontal scroll offset in pixels for the current frame.
    /// For Right/Left scrolls, this is the pixel displacement.
    /// For Left: old screen slides right (positive offset).
    /// For Right: old screen slides left (positive offset).
    /// </summary>
    public int GetScrollOffsetX()
    {
        if (_direction == TransitionDirection.Left || _direction == TransitionDirection.Right)
        {
            return (FrameCount * GameAreaWidth) / TotalFrames;
        }
        return 0;
    }

    /// <summary>
    /// Returns the vertical scroll offset in pixels for the current frame.
    /// </summary>
    public int GetScrollOffsetY()
    {
        if (_direction == TransitionDirection.Up || _direction == TransitionDirection.Down)
        {
            return (FrameCount * GameAreaHeight) / TotalFrames;
        }
        return 0;
    }

    /// <summary>
    /// Renders the scroll transition: both old and new screens offset.
    /// Old screen scrolls out in the direction of movement, new screen enters from opposite side.
    /// </summary>
    public void Render(PixelBuffer buffer, ScreenEntry? oldScreen, ScreenEntry? newScreen,
                       MetatileData metatiles, TileLookup tileLookup)
    {
        int offsetX = GetScrollOffsetX();
        int offsetY = GetScrollOffsetY();

        switch (_direction)
        {
            case TransitionDirection.Right:
                // Old screen slides left, new screen enters from right
                RenderScreenOffset(buffer, oldScreen, metatiles, tileLookup, -offsetX, 0);
                RenderScreenOffset(buffer, newScreen, metatiles, tileLookup, GameAreaWidth - offsetX, 0);
                break;

            case TransitionDirection.Left:
                // Old screen slides right, new screen enters from left
                RenderScreenOffset(buffer, oldScreen, metatiles, tileLookup, offsetX, 0);
                RenderScreenOffset(buffer, newScreen, metatiles, tileLookup, offsetX - GameAreaWidth, 0);
                break;

            case TransitionDirection.Down:
                // Old screen slides up, new screen enters from bottom
                RenderScreenOffset(buffer, oldScreen, metatiles, tileLookup, 0, -offsetY);
                RenderScreenOffset(buffer, newScreen, metatiles, tileLookup, 0, GameAreaHeight - offsetY);
                break;

            case TransitionDirection.Up:
                // Old screen slides down, new screen enters from top
                RenderScreenOffset(buffer, oldScreen, metatiles, tileLookup, 0, offsetY);
                RenderScreenOffset(buffer, newScreen, metatiles, tileLookup, 0, offsetY - GameAreaHeight);
                break;
        }
    }

    /// <summary>
    /// Renders a screen at an offset position, clipping to the game area (below HUD).
    /// </summary>
    private static void RenderScreenOffset(PixelBuffer buffer, ScreenEntry? screen,
                                            MetatileData metatiles, TileLookup tileLookup,
                                            int offsetX, int offsetY)
    {
        if (screen == null) return;

        for (int col = 0; col < ScreenRenderer.GridCols; col++)
        {
            for (int row = 0; row < ScreenRenderer.GridRows; row++)
            {
                int metatileId = screen.GetMetatile(col, row);
                var def = metatiles.GetDefinition(metatileId);
                if (def == null) continue;

                int baseX = col * ScreenRenderer.MetatileSize + offsetX;
                int baseY = HudHeight + row * ScreenRenderer.MetatileSize + offsetY;
                int paletteId = def.PaletteIndex;

                // Blit 4 tiles (8x8 each) - PixelBuffer.BlitTile8x8 handles clipping
                tileLookup.BlitTile(buffer, def.TopLeft, paletteId, baseX, baseY);
                tileLookup.BlitTile(buffer, def.TopRight, paletteId, baseX + 8, baseY);
                tileLookup.BlitTile(buffer, def.BottomLeft, paletteId, baseX, baseY + 8);
                tileLookup.BlitTile(buffer, def.BottomRight, paletteId, baseX + 8, baseY + 8);
            }
        }
    }
}
