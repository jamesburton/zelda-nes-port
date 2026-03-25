using FluentAssertions;
using ZeldaGame.Game.Transitions;

namespace ZeldaGame.Tests.Game.Transitions;

public class CascadeWipeTests
{
    [Fact]
    public void CascadeWipe_InitialState_IsWipingOut()
    {
        var wipe = new CascadeWipe();

        wipe.Phase.Should().Be(CascadeWipePhase.WipingOut);
    }

    [Fact]
    public void CascadeWipe_AfterEnoughFrames_TransitionsToWipingIn()
    {
        var wipe = new CascadeWipe();

        // WipingOut: 32 columns * 2 frames each = 64 frames
        for (int i = 0; i < 64; i++)
            wipe.Update();

        wipe.Phase.Should().Be(CascadeWipePhase.WipingIn);
    }

    [Fact]
    public void CascadeWipe_IsComplete_AfterBothPhases()
    {
        var wipe = new CascadeWipe();

        // 64 frames wipe out + 64 frames wipe in = 128 total
        for (int i = 0; i < 128; i++)
            wipe.Update();

        wipe.IsComplete.Should().BeTrue();
    }

    [Fact]
    public void CascadeWipe_NotComplete_DuringWipingOut()
    {
        var wipe = new CascadeWipe();

        for (int i = 0; i < 32; i++)
            wipe.Update();

        wipe.IsComplete.Should().BeFalse();
        wipe.Phase.Should().Be(CascadeWipePhase.WipingOut);
    }

    [Fact]
    public void CascadeWipe_ColumnCount_Is32()
    {
        // 256px / 8px per column = 32 columns
        CascadeWipe.ColumnCount.Should().Be(32);
    }

    [Fact]
    public void CascadeWipe_WipingOut_ProgressIncreasesWithFrames()
    {
        var wipe = new CascadeWipe();

        wipe.WipedColumns.Should().Be(0);

        // After 2 frames, first column should be wiped
        wipe.Update();
        wipe.Update();
        wipe.WipedColumns.Should().Be(1);

        // After 4 frames, two columns wiped
        wipe.Update();
        wipe.Update();
        wipe.WipedColumns.Should().Be(2);
    }

    [Fact]
    public void CascadeWipe_OnWipeOutComplete_CallbackInvoked()
    {
        var wipe = new CascadeWipe();
        bool called = false;
        wipe.OnWipeOutComplete = () => called = true;

        // Run through wipe out phase
        for (int i = 0; i < 64; i++)
            wipe.Update();

        called.Should().BeTrue();
    }
}
