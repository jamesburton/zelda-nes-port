using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game;
using ZeldaGame.Game.Title;

namespace ZeldaGame.Tests.Game.Title;

public class TitleScreenTests
{
    private static InputState CreateEmpty()
    {
        return new InputState(new bool[8], new bool[8]);
    }

    private static InputState CreateStartPress()
    {
        var current = new bool[8];
        var previous = new bool[8];
        current[(int)NesButton.Start] = true;
        return new InputState(current, previous);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void StartsInBlackPhase()
    {
        var screen = new TitleScreen();
        screen.CurrentPhase.Should().Be(TitlePhase.Black);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AdvancesFromBlackToLogoFadeIn_After30Frames()
    {
        var screen = new TitleScreen();
        var empty = CreateEmpty();

        for (int i = 0; i < 29; i++)
            screen.Update(empty);

        screen.CurrentPhase.Should().Be(TitlePhase.Black);

        screen.Update(empty); // frame 30
        screen.CurrentPhase.Should().Be(TitlePhase.LogoFadeIn);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void AdvancesThroughAllPhases()
    {
        var screen = new TitleScreen();
        var empty = CreateEmpty();

        // Black (30 frames)
        for (int i = 0; i < 30; i++) screen.Update(empty);
        screen.CurrentPhase.Should().Be(TitlePhase.LogoFadeIn);

        // LogoFadeIn (30 frames)
        for (int i = 0; i < 30; i++) screen.Update(empty);
        screen.CurrentPhase.Should().Be(TitlePhase.WaterfallLoop);

        // WaterfallLoop (120 frames)
        for (int i = 0; i < 120; i++) screen.Update(empty);
        screen.CurrentPhase.Should().Be(TitlePhase.StoryScroll);

        // StoryScroll (180 frames)
        for (int i = 0; i < 180; i++) screen.Update(empty);
        screen.CurrentPhase.Should().Be(TitlePhase.DemoMode);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void StartPress_ReturnsFileSelect_FromAnyPhase()
    {
        var screen = new TitleScreen();
        var start = CreateStartPress();

        // Press Start during Black phase
        var result = screen.Update(start);
        result.Should().Be(GameMode.FileSelect);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void StartPress_ReturnsFileSelect_DuringStoryScroll()
    {
        var screen = new TitleScreen();
        var empty = CreateEmpty();
        var start = CreateStartPress();

        // Advance to StoryScroll
        for (int i = 0; i < 180; i++) screen.Update(empty);
        screen.CurrentPhase.Should().Be(TitlePhase.StoryScroll);

        var result = screen.Update(start);
        result.Should().Be(GameMode.FileSelect);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void LoopsBackToLogoFadeIn_AfterDemoMode()
    {
        var screen = new TitleScreen();
        var empty = CreateEmpty();

        // Advance through all phases: 30+30+120+180 = 360 frames to enter DemoMode
        // DemoPlayback completes at 270 frames (60+30+90+30+60), triggering loop
        // Total: 360+270 = 630 frames to loop back. At 631 we're in LogoFadeIn.
        for (int i = 0; i < 631; i++) screen.Update(empty);

        // Should loop back to LogoFadeIn
        screen.CurrentPhase.Should().Be(TitlePhase.LogoFadeIn);
    }
}
