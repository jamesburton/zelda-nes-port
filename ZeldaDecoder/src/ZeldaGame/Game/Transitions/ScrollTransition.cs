using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Transitions;

/// <summary>
/// 16-frame directional scroll transition between overworld screens.
/// Stub for TDD RED phase.
/// </summary>
public sealed class ScrollTransition
{
    public ScrollTransition(TransitionDirection direction, int oldRow, int oldCol, int newRow, int newCol)
    {
    }

    public int FrameCount => 0;
    public bool IsComplete => false;
    public TransitionDirection Direction => TransitionDirection.Right;
    public int NewRow => 0;
    public int NewCol => 0;

    public void Update() { }

    public int GetScrollOffsetX() => 0;
    public int GetScrollOffsetY() => 0;
}
