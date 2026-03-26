using ZeldaGame.Data;

namespace ZeldaGame.Game.World;

/// <summary>
/// Manages quest switching between Quest 1 and Quest 2.
/// Quest 2 has different dungeon entrance locations, room layouts, item placements,
/// and harder enemy configurations.
/// Triggered by: (a) defeating Ganon in Quest 1, or (b) entering name "ZELDA" at file select.
/// </summary>
public sealed class SecondQuest
{
    private QuestFile? _quest1Data;
    private QuestFile? _quest2Data;

    /// <summary>
    /// Current quest number (1 or 2).
    /// </summary>
    public int QuestNumber { get; set; } = 1;

    /// <summary>
    /// True if currently in Second Quest.
    /// </summary>
    public bool IsSecondQuest => QuestNumber == 2;

    /// <summary>
    /// Loads quest data for a specific quest number.
    /// </summary>
    public void LoadQuestData(int questNumber, QuestFile questFile)
    {
        if (questNumber == 1)
            _quest1Data = questFile;
        else if (questNumber == 2)
            _quest2Data = questFile;
    }

    /// <summary>
    /// Gets the active quest data based on QuestNumber.
    /// </summary>
    public QuestFile? GetActiveQuestData()
    {
        return QuestNumber == 2 ? _quest2Data : _quest1Data;
    }

    /// <summary>
    /// Gets the dungeon entry for the given dungeon number from the active quest data.
    /// Returns null if no data loaded or dungeon not found.
    /// </summary>
    public DungeonEntry? GetDungeonEntrance(int dungeonNum)
    {
        var questData = GetActiveQuestData();
        if (questData == null) return null;
        return Array.Find(questData.Dungeons, d => d.DungeonNumber == dungeonNum);
    }

    /// <summary>
    /// Gets the dungeon layout (rooms) for the given dungeon from the active quest.
    /// </summary>
    public RoomEntry[]? GetDungeonLayout(int dungeonNum)
    {
        return GetDungeonEntrance(dungeonNum)?.Rooms;
    }

    /// <summary>
    /// Triggers Second Quest. Resets relevant game state but marks Quest 2 active.
    /// Called when: (a) Ganon is defeated, or (b) name "ZELDA" entered at file select.
    /// </summary>
    public void TriggerSecondQuest()
    {
        QuestNumber = 2;
    }

    /// <summary>
    /// Checks if the player name triggers Second Quest.
    /// Entering "ZELDA" at the file select starts Quest 2 directly.
    /// </summary>
    public bool CheckNameTrigger(string playerName)
    {
        if (string.Equals(playerName, "ZELDA", StringComparison.OrdinalIgnoreCase))
        {
            TriggerSecondQuest();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Resets to Quest 1.
    /// </summary>
    public void Reset()
    {
        QuestNumber = 1;
    }
}
