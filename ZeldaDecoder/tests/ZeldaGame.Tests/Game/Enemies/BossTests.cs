using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Enemies.Bosses;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Weapons;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.Enemies;

// ============================================================
// BossBase tests
// ============================================================
public class BossBaseTests
{
    [Fact]
    public void BossBase_IsBoss_ReturnsTrue()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 6 };
        var boss = new AquamentusAI(enemy, 1);
        boss.IsBoss.Should().BeTrue();
    }

    [Fact]
    public void BossBase_OnDefeated_DropsHeartContainer()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 1 };
        var boss = new AquamentusAI(enemy, 1);
        enemy.AI = boss;

        enemy.HP = 0;
        enemy.IsAlive = false;
        boss.CheckDefeated();

        boss.DroppedHeartContainer.Should().BeTrue(
            "All bosses must drop a Heart Container when defeated");
        boss.HeartContainerX.Should().Be(100);
        boss.HeartContainerY.Should().Be(100);
    }

    [Fact]
    public void BossBase_DefeatedState_PersistsViaFlag()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 1 };
        var boss = new AquamentusAI(enemy, 1);
        enemy.AI = boss;

        enemy.HP = 0;
        enemy.IsAlive = false;
        boss.CheckDefeated();

        boss.IsDefeated.Should().BeTrue();
    }
}

// ============================================================
// BossData tests
// ============================================================
public class BossDataTests
{
    [Theory]
    [InlineData(1, "Aquamentus")]
    [InlineData(2, "Dodongo")]
    [InlineData(3, "Manhandla")]
    [InlineData(4, "Gleeok")]
    [InlineData(5, "Digdogger")]
    [InlineData(6, "Gohma")]
    [InlineData(7, "Aquamentus")] // Quest 1 level 7 reuses Aquamentus
    [InlineData(8, "Gleeok")]
    [InlineData(9, "Ganon")]
    public void BossData_CorrectBossForDungeon(int dungeon, string expectedBoss)
    {
        var data = BossData.GetForDungeon(dungeon, quest: 1);
        data.BossType.Should().Be(expectedBoss);
    }

    [Fact]
    public void BossData_AllDungeonsHaveHP()
    {
        for (int d = 1; d <= 9; d++)
        {
            var data = BossData.GetForDungeon(d, quest: 1);
            data.HP.Should().BeGreaterThan(0, $"Dungeon {d} boss should have HP");
        }
    }
}

// ============================================================
// Aquamentus tests
// ============================================================
public class AquamentusAITests
{
    [Fact]
    public void Aquamentus_Fires3FireballSpread()
    {
        var enemy = new EnemyInstance { X = 200, Y = 80, HP = 6, Speed = 1 };
        var ai = new AquamentusAI(enemy, 1);
        enemy.AI = ai;
        var player = new PlayerState { X = 50, Y = 80 };
        var collision = new CollisionMap();
        collision.Fill(CollisionType.Walkable);

        // Force fire timer to expire
        for (int i = 0; i < 130; i++)
        {
            ai.PendingProjectiles.Clear();
            ai.Update(player, collision);
        }

        // Should have fired 3 fireballs in a spread pattern
        ai.PendingProjectiles.Count.Should().Be(3,
            "Aquamentus fires 3 fireballs in a spread pattern");
    }

    [Fact]
    public void Aquamentus_VulnerableToSwordAndBombs()
    {
        var enemy = new EnemyInstance { X = 200, Y = 80, HP = 6, Speed = 1 };
        var ai = new AquamentusAI(enemy, 1);
        ai.TakeDamage(WeaponDamage.WoodenSword, "Sword").Should().BeTrue();
        enemy.HP.Should().Be(5);
    }

    [Fact]
    public void Aquamentus_BoomerangOnlyStuns()
    {
        var enemy = new EnemyInstance { X = 200, Y = 80, HP = 6, Speed = 1 };
        var ai = new AquamentusAI(enemy, 1);
        ai.TakeDamage(WeaponDamage.Boomerang, "Boomerang").Should().BeFalse();
        enemy.HP.Should().Be(6, "Boomerang should not damage Aquamentus");
    }
}

