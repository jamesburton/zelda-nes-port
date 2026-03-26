namespace ZeldaGame.Game.Enemies;

/// <summary>
/// NES-faithful deterministic drop counter system.
/// Kill counter cycles 0-9 through group-based drop tables.
/// Forced drops: 10 consecutive kills -> rupee/bomb, 16 kills -> fairy.
/// Player hit resets consecutive counter but NOT fairy counter.
/// </summary>
public sealed class DropCounter
{
    private int _killCounter; // 0-9 cycling through drop table position
    private int _consecutiveKills; // Resets on player hit
    private int _fairyCount; // Counts to 16, never reset by player hit
    private bool _lastKillWasBomb; // Tracks if kills were done with bombs

    /// <summary>
    /// Called when an enemy is killed. Returns the item drop, or null if no drop.
    /// </summary>
    public ItemDrop? OnEnemyKilled(EnemyDropGroup group, bool killedWithBomb)
    {
        if (group == EnemyDropGroup.X) return null;

        _consecutiveKills++;
        _fairyCount++;
        if (killedWithBomb) _lastKillWasBomb = true;

        // Forced drops take priority (fairy > 10-kill streak)
        if (_fairyCount >= 16)
        {
            _fairyCount = 0;
            _consecutiveKills = 0;
            _lastKillWasBomb = false;
            return ItemDrop.Fairy;
        }

        if (_consecutiveKills >= 10)
        {
            var forcedDrop = _lastKillWasBomb ? ItemDrop.Bomb : ItemDrop.FiveRupees;
            _consecutiveKills = 0;
            _lastKillWasBomb = false;
            return forcedDrop;
        }

        // Standard drop from group + counter position
        var drop = DropTable.GetDrop(group, _killCounter);
        _killCounter = (_killCounter + 1) % 10;
        return drop;
    }

    /// <summary>
    /// Called when player takes damage. Resets consecutive kill counter.
    /// Fairy counter is NOT affected.
    /// </summary>
    public void OnPlayerHit()
    {
        _consecutiveKills = 0;
        _lastKillWasBomb = false;
    }
}

/// <summary>
/// NES drop tables. Four groups (A/B/C/D), each with 10-position sequences.
/// These are the exact NES drop table values.
/// </summary>
public static class DropTable
{
    // NES drop table sequences (10 items each)
    private static readonly ItemDrop[] GroupA =
    {
        ItemDrop.Rupee, ItemDrop.Heart, ItemDrop.Rupee, ItemDrop.Fairy,
        ItemDrop.Rupee, ItemDrop.Heart, ItemDrop.Heart, ItemDrop.Rupee,
        ItemDrop.Heart, ItemDrop.Heart
    };

    private static readonly ItemDrop[] GroupB =
    {
        ItemDrop.Bomb, ItemDrop.Rupee, ItemDrop.Clock, ItemDrop.Rupee,
        ItemDrop.Heart, ItemDrop.Bomb, ItemDrop.Rupee, ItemDrop.Bomb,
        ItemDrop.Heart, ItemDrop.Heart
    };

    private static readonly ItemDrop[] GroupC =
    {
        ItemDrop.Rupee, ItemDrop.Heart, ItemDrop.Rupee, ItemDrop.FiveRupees,
        ItemDrop.Heart, ItemDrop.Clock, ItemDrop.Rupee, ItemDrop.Rupee,
        ItemDrop.Rupee, ItemDrop.FiveRupees
    };

    private static readonly ItemDrop[] GroupD =
    {
        ItemDrop.Heart, ItemDrop.Fairy, ItemDrop.Rupee, ItemDrop.Heart,
        ItemDrop.Fairy, ItemDrop.Heart, ItemDrop.Heart, ItemDrop.Heart,
        ItemDrop.Rupee, ItemDrop.Heart
    };

    public static ItemDrop GetDrop(EnemyDropGroup group, int position)
    {
        var table = group switch
        {
            EnemyDropGroup.A => GroupA,
            EnemyDropGroup.B => GroupB,
            EnemyDropGroup.C => GroupC,
            EnemyDropGroup.D => GroupD,
            _ => GroupA
        };
        return table[position % 10];
    }
}
