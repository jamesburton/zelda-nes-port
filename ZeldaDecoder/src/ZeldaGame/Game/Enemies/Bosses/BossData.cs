namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Data record for a boss: type name, HP, and optional variant info.
/// </summary>
public record BossInfo(string BossType, int HP, int HeadCount = 0, int SplitCount = 0);

/// <summary>
/// Static class mapping dungeon numbers to boss types and HP values
/// for Quest 1 and Quest 2. All values from NES ROM data.
/// </summary>
public static class BossData
{
    // Quest 1 boss assignments
    private static readonly Dictionary<int, BossInfo> _quest1 = new()
    {
        [1] = new BossInfo("Aquamentus", 6),
        [2] = new BossInfo("Dodongo", 4),
        [3] = new BossInfo("Manhandla", 12),       // 4 petals x 3 HP each
        [4] = new BossInfo("Gleeok", 20, HeadCount: 2),
        [5] = new BossInfo("Digdogger", 6, SplitCount: 1),
        [6] = new BossInfo("Gohma", 1),             // Red Gohma: 1 arrow
        [7] = new BossInfo("Aquamentus", 6),        // Reuses Aquamentus
        [8] = new BossInfo("Gleeok", 40, HeadCount: 4),
        [9] = new BossInfo("Ganon", 16),            // 16 wooden sword hits or equivalent
    };

    // Quest 2 boss assignments (different dungeon layouts, some boss swaps)
    private static readonly Dictionary<int, BossInfo> _quest2 = new()
    {
        [1] = new BossInfo("Aquamentus", 6),
        [2] = new BossInfo("Dodongo", 4),
        [3] = new BossInfo("Manhandla", 12),
        [4] = new BossInfo("Gleeok", 20, HeadCount: 2),
        [5] = new BossInfo("Dodongo", 4),           // Q2 D5 uses Dodongo
        [6] = new BossInfo("Gohma", 3),             // Blue Gohma: 3 arrows
        [7] = new BossInfo("Aquamentus", 6),        // Q2 D7 reuses Aquamentus
        [8] = new BossInfo("Gleeok", 40, HeadCount: 4),
        [9] = new BossInfo("Ganon", 16),
    };

    /// <summary>
    /// Get boss info for a given dungeon number and quest.
    /// </summary>
    public static BossInfo GetForDungeon(int dungeonNumber, int quest = 1)
    {
        var table = quest == 2 ? _quest2 : _quest1;
        return table.TryGetValue(dungeonNumber, out var info)
            ? info
            : new BossInfo("Unknown", 1);
    }
}
