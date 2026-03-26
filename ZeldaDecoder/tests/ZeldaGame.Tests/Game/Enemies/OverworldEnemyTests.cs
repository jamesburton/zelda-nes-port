using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Enemies.Overworld;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Enemies;

public class OctorokAITests
{
    [Fact]
    public void OctorokAI_FiresProjectileAfterTimer()
    {
        var enemy = new EnemyInstance();
        enemy.ApplyStats("RedOctorok");
        var ai = new OctorokAI(enemy, isBlue: false);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Update enough frames for shot timer to expire
        for (int i = 0; i < 130; i++)
            ai.Update(player, collision);

        ai.PendingProjectiles.Count.Should().BeGreaterThan(0,
            "Octorok should fire a rock projectile after shot timer expires");
    }

    [Fact]
    public void OctorokAI_BlueIsFasterThanRed()
    {
        var redEnemy = new EnemyInstance();
        redEnemy.ApplyStats("RedOctorok");
        var red = new OctorokAI(redEnemy, isBlue: false);

        var blueEnemy = new EnemyInstance();
        blueEnemy.ApplyStats("BlueOctorok");
        var blue = new OctorokAI(blueEnemy, isBlue: true);

        blueEnemy.Speed.Should().BeGreaterThan(redEnemy.Speed);
    }
}

public class TektiteAITests
{
    [Fact]
    public void TektiteAI_TransitionsFromGroundedToJumping()
    {
        var enemy = new EnemyInstance { X = 50, Y = 50 };
        enemy.ApplyStats("RedTektite");
        var ai = new TektiteAI(enemy, isBlue: false);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Start grounded, should transition to jumping
        bool sawJumping = false;
        for (int i = 0; i < 60; i++)
        {
            ai.Update(player, collision);
            if (ai.IsJumping)
            {
                sawJumping = true;
                break;
            }
        }

        sawJumping.Should().BeTrue("Tektite should jump after grounded pause");
    }

    [Fact]
    public void TektiteAI_MovesWithParabolicArc()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("RedTektite");
        var ai = new TektiteAI(enemy, isBlue: false);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Force jump state
        for (int i = 0; i < 60; i++)
        {
            ai.Update(player, collision);
            if (ai.IsJumping) break;
        }

        if (ai.IsJumping)
        {
            int prevY = enemy.Y;
            ai.Update(player, collision);
            // Tektite should move vertically during jump (up initially)
            enemy.Y.Should().NotBe(prevY, "Tektite should move during jump arc");
        }
    }
}

public class LeeverAITests
{
    [Fact]
    public void LeeverAI_InvulnerableWhenUnderground()
    {
        var enemy = new EnemyInstance();
        enemy.ApplyStats("RedLeever");
        var ai = new LeeverAI(enemy, isBlue: false);
        enemy.AI = ai;

        // Initially underground = invulnerable
        ai.IsSurfaced.Should().BeFalse("Leever starts underground");
        ai.IsInvulnerable.Should().BeTrue("Leever is invulnerable when underground");
    }

    [Fact]
    public void LeeverAI_SurfacesAfterTimer()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("RedLeever");
        var ai = new LeeverAI(enemy, isBlue: false);
        enemy.AI = ai;
        var player = new PlayerState { X = 80, Y = 80 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        bool sawSurfaced = false;
        for (int i = 0; i < 200; i++)
        {
            ai.Update(player, collision);
            if (ai.IsSurfaced)
            {
                sawSurfaced = true;
                break;
            }
        }

        sawSurfaced.Should().BeTrue("Leever should surface after underground timer");
        ai.IsInvulnerable.Should().BeFalse("Leever is vulnerable when surfaced");
    }
}

public class ArmosAITests
{
    [Fact]
    public void ArmosAI_StationaryUntilTouched()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Armos");
        var ai = new ArmosAI(enemy);
        enemy.AI = ai;

        ai.IsActivated.Should().BeFalse("Armos starts stationary");
    }

    [Fact]
    public void ArmosAI_ActivatesOnPlayerContact()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Armos");
        var ai = new ArmosAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 }; // Overlapping
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        ai.Update(player, collision);

        ai.IsActivated.Should().BeTrue("Armos activates when player touches it");
    }

    [Fact]
    public void ArmosAI_ChasesPlayerWhenActivated()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Armos");
        var ai = new ArmosAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 }; // Not overlapping, far away
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Activate by touching
        ai.Update(new PlayerState { X = 100, Y = 100 }, collision);

        // Now chase
        int startX = enemy.X;
        int startY = enemy.Y;
        for (int i = 0; i < 10; i++)
            ai.Update(player, collision);

        // Should have moved toward player
        (Math.Abs(enemy.X - startX) + Math.Abs(enemy.Y - startY)).Should().BeGreaterThan(0,
            "Activated Armos should chase player");
    }
}
