using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Weapons;

public class BoomerangTests
{
    [Fact]
    public void Boomerang_FliesOutwardInFacingDirection()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireBoomerang(player, isMagical: false);
        var boom = system.ActiveProjectiles[0];
        int startX = boom.X;

        boom.Update(new List<EnemyInstance>(), new CollisionMap());
        boom.X.Should().BeGreaterThan(startX);
    }

    [Fact]
    public void Boomerang_ReturnsToPlayer()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireBoomerang(player, isMagical: false);
        var boom = (Boomerang)system.ActiveProjectiles[0];

        // Fly outward until return phase
        for (int i = 0; i < 100; i++)
        {
            boom.UpdateWithPlayer(new List<EnemyInstance>(), new CollisionMap(), player);
            if (boom.IsReturning) break;
        }

        boom.IsReturning.Should().BeTrue("boomerang should start returning");
    }

    [Fact]
    public void Boomerang_StunsEnemies()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireBoomerang(player, isMagical: false);
        var boom = system.ActiveProjectiles[0];

        var enemy = new EnemyInstance { X = boom.X, Y = boom.Y, HP = 5, IsAlive = true };
        boom.Update(new List<EnemyInstance> { enemy }, new CollisionMap());

        enemy.StunTimer.Should().Be(60, "boomerang stuns for 60 frames");
    }

    [Fact]
    public void Boomerang_OneAtATime()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireBoomerang(player, isMagical: false);
        system.FireBoomerang(player, isMagical: false);
        system.ActiveProjectiles.Should().HaveCount(1);
    }

    [Fact]
    public void MagicalBoomerang_HasLongerRange()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireBoomerang(player, isMagical: true);
        var boom = (Boomerang)system.ActiveProjectiles[0];

        boom.MaxRange.Should().BeGreaterThan(64, "magical boomerang has longer range than normal");
    }
}
