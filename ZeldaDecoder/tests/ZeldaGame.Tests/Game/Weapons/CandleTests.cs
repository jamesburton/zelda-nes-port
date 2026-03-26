using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Weapons;

public class CandleTests
{
    [Fact]
    public void CandleFire_FiresInFacingDirection()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireCandle(player, isRed: false, screenId: 0);
        var fire = system.ActiveProjectiles[0];
        int startX = fire.X;

        fire.Update(new List<EnemyInstance>(), new CollisionMap());
        fire.X.Should().BeGreaterThan(startX);
    }

    [Fact]
    public void CandleFire_DealFireDamage()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireCandle(player, isRed: false, screenId: 0);
        system.ActiveProjectiles[0].Damage.Should().Be(WeaponDamage.Fire);
    }

    [Fact]
    public void BlueCandle_LimitedToOncePerScreen()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireCandle(player, isRed: false, screenId: 1);
        // Deactivate first one
        system.ActiveProjectiles[0].IsActive = false;
        system.UpdateAll();

        system.FireCandle(player, isRed: false, screenId: 1);
        system.ActiveProjectiles.Should().BeEmpty("blue candle can only fire once per screen");
    }

    [Fact]
    public void RedCandle_UnlimitedPerScreen()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireCandle(player, isRed: true, screenId: 1);
        system.ActiveProjectiles[0].IsActive = false;
        system.UpdateAll();

        system.FireCandle(player, isRed: true, screenId: 1);
        system.ActiveProjectiles.Should().HaveCount(1, "red candle is unlimited");
    }

    [Fact]
    public void CandleFire_OneAtATime()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { Facing = Direction.Right, X = 50, Y = 50 };

        system.FireCandle(player, isRed: true, screenId: 0);
        system.FireCandle(player, isRed: true, screenId: 0);
        system.ActiveProjectiles.Should().HaveCount(1);
    }
}
