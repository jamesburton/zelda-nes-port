namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Tracks which dungeon bosses have been defeated and manages
/// boss room door locking. Doors stay locked when entering a boss room
/// (if boss alive) and unlock when boss is defeated.
/// Boss stays defeated if room is revisited.
/// </summary>
public sealed class BossRoomState
{
    private readonly HashSet<int> _defeatedBosses = new();

    /// <summary>
    /// Check if the boss for a given dungeon has been defeated.
    /// </summary>
    public bool IsBossDefeated(int dungeonNumber)
    {
        return _defeatedBosses.Contains(dungeonNumber);
    }

    /// <summary>
    /// Mark a dungeon's boss as defeated. Unlocks doors and prevents respawn.
    /// </summary>
    public void MarkBossDefeated(int dungeonNumber)
    {
        _defeatedBosses.Add(dungeonNumber);
    }

    /// <summary>
    /// Check if doors should be locked in a boss room.
    /// Doors are locked while the boss is alive (not defeated).
    /// </summary>
    public bool AreDoorsLocked(int dungeonNumber)
    {
        return !IsBossDefeated(dungeonNumber);
    }
}
