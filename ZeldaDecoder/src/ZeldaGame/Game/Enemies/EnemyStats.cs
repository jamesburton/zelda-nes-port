namespace ZeldaGame.Game.Enemies;

/// <summary>
/// NES-accurate enemy stat values. Curated from known NES data tables,
/// NOT from decoder output (which has byte alignment issues).
/// </summary>
public record EnemyStat(int HP, int ContactDamage, int Speed, EnemyDropGroup DropGroup, int ImmunityFlags = 0);

/// <summary>
/// Drop group determines which column of the drop table an enemy uses.
/// Group X means no drops.
/// </summary>
public enum EnemyDropGroup
{
    A, B, C, D, X
}

/// <summary>
/// Items that can be dropped by enemies.
/// </summary>
public enum ItemDrop
{
    Rupee,
    FiveRupees,
    Heart,
    Fairy,
    Bomb,
    Clock,
    OneRupee
}

/// <summary>
/// Static lookup of NES-accurate enemy stats by type ID string.
/// </summary>
public static class EnemyStats
{
    // Stub -- will be populated in GREEN phase
    private static readonly Dictionary<string, EnemyStat> _stats = new();

    public static IReadOnlyDictionary<string, EnemyStat> AllTypes => _stats;

    public static EnemyStat Get(string typeId)
    {
        return _stats.TryGetValue(typeId, out var stat) ? stat : new EnemyStat(1, 1, 1, EnemyDropGroup.X);
    }
}
