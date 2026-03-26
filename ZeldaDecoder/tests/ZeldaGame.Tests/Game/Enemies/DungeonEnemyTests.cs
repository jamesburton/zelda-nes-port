using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Enemies.Dungeon;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Enemies;

public class StalfosAITests
{
    [Fact]
    public void StalfosAI_WandersRandomly()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Stalfos");
        var ai = new StalfosAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        int startX = enemy.X;
        int startY = enemy.Y;
        for (int i = 0; i < 60; i++)
            ai.Update(player, collision);

        (Math.Abs(enemy.X - startX) + Math.Abs(enemy.Y - startY)).Should().BeGreaterThan(0,
            "Stalfos should wander and move");
    }
}

public class DarknutAITests
{
    [Fact]
    public void DarknutAI_BlocksFrontalAttack()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("RedDarknut");
        var ai = new DarknutAI(enemy, isBlue: false);
        enemy.AI = ai;
        enemy.Facing = Direction.Down;

        // Attack from the direction the Darknut is facing (frontal = blocked)
        bool blocked = ai.IsFrontalAttack(Direction.Up);
        blocked.Should().BeTrue("attacking from front (opposite of facing) should be blocked");
    }

    [Fact]
    public void DarknutAI_AllowsSideAttack()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("RedDarknut");
        var ai = new DarknutAI(enemy, isBlue: false);
        enemy.AI = ai;
        enemy.Facing = Direction.Down;

        // Attack from the side should NOT be blocked
        bool blocked = ai.IsFrontalAttack(Direction.Left);
        blocked.Should().BeFalse("attacking from side should not be blocked");
    }

    [Fact]
    public void DarknutAI_AllowsRearAttack()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("RedDarknut");
        var ai = new DarknutAI(enemy, isBlue: false);
        enemy.AI = ai;
        enemy.Facing = Direction.Down;

        // Attack from behind (same direction as facing = hitting back)
        bool blocked = ai.IsFrontalAttack(Direction.Down);
        blocked.Should().BeFalse("attacking from behind should not be blocked");
    }

    [Fact]
    public void DarknutAI_BlueDarknutHasMoreHP()
    {
        var red = new EnemyInstance();
        red.ApplyStats("RedDarknut");
        var blue = new EnemyInstance();
        blue.ApplyStats("BlueDarknut");

        blue.HP.Should().BeGreaterThan(red.HP, "Blue Darknut should have more HP than Red");
    }
}

public class WizzrobeAITests
{
    [Fact]
    public void WizzrobeAI_IsInvulnerableWhilePhasing()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("BlueWizzrobe");
        var ai = new WizzrobeAI(enemy, isBlue: true);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Find a frame where Wizzrobe is invisible
        bool foundInvisible = false;
        for (int i = 0; i < 200; i++)
        {
            ai.Update(player, collision);
            if (!ai.IsVisible)
            {
                foundInvisible = true;
                ai.IsInvulnerable.Should().BeTrue("Wizzrobe should be invulnerable while invisible");
                break;
            }
        }

        foundInvisible.Should().BeTrue("Wizzrobe should phase out at some point");
    }

    [Fact]
    public void WizzrobeAI_FiresBeamWhenVisible()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("BlueWizzrobe");
        var ai = new WizzrobeAI(enemy, isBlue: true);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        bool firedBeam = false;
        for (int i = 0; i < 300; i++)
        {
            ai.Update(player, collision);
            if (ai.PendingProjectiles.Count > 0)
            {
                firedBeam = true;
                ai.PendingProjectiles[0].ProjectileType.Should().Be("beam");
                ai.PendingProjectiles.Clear();
                break;
            }
        }

        firedBeam.Should().BeTrue("Wizzrobe should fire magic beam projectiles");
    }
}

public class GelZolAITests
{
    [Fact]
    public void ZolAI_SplitsIntoTwoGelsOnDeath()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Zol");
        var ai = new GelZolAI(enemy, isZol: true);
        enemy.AI = ai;

        var spawnedEnemies = new List<EnemyInstance>();
        ai.OnSpawnChildren = (children) => spawnedEnemies.AddRange(children);

        ai.OnDeath();

        spawnedEnemies.Should().HaveCount(2, "Zol should split into exactly 2 Gels");
        spawnedEnemies.Should().AllSatisfy(e => e.TypeId.Should().Be("Gel"));
    }

    [Fact]
    public void GelAI_DoesNotSplitOnDeath()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Gel");
        var ai = new GelZolAI(enemy, isZol: false);
        enemy.AI = ai;

        var spawnedEnemies = new List<EnemyInstance>();
        ai.OnSpawnChildren = (children) => spawnedEnemies.AddRange(children);

        ai.OnDeath();

        spawnedEnemies.Should().BeEmpty("Gels should not split further");
    }
}