// ============================================================
// Dodongo tests
// ============================================================
public class DodongoAITests
{
    [Fact]
    public void Dodongo_ImmuneToAllWeapons()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 4, Speed = 1 };
        var ai = new DodongoAI(enemy, 2);

        ai.TakeDamage(WeaponDamage.WoodenSword, "Sword").Should().BeFalse();
        ai.TakeDamage(WeaponDamage.Arrow, "Arrow").Should().BeFalse();
        ai.TakeDamage(WeaponDamage.Bomb, "Bomb").Should().BeFalse();

        enemy.HP.Should().Be(4, "Dodongo should be immune to direct weapon hits");
    }

    [Fact]
    public void Dodongo_EatsBombWhenOverlapping()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 4, Speed = 1 };
        var ai = new DodongoAI(enemy, 2);

        // Simulate bomb overlap (bomb at same position, fuse still active)
        ai.TryEatBomb(100, 100, isFuseActive: true).Should().BeTrue();
        ai.EatenBombs.Should().Be(1);
    }

    [Fact]
    public void Dodongo_StunnedAfter2Bombs_VulnerableToSword()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 4, Speed = 1 };
        var ai = new DodongoAI(enemy, 2);

        ai.TryEatBomb(100, 100, isFuseActive: true);
        ai.TryEatBomb(100, 100, isFuseActive: true);

        ai.IsStunned.Should().BeTrue("Dodongo should be stunned after eating 2 bombs");

        // Now sword should work
        ai.TakeDamage(WeaponDamage.WoodenSword, "Sword").Should().BeTrue();
    }
}

// ============================================================
// Manhandla tests
// ============================================================
public class ManhandlaAITests
{
    [Fact]
    public void Manhandla_SpeedsUpAsPetalsDie()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 12, Speed = 1 };
        var ai = new ManhandlaAI(enemy, 3);

        int initialSpeed = ai.CurrentSpeed;
        ai.DestroyPetal(0); // Kill one petal
        int newSpeed = ai.CurrentSpeed;

        newSpeed.Should().BeGreaterThan(initialSpeed,
            "Manhandla speeds up as petals die (speed = 5 - petalCount)");
    }

    [Fact]
    public void Manhandla_CenterBombKillsAllPetals()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 12, Speed = 1 };
        var ai = new ManhandlaAI(enemy, 3);

        ai.AlivePetalCount.Should().Be(4);
        ai.HitCenter(WeaponDamage.Bomb, "Bomb");
        ai.AlivePetalCount.Should().Be(0,
            "Bomb at center kills all petals instantly");
    }

    [Fact]
    public void Manhandla_Starts4Petals()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 12, Speed = 1 };
        var ai = new ManhandlaAI(enemy, 3);
        ai.AlivePetalCount.Should().Be(4);
    }
}

// ============================================================
// Gleeok tests
// ============================================================
public class GleeokAITests
{
    [Fact]
    public void Gleeok_CorrectHeadCountByDungeon()
    {
        var e4 = new EnemyInstance { X = 100, Y = 100, HP = 20, Speed = 1 };
        var g4 = new GleeokAI(e4, 4);
        g4.HeadCount.Should().Be(2, "Dungeon 4 Gleeok has 2 heads");

        var e6 = new EnemyInstance { X = 100, Y = 100, HP = 30, Speed = 1 };
        var g6 = new GleeokAI(e6, 6);
        g6.HeadCount.Should().Be(3, "Dungeon 6 Gleeok has 3 heads");

        var e8 = new EnemyInstance { X = 100, Y = 100, HP = 40, Speed = 1 };
        var g8 = new GleeokAI(e8, 8);
        g8.HeadCount.Should().Be(4, "Dungeon 8 Gleeok has 4 heads");
    }

    [Fact]
    public void Gleeok_SeveredHeadBecomesFlying()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 20, Speed = 1 };
        var ai = new GleeokAI(enemy, 4);

        // Damage head 0 until severed
        for (int i = 0; i < 10; i++)
            ai.DamageHead(0, 1);

        ai.SeveredHeadCount.Should().BeGreaterThan(0,
            "Severed heads should detach and fly independently");
    }
}

// ============================================================
// Digdogger tests
// ============================================================
public class DigdoggerAITests
{
    [Fact]
    public void Digdogger_InvulnerableBeforeRecorder()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 6, Speed = 1 };
        var ai = new DigdoggerAI(enemy, 5, splitCount: 1);

        ai.TakeDamage(WeaponDamage.WoodenSword, "Sword").Should().BeFalse();
        ai.TakeDamage(WeaponDamage.Bomb, "Bomb").Should().BeFalse();
        enemy.HP.Should().Be(6, "Digdogger is invulnerable until Recorder is played");
    }

    [Fact]
    public void Digdogger_RecorderCausesSplit()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 6, Speed = 1 };
        var ai = new DigdoggerAI(enemy, 5, splitCount: 3);

        ai.OnRecorderPlayed();

        ai.HasSplit.Should().BeTrue();
        ai.MiniDigdoggers.Count.Should().Be(3,
            "Digdogger variant with splitCount=3 splits into 3 minis");
    }

    [Fact]
    public void Digdogger_SingleSplitVariant()
    {
        var enemy = new EnemyInstance { X = 100, Y = 100, HP = 6, Speed = 1 };
        var ai = new DigdoggerAI(enemy, 7, splitCount: 1);

        ai.OnRecorderPlayed();

        ai.MiniDigdoggers.Count.Should().Be(1);
    }
}
