using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Player;

public class PlayerCombatTests
{
    private static InputState CreateButtonBPress()
    {
        var current = new bool[8];
        var previous = new bool[8];
        current[(int)NesButton.B] = true;
        return new InputState(current, previous);
    }

    private static InputState CreateButtonBHeld()
    {
        // B was already pressed last frame (held, not fresh press)
        var current = new bool[8];
        var previous = new bool[8];
        current[(int)NesButton.B] = true;
        previous[(int)NesButton.B] = true;
        return new InputState(current, previous);
    }

    private static InputState CreateNoInput()
    {
        return new InputState(new bool[8], new bool[8]);
    }

    private static InputState CreateDirectionInput(Direction dir)
    {
        var current = new bool[8];
        var previous = new bool[8];
        switch (dir)
        {
            case Direction.Up: current[(int)NesButton.Up] = true; break;
            case Direction.Down: current[(int)NesButton.Down] = true; break;
            case Direction.Left: current[(int)NesButton.Left] = true; break;
            case Direction.Right: current[(int)NesButton.Right] = true; break;
        }
        return new InputState(current, previous);
    }

    private static List<EnemyInstance> CreateEmptyEnemyList() => new();

    private static EnemyInstance CreateEnemyAt(int x, int y, int hp = 3)
    {
        return new EnemyInstance
        {
            X = x,
            Y = y,
            HP = hp,
            MaxHP = hp,
            ContactDamage = 1,
            SpriteId = 0,
            IsAlive = true
        };
    }

    [Fact]
    public void PressingB_WhileNotAttacking_StartsAttack()
    {
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var input = CreateButtonBPress();
        var enemies = CreateEmptyEnemyList();

        PlayerCombat.Update(player, input, enemies);

        player.IsAttacking.Should().BeTrue();
        player.AttackFrame.Should().Be(0);
    }

    [Fact]
    public void PressingB_WhileAlreadyAttacking_DoesNothing()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right,
            IsAttacking = true, AttackFrame = 5
        };
        var input = CreateButtonBPress();
        var enemies = CreateEmptyEnemyList();

        PlayerCombat.Update(player, input, enemies);

        // AttackFrame should increment by 1 (normal progression), not reset
        player.AttackFrame.Should().Be(6);
    }

    [Fact]
    public void Attack_LastsExactly12Frames_ThenEnds()
    {
        var player = new PlayerState { X = 64, Y = 64, Facing = Direction.Right };
        var noInput = CreateNoInput();
        var enemies = CreateEmptyEnemyList();

        // Start attack
        PlayerCombat.Update(player, CreateButtonBPress(), enemies);
        player.IsAttacking.Should().BeTrue();

        // Progress through 12 frames (frames 0-11)
        for (int i = 0; i < 12; i++)
        {
            PlayerCombat.Update(player, noInput, enemies);
        }

        // After 12 update frames (which brought AttackFrame past 11), attack should end
        player.IsAttacking.Should().BeFalse();
    }

    [Theory]
    [InlineData(Direction.Right, 80, 68, 16, 8)]  // player.X + 16, player.Y + 4
    [InlineData(Direction.Left, 48, 68, 16, 8)]    // player.X - 16, player.Y + 4
    [InlineData(Direction.Down, 68, 80, 8, 16)]    // player.X + 4, player.Y + 16
    [InlineData(Direction.Up, 68, 48, 8, 16)]      // player.X + 4, player.Y - 16
    public void SwordHitbox_CorrectPosition_ForEachDirection(
        Direction facing, int expectedX, int expectedY, int expectedW, int expectedH)
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = facing, IsAttacking = true
        };

        var hitbox = PlayerCombat.GetSwordHitbox(player);

        hitbox.X.Should().Be(expectedX);
        hitbox.Y.Should().Be(expectedY);
        hitbox.Width.Should().Be(expectedW);
        hitbox.Height.Should().Be(expectedH);
    }

    [Fact]
    public void MovementInput_IgnoredDuringAttack()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right, IsAttacking = true, AttackFrame = 2
        };
        var input = CreateDirectionInput(Direction.Right);
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // PlayerController should skip movement when attacking
        PlayerController.Update(player, input, collision);

        player.X.Should().Be(64); // No movement
    }

    [Fact]
    public void SwordHitbox_OverlappingEnemy_ReturnsHit()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right, IsAttacking = true
        };
        // Enemy positioned at sword hitbox area (player.X + 16 = 80)
        var enemy = CreateEnemyAt(80, 64, hp: 3);
        var enemies = new List<EnemyInstance> { enemy };

        // Start attack and process one frame to check hits
        player.AttackFrame = 0;
        PlayerCombat.Update(player, CreateNoInput(), enemies);

        // Enemy should have taken 1 damage
        enemy.HP.Should().Be(2);
    }

    [Fact]
    public void SameEnemy_CannotBeHitTwice_InOneSwing()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right
        };
        var enemy = CreateEnemyAt(80, 64, hp: 5);
        var enemies = new List<EnemyInstance> { enemy };

        // Start attack
        PlayerCombat.Update(player, CreateButtonBPress(), enemies);

        // Multiple frames of the same attack
        for (int i = 0; i < 5; i++)
        {
            PlayerCombat.Update(player, CreateNoInput(), enemies);
        }

        // Enemy should only have been hit once (1 damage total)
        enemy.HP.Should().Be(4);
    }

    [Fact]
    public void SwordHitbox_DoesNotOverlap_EnemiesInOtherDirections()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right
        };
        // Enemy behind the player (to the left)
        var enemy = CreateEnemyAt(32, 64, hp: 3);
        var enemies = new List<EnemyInstance> { enemy };

        // Start attack facing right
        PlayerCombat.Update(player, CreateButtonBPress(), enemies);

        // Process a few frames
        for (int i = 0; i < 5; i++)
        {
            PlayerCombat.Update(player, CreateNoInput(), enemies);
        }

        // Enemy behind should not be hit
        enemy.HP.Should().Be(3);
    }
}