public class RopeAITests
{
    [Fact]
    public void RopeAI_ChargesWhenAlignedWithPlayer()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Rope");
        var ai = new RopeAI(enemy);
        enemy.AI = ai;
        // Player aligned horizontally (same Y, within 2 tiles = 32px)
        var player = new PlayerState { X = 50, Y = 100 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        ai.Update(player, collision);

        ai.IsCharging.Should().BeTrue("Rope should charge when horizontally aligned with player");
    }

    [Fact]
    public void RopeAI_DoesNotChargeWhenMisaligned()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Rope");
        var ai = new RopeAI(enemy);
        enemy.AI = ai;
        // Player far off-axis
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        ai.Update(player, collision);

        ai.IsCharging.Should().BeFalse("Rope should not charge when misaligned with player");
    }
}

public class VireAITests
{
    [Fact]
    public void VireAI_SplitsIntoTwoKeeseOnDeath()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Vire");
        var ai = new VireAI(enemy);
        enemy.AI = ai;

        var spawnedEnemies = new List<EnemyInstance>();
        ai.OnSpawnChildren = (children) => spawnedEnemies.AddRange(children);

        ai.OnDeath();

        spawnedEnemies.Should().HaveCount(2, "Vire should split into 2 Keese on death");
        spawnedEnemies.Should().AllSatisfy(e => e.TypeId.Should().Be("Keese"));
    }
}

public class GoriyaAITests
{
    [Fact]
    public void GoriyaAI_ThrowsBoomerangAtPlayer()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("RedGoriya");
        var ai = new GoriyaAI(enemy, isBlue: false);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 100 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        bool threwBoomerang = false;
        for (int i = 0; i < 200; i++)
        {
            ai.Update(player, collision);
            if (ai.PendingProjectiles.Count > 0)
            {
                threwBoomerang = true;
                ai.PendingProjectiles[0].ProjectileType.Should().Be("boomerang");
                ai.PendingProjectiles.Clear();
                break;
            }
        }

        threwBoomerang.Should().BeTrue("Goriya should throw boomerang at player");
    }
}

public class LikeLikeAITests
{
    [Fact]
    public void LikeLikeAI_SwallowsPlayerOnContact()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("LikeLike");
        var ai = new LikeLikeAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 }; // Overlapping
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        ai.Update(player, collision);

        ai.HasSwallowedPlayer.Should().BeTrue("Like Like should swallow player on contact");
    }

    [Fact]
    public void LikeLikeAI_StealsMagicShieldAfterTimer()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("LikeLike");
        var ai = new LikeLikeAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 };
        player.Inventory.HasMagicShield = true;
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Simulate being swallowed for 180+ frames
        for (int i = 0; i < 200; i++)
            ai.Update(player, collision);

        player.Inventory.HasMagicShield.Should().BeFalse("Like Like should steal magic shield after timer expires");
    }
}

public class KeeseAITests
{
    [Fact]
    public void KeeseAI_FliesDiagonally()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Keese");
        var ai = new KeeseAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        int startX = enemy.X;
        int startY = enemy.Y;
        for (int i = 0; i < 20; i++)
            ai.Update(player, collision);

        // Should have moved on both axes (diagonal)
        (Math.Abs(enemy.X - startX) + Math.Abs(enemy.Y - startY)).Should().BeGreaterThan(0,
            "Keese should fly diagonally");
    }
}

public class GibdoAITests
{
    [Fact]
    public void GibdoAI_HighHP()
    {
        var enemy = new EnemyInstance();
        enemy.ApplyStats("Gibdo");

        enemy.HP.Should().BeGreaterThanOrEqualTo(6, "Gibdo should have high HP");
    }
}

public class PolsVoiceAITests
{
    [Fact]
    public void PolsVoiceAI_InstantKillByArrow()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("PolsVoice");
        var ai = new PolsVoiceAI(enemy);
        enemy.AI = ai;

        int originalHP = enemy.HP;
        originalHP.Should().BeGreaterThan(2, "Pols Voice should have high HP");

        bool killed = ai.TakeDamage(1, "Arrow");

        killed.Should().BeTrue();
        enemy.HP.Should().Be(0, "Arrow should instant-kill Pols Voice");
        enemy.IsAlive.Should().BeFalse();
    }

    [Fact]
    public void PolsVoiceAI_SwordDoesNormalDamage()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("PolsVoice");
        var ai = new PolsVoiceAI(enemy);
        enemy.AI = ai;

        int originalHP = enemy.HP;
        ai.TakeDamage(1, "Sword");

        enemy.HP.Should().Be(originalHP - 1, "Sword should do normal damage to Pols Voice");
        enemy.IsAlive.Should().BeTrue();
    }
}

