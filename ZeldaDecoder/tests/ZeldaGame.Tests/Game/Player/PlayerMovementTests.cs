using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Player;

public class PlayerMovementTests
{
    private static InputState CreateInput(Direction direction)
    {
        // Build an InputState with the given direction pressed
        var current = new bool[8];
        var previous = new bool[8];

        switch (direction)
        {
            case Direction.Up:
                current[(int)NesButton.Up] = true;
                break;
            case Direction.Down:
                current[(int)NesButton.Down] = true;
                break;
            case Direction.Left:
                current[(int)NesButton.Left] = true;
                break;
            case Direction.Right:
                current[(int)NesButton.Right] = true;
                break;
        }

        return new InputState(current, previous);
    }

    private static InputState CreateNoInput()
    {
        return new InputState(new bool[8], new bool[8]);
    }

    private static CollisionMap CreateOpenMap()
    {
        var map = new CollisionMap();
        map.Fill(CollisionType.Walkable);
        return map;
    }

    [Fact]
    public void MovingRight_OneFrame_MovesApproximately1Point5Pixels()
    {
        // 4 ticks * 96/256 = 1.5 pixels per frame
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        PlayerController.Update(player, input, map);

        // After 1 frame: should have moved ~1 pixel (with subpixel accumulation)
        // 4 ticks * 96 = 384 subpixels = 1 pixel + 128 subpixel remainder
        // Actually: tick1: 0+96=96 (0px), tick2: 96+96=192 (0px), tick3: 192+96=288 -> carry 1px, sub=32
        // tick4: 32+96=128 (0px). Total: 1 pixel moved, SubX=128
        player.X.Should().Be(65); // 64 + 1 pixel moved
        player.SubX.Should().Be(128); // remaining subpixel
    }

    [Fact]
    public void MovingRight_MultipleFrames_AccumulatesCorrectly()
    {
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        // After 16 frames at 1.5px/frame = 24 pixels total
        for (int i = 0; i < 16; i++)
            PlayerController.Update(player, input, map);

        player.X.Should().Be(64 + 24);
    }

    [Fact]
    public void DirectionChange_WhenGridAligned_IsAllowed()
    {
        // Position at grid-aligned coordinates (multiple of 8)
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Down);
        var map = CreateOpenMap();

        PlayerController.Update(player, input, map);

        player.Facing.Should().Be(Direction.Down);
    }

    [Fact]
    public void DirectionChange_WhenNotGridAligned_IsNotAllowed()
    {
        // Position NOT at grid-aligned coordinates
        var player = new PlayerState { X = 65, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Down);
        var map = CreateOpenMap();

        PlayerController.Update(player, input, map);

        // Should keep current facing direction since not grid-aligned
        player.Facing.Should().Be(Direction.Right);
    }

    [Fact]
    public void GridCorrection_NudgesYTowardNearestGridLine_WhenMovingHorizontally()
    {
        // Y is 2px above nearest grid line (64). Nearest grid line is 64.
        var player = new PlayerState { X = 64, Y = 66, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        // After one frame, Y should be nudged toward nearest 8px line (64)
        PlayerController.Update(player, input, map);

        // Y should have decreased (nudged toward 64)
        player.Y.Should().BeLessThan(66);
    }

    [Fact]
    public void GridCorrection_DoesNotOvershootPastGridLine()
    {
        // Y is 1px above nearest grid line (64)
        var player = new PlayerState { X = 64, Y = 65, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        // Should nudge to 64 but not past it
        PlayerController.Update(player, input, map);

        player.Y.Should().BeGreaterThanOrEqualTo(64);
    }

    [Fact]
    public void PlayerStops_WhenInputReleased_IsMovingBecomesFalse()
    {
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right, IsMoving = true };
        var noInput = CreateNoInput();
        var map = CreateOpenMap();

        PlayerController.Update(player, noInput, map);

        player.IsMoving.Should().BeFalse();
    }

    [Fact]
    public void AnimationFrame_TogglesEvery8Pixels()
    {
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        int initialFrame = player.AnimationFrame;

        // Move enough frames to cover 8 pixels (ceil(8/1.5) = 6 frames for ~9px)
        // Actually 1.5px/frame: after 5 frames = 7.5px (no toggle), after 6 frames = 9px (toggle)
        for (int i = 0; i < 6; i++)
            PlayerController.Update(player, input, map);

        // AnimationFrame should have toggled at least once
        // After 6 frames of 1.5px = 9px moved, should cross 8px boundary
        player.AnimationFrame.Should().NotBe(initialFrame);
    }

    [Fact]
    public void Attacking_PreventsMovement()
    {
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right, IsAttacking = true };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        PlayerController.Update(player, input, map);

        player.X.Should().Be(64); // No movement during attack
    }

    [Fact]
    public void KnockbackTimer_PreventsMovementInput()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right,
            KnockbackTimer = 4, KnockbackDirection = Direction.Left
        };
        var input = CreateInput(Direction.Right);
        var map = CreateOpenMap();

        PlayerController.Update(player, input, map);

        // Should not have moved right (knockback overrides input)
        player.X.Should().BeLessThanOrEqualTo(64);
    }

    [Fact]
    public void DefaultState_HasCorrectInitialValues()
    {
        var player = new PlayerState();

        player.X.Should().Be(120);
        player.Y.Should().Be(136);
        player.HP.Should().Be(6);
        player.MaxHP.Should().Be(6);
        player.Facing.Should().Be(Direction.Up);
        player.IsMoving.Should().BeFalse();
        player.IsAttacking.Should().BeFalse();
        player.AnimationFrame.Should().Be(0);
    }
}
