using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Player;

public class DamageTests
{
    private static EnemyInstance CreateEnemyAt(int x, int y, int hp = 3, int contactDamage = 1)
    {
        return new EnemyInstance
        {
            X = x,
            Y = y,
            HP = hp,
            MaxHP = hp,
            ContactDamage = contactDamage,
            SpriteId = 0,
            IsAlive = true
        };
    }

    [Fact]
    public void PlayerOverlappingEnemy_TakesContactDamage()
    {
        var player = new PlayerState { X = 64, Y = 64, HP = 6 };
        var enemy = CreateEnemyAt(70, 64, contactDamage: 1); // Overlapping (within 16px)
        var enemies = new List<EnemyInstance> { enemy };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        EnemyContactDamage.CheckContactDamage(player, enemies, collision);

        player.HP.Should().Be(5); // Lost 1 HP
    }

    [Fact]
    public void DamageDoesNotApply_WhenPlayerInvincible()
    {
        var player = new PlayerState { X = 64, Y = 64, HP = 6, InvincibilityTimer = 20 };
        var enemy = CreateEnemyAt(70, 64, contactDamage: 1);
        var enemies = new List<EnemyInstance> { enemy };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        EnemyContactDamage.CheckContactDamage(player, enemies, collision);

        player.HP.Should().Be(6); // No damage taken
    }

    [Fact]
    public void AfterTakingDamage_InvincibilityTimerSetTo48()
    {
        var player = new PlayerState { X = 64, Y = 64, HP = 6 };
        var enemy = CreateEnemyAt(70, 64, contactDamage: 1);
        var enemies = new List<EnemyInstance> { enemy };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        EnemyContactDamage.CheckContactDamage(player, enemies, collision);

        player.InvincibilityTimer.Should().Be(48);
    }

    [Fact]
    public void KnockbackDirection_IsAwayFromEnemy_EnemyToRight()
    {
        // Enemy is to the right of player center
        var player = new PlayerState { X = 64, Y = 64, HP = 6 };
        var enemy = CreateEnemyAt(72, 64, contactDamage: 1); // Enemy to the right
        var enemies = new List<EnemyInstance> { enemy };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        EnemyContactDamage.CheckContactDamage(player, enemies, collision);

        // Knockback should push player LEFT (away from enemy on right)
        player.KnockbackDirection.Should().Be(Direction.Left);
        player.KnockbackTimer.Should().Be(4);
    }

    [Fact]
    public void KnockbackDirection_IsAwayFromEnemy_EnemyAbove()
    {
        var player = new PlayerState { X = 64, Y = 64, HP = 6 };
        var enemy = CreateEnemyAt(64, 56, contactDamage: 1); // Enemy above
        var enemies = new List<EnemyInstance> { enemy };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        EnemyContactDamage.CheckContactDamage(player, enemies, collision);

        // Knockback should push player DOWN (away from enemy above)
        player.KnockbackDirection.Should().Be(Direction.Down);
    }

    [Fact]
    public void Knockback_MovesPlayer_4pxPerFrame_For4Frames()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64,
            KnockbackTimer = 4,
            KnockbackDirection = Direction.Left
        };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);
        var input = new InputState(new bool[8], new bool[8]);

        // Run 4 frames of knockback
        for (int i = 0; i < 4; i++)
        {
            PlayerController.Update(player, input, collision);
        }

        // Should have moved 16px left (4 frames * 4px/frame)
        player.X.Should().Be(48); // 64 - 16 = 48
        player.KnockbackTimer.Should().Be(0);
    }

    [Fact]
    public void Knockback_StopsAtWall()
    {
        var player = new PlayerState
        {
            X = 16, Y = 64,
            KnockbackTimer = 4,
            KnockbackDirection = Direction.Left
        };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);
        // Put a solid wall at the left edge (column 0)
        collision[0, 0] = CollisionType.Solid;
        collision[0, 1] = CollisionType.Solid;
        collision[0, 2] = CollisionType.Solid;
        collision[0, 3] = CollisionType.Solid;
        collision[0, 4] = CollisionType.Solid;

        var input = new InputState(new bool[8], new bool[8]);

        // Run knockback frames
        for (int i = 0; i < 4; i++)
        {
            PlayerController.Update(player, input, collision);
        }

        // Player should have stopped at wall, not at 0
        player.X.Should().BeGreaterThanOrEqualTo(0);
        // Should not have gone all the way to 0 (wall collision)
        player.X.Should().BeGreaterThan(0);
    }

    [Fact]
    public void EnemyWithHP1_HitBySword_BecomesNotAlive()
    {
        var player = new PlayerState
        {
            X = 64, Y = 64, Facing = Direction.Right
        };
        var enemy = CreateEnemyAt(80, 64, hp: 1);
        var enemies = new List<EnemyInstance> { enemy };

        // Start attack
        var input = new InputState(new[] { false, false, false, false, false, true, false, false },
                                    new bool[8]); // B pressed fresh
        PlayerCombat.Update(player, input, enemies);

        enemy.IsAlive.Should().BeFalse();
        enemy.HP.Should().BeLessThanOrEqualTo(0);
    }

    [Fact]
    public void DeadEnemies_DontDealContactDamage()
    {
        var player = new PlayerState { X = 64, Y = 64, HP = 6 };
        var enemy = CreateEnemyAt(70, 64, contactDamage: 2);
        enemy.IsAlive = false; // Dead enemy
        var enemies = new List<EnemyInstance> { enemy };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        EnemyContactDamage.CheckContactDamage(player, enemies, collision);

        player.HP.Should().Be(6); // No damage from dead enemy
    }
}