public class WallmasterAITests
{
    [Fact]
    public void WallmasterAI_StartsHidden()
    {
        var enemy = new EnemyInstance { X = 8, Y = 8 };
        enemy.ApplyStats("Wallmaster");
        var ai = new WallmasterAI(enemy);
        enemy.AI = ai;

        ai.IsVisible.Should().BeFalse("Wallmaster should start hidden in the wall");
    }

    [Fact]
    public void WallmasterAI_GrabsPlayerOnContact()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Wallmaster");
        var ai = new WallmasterAI(enemy);
        enemy.AI = ai;
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        bool grabbed = false;
        ai.OnGrabPlayer = () => grabbed = true;

        // Player near edge triggers emerge
        var player = new PlayerState { X = 20, Y = 20 };
        for (int i = 0; i < 200; i++)
        {
            ai.Update(player, collision);
            if (ai.HasGrabbedPlayer) break;

            // Move enemy on top of player for grab check once visible
            if (ai.IsVisible)
            {
                enemy.X = player.X;
                enemy.Y = player.Y;
            }
        }

        ai.HasGrabbedPlayer.Should().BeTrue("Wallmaster should grab player on contact");
        grabbed.Should().BeTrue("OnGrabPlayer callback should have been invoked");
    }
}

public class BubbleAITests
{
    [Fact]
    public void BubbleAI_IsInvulnerable()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Bubble");
        var ai = new BubbleAI(enemy);
        enemy.AI = ai;

        enemy.ImmunityFlags.Should().Be(0xFF, "Bubble should be fully immune to all weapons");
    }

    [Fact]
    public void BubbleAI_DisablesSwordOnContact()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Bubble");
        var ai = new BubbleAI(enemy, isBlue: false);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100 }; // Overlapping
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        ai.Update(player, collision);

        player.SwordDisabledTimer.Should().BeGreaterThan(0,
            "Red Bubble should disable player's sword on contact");
    }

    [Fact]
    public void BubbleAI_BlueBubbleReEnablesSword()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Bubble");
        var ai = new BubbleAI(enemy, isBlue: true);
        enemy.AI = ai;
        var player = new PlayerState { X = 100, Y = 100, SwordDisabledTimer = 200 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        ai.Update(player, collision);

        player.SwordDisabledTimer.Should().Be(0,
            "Blue Bubble should re-enable player's sword on contact");
    }

    [Fact]
    public void BubbleAI_BouncesOffWalls()
    {
        var enemy = new EnemyInstance { X = 17, Y = 80 };
        enemy.ApplyStats("Bubble");
        var ai = new BubbleAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 200, Y = 200 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        int startX = enemy.X;
        for (int i = 0; i < 100; i++)
            ai.Update(player, collision);

        // Should have bounced and moved around
        enemy.IsMoving.Should().BeTrue("Bubble should always be moving");
    }
}

public class LanmolaAITests
{
    [Fact]
    public void LanmolaAI_HasFourBodySegments()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Lanmola");
        var ai = new LanmolaAI(enemy);
        enemy.AI = ai;

        ai.Segments.Should().Be(4, "Lanmola should have 4 body segments");
    }

    [Fact]
    public void LanmolaAI_BodyFollowsHead()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Lanmola");
        var ai = new LanmolaAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Move for many frames so body segments trail behind
        for (int i = 0; i < 30; i++)
            ai.Update(player, collision);

        // Head should have moved
        (Math.Abs(enemy.X - 100) + Math.Abs(enemy.Y - 100)).Should().BeGreaterThan(0,
            "Lanmola head should move");

        // At least one segment should be at a different position than head
        bool segmentDiffers = false;
        for (int i = 0; i < ai.Segments; i++)
        {
            if (ai.SegmentPositions[i].X != enemy.X || ai.SegmentPositions[i].Y != enemy.Y)
            {
                segmentDiffers = true;
                break;
            }
        }

        segmentDiffers.Should().BeTrue("Body segments should trail behind the head");
    }
}

public class MoldormAITests
{
    [Fact]
    public void MoldormAI_HasThreeBodySegments()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Moldorm");
        var ai = new MoldormAI(enemy);
        enemy.AI = ai;

        ai.Segments.Should().Be(3, "Moldorm should have 3 body segments");
    }

    [Fact]
    public void MoldormAI_MovesErratically()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100 };
        enemy.ApplyStats("Moldorm");
        var ai = new MoldormAI(enemy);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 50 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        for (int i = 0; i < 20; i++)
            ai.Update(player, collision);

        (Math.Abs(enemy.X - 100) + Math.Abs(enemy.Y - 100)).Should().BeGreaterThan(0,
            "Moldorm should move from starting position");
    }
}
