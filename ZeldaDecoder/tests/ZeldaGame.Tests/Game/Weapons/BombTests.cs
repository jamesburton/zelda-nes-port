using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Weapons;

public class BombTests
{
    [Fact]
    public void Bomb_PlacedAtPlayerPositionOffset()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.PlaceBomb(player);
        var bomb = (Bomb)system.ActiveProjectiles[0];

        bomb.X.Should().BeGreaterThan(50, "bomb placed offset in facing direction");
        bomb.Y.Should().Be(50);
    }

    [Fact]
    public void Bomb_Has120FrameFuse()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.PlaceBomb(player);
        var bomb = (Bomb)system.ActiveProjectiles[0];

        bomb.FuseTimer.Should().Be(120);
    }

    [Fact]
    public void Bomb_ExplodesAfterFuse()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.PlaceBomb(player);
        var bomb = (Bomb)system.ActiveProjectiles[0];

        for (int i = 0; i < 120; i++)
            bomb.Update(new List<EnemyInstance>(), new CollisionMap());

        bomb.IsExploding.Should().BeTrue();
    }

    [Fact]
    public void Bomb_ExplosionDealsDamageInRadius()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.PlaceBomb(player);
        var bomb = (Bomb)system.ActiveProjectiles[0];

        // Fast-forward to explosion
        for (int i = 0; i < 120; i++)
            bomb.Update(new List<EnemyInstance>(), new CollisionMap());

        var enemy = new EnemyInstance { X = bomb.X + 10, Y = bomb.Y, HP = 10, IsAlive = true };
        bomb.Update(new List<EnemyInstance> { enemy }, new CollisionMap());

        enemy.HP.Should().Be(10 - WeaponDamage.Bomb);
    }

    [Fact]
    public void Bomb_MaxTwoActive()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.PlaceBomb(player);
        system.PlaceBomb(player);
        system.PlaceBomb(player); // This should be rejected
        system.ActiveProjectiles.Should().HaveCount(2);
    }

    [Fact]
    public void Bomb_DeactivatesAfterExplosionEnds()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.PlaceBomb(player);
        var bomb = (Bomb)system.ActiveProjectiles[0];

        // Fuse + explosion duration
        for (int i = 0; i < 140; i++)
            bomb.Update(new List<EnemyInstance>(), new CollisionMap());

        bomb.IsActive.Should().BeFalse();
    }
}
