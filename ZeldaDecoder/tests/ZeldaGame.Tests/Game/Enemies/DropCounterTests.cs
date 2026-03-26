using FluentAssertions;
using ZeldaGame.Game.Enemies;

namespace ZeldaGame.Tests.Game.Enemies;

public class DropCounterTests
{
    [Fact]
    public void OnEnemyKilled_GroupX_ReturnsNull()
    {
        var counter = new DropCounter();

        var drop = counter.OnEnemyKilled(EnemyDropGroup.X, killedWithBomb: false);

        drop.Should().BeNull();
    }

    [Fact]
    public void OnEnemyKilled_GroupA_CyclesThrough10Positions()
    {
        var counter = new DropCounter();
        var drops = new List<ItemDrop?>();

        for (int i = 0; i < 10; i++)
        {
            drops.Add(counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false));
        }

        // Group A table: Rupee, Heart, Rupee, Fairy, Rupee, Heart, Heart, Rupee, Heart, Heart
        drops.Should().HaveCount(10);
        drops.Should().NotContain((ItemDrop?)null);
    }

    [Fact]
    public void OnEnemyKilled_CounterWrapsAfter10()
    {
        var counter = new DropCounter();

        // Kill 9 enemies to advance kill counter to position 9
        // Then reset consecutive counter so forced drop doesn't interfere
        for (int i = 0; i < 9; i++)
            counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);
        counter.OnPlayerHit(); // Reset consecutive to avoid forced drop on kill 10

        // Kill 10th -- counter at position 9 (last)
        counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);
        counter.OnPlayerHit();

        // Kill 11th -- should wrap back to position 0
        var drop11 = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);

        // Reset and get first drop to compare
        var fresh = new DropCounter();
        var drop1 = fresh.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);

        drop11.Should().Be(drop1);
    }

    [Fact]
    public void ForcedDrop_16ConsecutiveKills_DropsFairy()
    {
        var counter = new DropCounter();

        ItemDrop? lastDrop = null;
        for (int i = 0; i < 16; i++)
        {
            lastDrop = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);
        }

        lastDrop.Should().Be(ItemDrop.Fairy);
    }

    [Fact]
    public void ForcedDrop_10ConsecutiveKills_DropsRupee()
    {
        var counter = new DropCounter();

        ItemDrop? lastDrop = null;
        for (int i = 0; i < 10; i++)
        {
            lastDrop = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);
        }

        lastDrop.Should().Be(ItemDrop.FiveRupees);
    }

    [Fact]
    public void ForcedDrop_10ConsecutiveKillsWithBomb_DropsBomb()
    {
        var counter = new DropCounter();

        ItemDrop? lastDrop = null;
        for (int i = 0; i < 10; i++)
        {
            lastDrop = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: true);
        }

        lastDrop.Should().Be(ItemDrop.Bomb);
    }

    [Fact]
    public void OnPlayerHit_ResetsConsecutiveKillCounter()
    {
        var counter = new DropCounter();

        // Kill 9 enemies
        for (int i = 0; i < 9; i++)
            counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);

        // Player takes hit
        counter.OnPlayerHit();

        // 10th kill after reset -- should NOT be forced drop
        var drop = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);

        // It should be a normal drop (position 9 in table), not forced FiveRupees
        drop.Should().NotBe(ItemDrop.FiveRupees);
    }

    [Fact]
    public void FairyCounter_NotResetByPlayerHit()
    {
        var counter = new DropCounter();

        // Kill 15 enemies
        for (int i = 0; i < 15; i++)
            counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);

        // Player takes hit (resets consecutive but NOT fairy counter)
        counter.OnPlayerHit();

        // 16th kill should still trigger fairy
        var drop = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);
        drop.Should().Be(ItemDrop.Fairy);
    }

    [Fact]
    public void FairyCounterPriority_FairyOverrides10KillStreak()
    {
        var counter = new DropCounter();

        // Kill 16 enemies in a row -- both fairy (16) and streak (10) trigger
        // Fairy has priority
        ItemDrop? lastDrop = null;
        for (int i = 0; i < 16; i++)
        {
            lastDrop = counter.OnEnemyKilled(EnemyDropGroup.A, killedWithBomb: false);
        }

        lastDrop.Should().Be(ItemDrop.Fairy);
    }
}
