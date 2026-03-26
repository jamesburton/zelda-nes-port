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
/// All values curated from NES ROM analysis and verified against known Zelda data.
/// </summary>
public static class EnemyStats
{
    private static readonly Dictionary<string, EnemyStat> _stats = new()
    {
        // --- Overworld enemies ---
        ["RedOctorok"]   = new EnemyStat(1, 1, 1, EnemyDropGroup.A),
        ["BlueOctorok"]  = new EnemyStat(2, 1, 2, EnemyDropGroup.B),
        ["RedMoblin"]    = new EnemyStat(2, 1, 1, EnemyDropGroup.A),
        ["BlueMoblin"]   = new EnemyStat(3, 1, 2, EnemyDropGroup.B),
        ["RedTektite"]   = new EnemyStat(1, 1, 2, EnemyDropGroup.A),
        ["BlueTektite"]  = new EnemyStat(1, 1, 3, EnemyDropGroup.B),
        ["RedLeever"]    = new EnemyStat(2, 1, 2, EnemyDropGroup.B),
        ["BlueLeever"]   = new EnemyStat(4, 1, 3, EnemyDropGroup.C),
        ["Zora"]         = new EnemyStat(2, 1, 1, EnemyDropGroup.C),
        ["RedLynel"]     = new EnemyStat(4, 2, 2, EnemyDropGroup.C),
        ["BlueLynel"]    = new EnemyStat(6, 4, 3, EnemyDropGroup.C),
        ["Peahat"]       = new EnemyStat(2, 1, 2, EnemyDropGroup.B),
        ["Armos"]        = new EnemyStat(3, 1, 2, EnemyDropGroup.A),
        ["Ghini"]        = new EnemyStat(5, 1, 1, EnemyDropGroup.X),
        ["Rock"]         = new EnemyStat(0, 1, 0, EnemyDropGroup.X, ImmunityFlags: 0xFF), // Invulnerable projectile

        // --- Dungeon enemies ---
        ["Stalfos"]      = new EnemyStat(2, 1, 2, EnemyDropGroup.D),
        ["RedDarknut"]   = new EnemyStat(4, 1, 2, EnemyDropGroup.C),
        ["BlueDarknut"]  = new EnemyStat(8, 2, 2, EnemyDropGroup.B),
        ["RedWizzrobe"]  = new EnemyStat(3, 1, 2, EnemyDropGroup.C),
        ["BlueWizzrobe"] = new EnemyStat(3, 2, 2, EnemyDropGroup.D),
        ["Gibdo"]        = new EnemyStat(6, 1, 1, EnemyDropGroup.D),
        ["LikeLike"]     = new EnemyStat(4, 1, 1, EnemyDropGroup.D),
        ["Keese"]        = new EnemyStat(1, 1, 2, EnemyDropGroup.X),
        ["Gel"]          = new EnemyStat(1, 1, 1, EnemyDropGroup.X),
        ["Zol"]          = new EnemyStat(2, 1, 1, EnemyDropGroup.D),
        ["Rope"]         = new EnemyStat(2, 1, 3, EnemyDropGroup.B),
        ["Vire"]         = new EnemyStat(4, 1, 2, EnemyDropGroup.C),
        ["PolsVoice"]    = new EnemyStat(6, 1, 2, EnemyDropGroup.D),
        ["Wallmaster"]   = new EnemyStat(2, 1, 1, EnemyDropGroup.X),
        ["Bubble"]       = new EnemyStat(0, 0, 2, EnemyDropGroup.X, ImmunityFlags: 0xFF), // Invulnerable, disables sword
        ["Goriya"]       = new EnemyStat(3, 1, 1, EnemyDropGroup.C),
        ["RedGoriya"]    = new EnemyStat(3, 1, 1, EnemyDropGroup.C),
        ["BlueGoriya"]   = new EnemyStat(5, 2, 2, EnemyDropGroup.D),
        ["Lanmola"]      = new EnemyStat(4, 1, 2, EnemyDropGroup.X),
        ["Moldorm"]      = new EnemyStat(2, 1, 2, EnemyDropGroup.X),
        ["Trap"]         = new EnemyStat(0, 1, 4, EnemyDropGroup.X, ImmunityFlags: 0xFF), // Invulnerable blade trap
        ["Patra"]        = new EnemyStat(8, 1, 2, EnemyDropGroup.X),
    };

    public static IReadOnlyDictionary<string, EnemyStat> AllTypes => _stats;

    public static EnemyStat Get(string typeId)
    {
        return _stats.TryGetValue(typeId, out var stat) ? stat : new EnemyStat(1, 1, 1, EnemyDropGroup.X);
    }
}
