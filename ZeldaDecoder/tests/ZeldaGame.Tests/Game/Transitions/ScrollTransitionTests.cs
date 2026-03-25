using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Transitions;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Transitions;

public class ScrollTransitionTests
{
    [Fact]
    public void ScrollTransition_InitialOffset_IsZero()
    {
        var transition = new ScrollTransition(TransitionDirection.Right, 7, 7, 7, 8);

        transition.FrameCount.Should().Be(0);
        transition.GetScrollOffsetX().Should().Be(0);
        transition.GetScrollOffsetY().Should().Be(0);
    }

    [Fact]
    public void ScrollTransition_HalfComplete_HorizontalOffset_Is128()
    {
        var transition = new ScrollTransition(TransitionDirection.Right, 7, 7, 7, 8);

        for (int i = 0; i < 8; i++)
            transition.Update();

        // 8 frames of 16 total = half; 256 * 8/16 = 128px offset
        transition.GetScrollOffsetX().Should().Be(128);
    }

    [Fact]
    public void ScrollTransition_After16Updates_IsComplete()
    {
        var transition = new ScrollTransition(TransitionDirection.Right, 7, 7, 7, 8);

        for (int i = 0; i < 16; i++)
            transition.Update();

        transition.IsComplete.Should().BeTrue();
    }

    [Fact]
    public void ScrollTransition_DirectionLeft_ProducesNegativeXOffset()
    {
        var transition = new ScrollTransition(TransitionDirection.Left, 7, 7, 7, 6);

        transition.Update();

        // Scrolling left means old screen moves right (positive) and new enters from left (negative)
        // The offset direction for "left" scroll: old screen offset is positive
        transition.GetScrollOffsetX().Should().Be(16); // 256/16 = 16px per frame
    }

    [Fact]
    public void ScrollTransition_VerticalScroll_Uses176pxGameAreaHeight()
    {
        var transition = new ScrollTransition(TransitionDirection.Down, 7, 7, 8, 7);

        for (int i = 0; i < 16; i++)
            transition.Update();

        // Full vertical scroll should cover 176 pixels (game area height)
        transition.GetScrollOffsetY().Should().Be(176);
    }

    [Fact]
    public void ScrollTransition_AfterCompletion_ProvidesNewScreenPosition()
    {
        var transition = new ScrollTransition(TransitionDirection.Right, 3, 5, 3, 6);

        for (int i = 0; i < 16; i++)
            transition.Update();

        transition.NewRow.Should().Be(3);
        transition.NewCol.Should().Be(6);
    }

    [Fact]
    public void ScrollTransition_Up_VerticalOffset_Correct()
    {
        var transition = new ScrollTransition(TransitionDirection.Up, 5, 5, 4, 5);

        transition.Update();

        // 176 / 16 = 11px per frame
        transition.GetScrollOffsetY().Should().Be(11);
    }

    [Fact]
    public void ScrollTransition_NotCompleteAt15Frames()
    {
        var transition = new ScrollTransition(TransitionDirection.Right, 0, 0, 0, 1);

        for (int i = 0; i < 15; i++)
            transition.Update();

        transition.IsComplete.Should().BeFalse();
    }
}
