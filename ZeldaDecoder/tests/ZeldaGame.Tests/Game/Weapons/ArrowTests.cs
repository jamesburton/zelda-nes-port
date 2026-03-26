using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Weapons;

public class ArrowTests
{
    [Fact]
    public void Arrow_FiresInFacingDirection()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireArrow(player, isSilver: false);
        var arrow = system.ActiveProjectiles[0];
        int startX = arrow.X;

        arrow.Update(new List<EnemyInstance>(), new CollisionMap());
        arrow.X.Should().BeGreaterThan(startX);
    }

    [Fact]
    public void Arrow_DealsCorrectDamage()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireArrow(player, isSilver: false);
        system.ActiveProjectiles[0].Damage.Should().Be(WeaponDamage.Arrow);
    }

    [Fact]
    public void SilverArrow_DealsMoreDamage()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireArrow(player, isSilver: true);
        system.ActiveProjectiles[0].Damage.Should().Be(WeaponDamage.SilverArrow);
    }

    [Fact]
    public void Arrow_DestroyedOnEnemyHit()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireArrow(player, isSilver: false);
        var arrow = system.ActiveProjectiles[0];

        var enemy = new EnemyInstance { X = arrow.X, Y = arrow.Y, HP = 10, IsAlive = true };
        arrow.Update(new List<EnemyInstance> { enemy }, new CollisionMap());

        arrow.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Arrow_OneAtATime()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireArrow(player, isSilver: false);
        system.FireArrow(player, isSilver: false);
        system.ActiveProjectiles.Should().HaveCount(1);
    }
}
