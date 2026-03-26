using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Weapons;

public class SwordBeamTests
{
    [Fact]
    public void SwordBeam_OnlyFiresAtFullHP()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 6, MaxHP = 6, Facing = Direction.Right };

        system.FireSwordBeam(player);
        system.ActiveProjectiles.Should().HaveCount(1);
    }

    [Fact]
    public void SwordBeam_DoesNotFireWhenDamaged()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 4, MaxHP = 6, Facing = Direction.Right };

        system.FireSwordBeam(player);
        system.ActiveProjectiles.Should().BeEmpty();
    }

    [Fact]
    public void SwordBeam_TravelsInFacingDirection()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 6, MaxHP = 6, Facing = Direction.Right, X = 50, Y = 50 };

        system.FireSwordBeam(player);
        var beam = system.ActiveProjectiles[0];
        int startX = beam.X;

        beam.Update(new List<EnemyInstance>(), new CollisionMap());
        beam.X.Should().BeGreaterThan(startX, "beam should move right");
    }

    [Fact]
    public void SwordBeam_DealsSwordBeamDamage()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 6, MaxHP = 6, Facing = Direction.Right, X = 50, Y = 50 };

        system.FireSwordBeam(player);
        var beam = system.ActiveProjectiles[0];
        beam.Damage.Should().Be(WeaponDamage.SwordBeam);
    }

    [Fact]
    public void SwordBeam_DestroyedOnEnemyHit()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 6, MaxHP = 6, Facing = Direction.Right, X = 50, Y = 50 };

        system.FireSwordBeam(player);
        var beam = system.ActiveProjectiles[0];

        var enemy = new EnemyInstance { X = beam.X, Y = beam.Y, HP = 10, IsAlive = true };
        beam.Update(new List<EnemyInstance> { enemy }, new CollisionMap());

        beam.IsActive.Should().BeFalse("beam destroyed on hit");
        enemy.HP.Should().Be(10 - WeaponDamage.SwordBeam);
    }

    [Fact]
    public void SwordBeam_DestroyedOffScreen()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 6, MaxHP = 6, Facing = Direction.Right, X = 240, Y = 50 };

        system.FireSwordBeam(player);
        var beam = system.ActiveProjectiles[0];

        // Update many frames to move off screen
        for (int i = 0; i < 20; i++)
            beam.Update(new List<EnemyInstance>(), new CollisionMap());

        beam.IsActive.Should().BeFalse("beam goes off-screen");
    }

    [Fact]
    public void SwordBeam_OnlyOneAtATime()
    {
        var system = new WeaponSystem();
        var player = new PlayerState { HP = 6, MaxHP = 6, Facing = Direction.Right };

        system.FireSwordBeam(player);
        system.FireSwordBeam(player);
        system.ActiveProjectiles.Should().HaveCount(1);
    }
}
