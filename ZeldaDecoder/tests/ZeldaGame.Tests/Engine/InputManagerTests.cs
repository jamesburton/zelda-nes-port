using FluentAssertions;
using ZeldaGame.Engine;

namespace ZeldaGame.Tests.Engine;

public class InputManagerTests
{
    [Fact]
    public void ArrowsZX_ArrowUp_MapsToUp()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(38); // ArrowUp
        var state = input.GetState();

        state.IsPressed(NesButton.Up).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_ArrowDown_MapsToDown()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(40); // ArrowDown
        var state = input.GetState();

        state.IsPressed(NesButton.Down).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_ArrowLeft_MapsToLeft()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(37); // ArrowLeft
        var state = input.GetState();

        state.IsPressed(NesButton.Left).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_ArrowRight_MapsToRight()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(39); // ArrowRight
        var state = input.GetState();

        state.IsPressed(NesButton.Right).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_Z_MapsToB()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(90); // Z
        var state = input.GetState();

        state.IsPressed(NesButton.B).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_X_MapsToA()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(88); // X
        var state = input.GetState();

        state.IsPressed(NesButton.A).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_Enter_MapsToStart()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(13); // Enter
        var state = input.GetState();

        state.IsPressed(NesButton.Start).Should().BeTrue();
    }

    [Fact]
    public void ArrowsZX_Shift_MapsToSelect()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(16); // Shift
        var state = input.GetState();

        state.IsPressed(NesButton.Select).Should().BeTrue();
    }

    [Fact]
    public void WASDJK_W_MapsToUp()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.WASDJK;

        input.KeyDown(87); // W
        var state = input.GetState();

        state.IsPressed(NesButton.Up).Should().BeTrue();
    }

    [Fact]
    public void WASDJK_S_MapsToDown()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.WASDJK;

        input.KeyDown(83); // S
        var state = input.GetState();

        state.IsPressed(NesButton.Down).Should().BeTrue();
    }

    [Fact]
    public void WASDJK_A_MapsToLeft()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.WASDJK;

        input.KeyDown(65); // A
        var state = input.GetState();

        state.IsPressed(NesButton.Left).Should().BeTrue();
    }

    [Fact]
    public void WASDJK_D_MapsToRight()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.WASDJK;

        input.KeyDown(68); // D
        var state = input.GetState();

        state.IsPressed(NesButton.Right).Should().BeTrue();
    }

    [Fact]
    public void WASDJK_J_MapsToB()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.WASDJK;

        input.KeyDown(74); // J
        var state = input.GetState();

        state.IsPressed(NesButton.B).Should().BeTrue();
    }

    [Fact]
    public void WASDJK_K_MapsToA()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.WASDJK;

        input.KeyDown(75); // K
        var state = input.GetState();

        state.IsPressed(NesButton.A).Should().BeTrue();
    }

    [Fact]
    public void KeyUp_ReleasesButton()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(38); // ArrowUp pressed
        input.GetState().IsPressed(NesButton.Up).Should().BeTrue();

        input.KeyUp(38); // ArrowUp released
        input.GetState().IsPressed(NesButton.Up).Should().BeFalse();
    }

    [Fact]
    public void GetDirection_ReturnsCorrectDirection()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(38); // Up
        input.GetState().GetDirection().Should().Be(Direction.Up);

        input.KeyUp(38);
        input.KeyDown(40); // Down
        input.GetState().GetDirection().Should().Be(Direction.Down);

        input.KeyUp(40);
        input.GetState().GetDirection().Should().Be(Direction.None);
    }

    [Fact]
    public void IsButtonDown_DetectsNewlyPressedButtons()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(90); // Z = B
        var state = input.GetState();
        state.IsButtonDown(NesButton.B).Should().BeTrue();

        // After EndFrame, same key held should not be "newly pressed"
        input.EndFrame();
        state = input.GetState();
        state.IsButtonDown(NesButton.B).Should().BeFalse();
        state.IsPressed(NesButton.B).Should().BeTrue(); // Still held
    }

    [Fact]
    public void SwitchScheme_ChangesMapping()
    {
        var input = new InputManager();
        input.ActiveScheme = ControlScheme.ArrowsZX;

        input.KeyDown(38); // ArrowUp in ArrowsZX
        input.GetState().IsPressed(NesButton.Up).Should().BeTrue();

        // Switch to WASDJK -- ArrowUp no longer mapped
        input.ActiveScheme = ControlScheme.WASDJK;
        input.GetState().IsPressed(NesButton.Up).Should().BeFalse();

        input.KeyDown(87); // W in WASDJK
        input.GetState().IsPressed(NesButton.Up).Should().BeTrue();
    }
}
