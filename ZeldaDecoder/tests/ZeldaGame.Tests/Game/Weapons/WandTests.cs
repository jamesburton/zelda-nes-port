using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Weapons;

public class WandTests
{
    [Fact]
    public void WandProjectile_FiresInFacingDirection()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireWand(player, hasBook: false);
        var wand = system.ActiveProjectiles[0];
        int startX = wand.X;

        wand.Update(new List<EnemyInstance>(), new CollisionMap());
        wand.X.Should().BeGreaterThan(startX);
    }

    [Fact]
    public void WandProjectile_DealsWandDamage()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireWand(player, hasBook: false);
        system.ActiveProjectiles[0].Damage.Should().Be(WeaponDamage.WandBeam);
    }

    [Fact]
    public void WandProjectile_WithBook_CreatesFireOnImpact()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireWand(player, hasBook: true);
        var wand = (WandProjectile)system.ActiveProjectiles[0];

        var enemy = new EnemyInstance { X = wand.X, Y = wand.Y, HP = 10, IsAlive = true };
        wand.Update(new List<EnemyInstance> { enemy }, new CollisionMap());

        // After wand hit, a fire projectile should be spawned
        wand.SpawnedFire.Should().NotBeNull("book upgrade creates fire at impact");
    }

    [Fact]
    public void WandProjectile_WithoutBook_NoFireOnImpact()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireWand(player, hasBook: false);
        var wand = (WandProjectile)system.ActiveProjectiles[0];

        var enemy = new EnemyInstance { X = wand.X, Y = wand.Y, HP = 10, IsAlive = true };
        wand.Update(new List<EnemyInstance> { enemy }, new CollisionMap());

        wand.SpawnedFire.Should().BeNull("no book means no fire");
    }

    [Fact]
    public void WandProjectile_OneAtATime()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireWand(player, hasBook: false);
        system.FireWand(player, hasBook: false);
        system.ActiveProjectiles.Should().HaveCount(1);
    }
}
