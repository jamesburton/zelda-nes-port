namespace ZeldaGame.Game.Save;

/// <summary>
/// Serializable save slot model containing all NES-faithful persistent fields.
/// Does NOT include position, rupees, keys, or bombs (NES-faithful behavior).
/// </summary>
public sealed class SaveData
{
    /// <summary>Save format version for future migration.</summary>
    public int Version { get; set; } = 1;

    /// <summary>Player name (up to 8 characters).</summary>
    public string PlayerName { get; set; } = "";

    /// <summary>Max HP in half-hearts (6 = 3 full hearts).</summary>
    public int MaxHP { get; set; } = 6;

    /// <summary>Number of times player has died.</summary>
    public int DeathCount { get; set; }

    /// <summary>Quest number (1 or 2).</summary>
    public int QuestNumber { get; set; } = 1;

    // --- Sword ---
    /// <summary>Sword level: 0=none, 1=wooden, 2=white, 3=magical.</summary>
    public int SwordLevel { get; set; }

    // --- B-button weapons ---
    public bool HasBoomerang { get; set; }
    public bool HasMagicalBoomerang { get; set; }
    public bool HasBow { get; set; }
    public bool HasSilverArrow { get; set; }
    public int MaxBombs { get; set; } = 8;
    public bool HasBlueCandle { get; set; }
    public bool HasRedCandle { get; set; }
    public bool HasWand { get; set; }
    public bool HasBook { get; set; }

    // --- Utility items ---
    public bool HasRaft { get; set; }
    public bool HasLadder { get; set; }
    public bool HasStepladder { get; set; }
    public bool HasRecorder { get; set; }
    public bool HasPowerBracelet { get; set; }

    // --- Defensive ---
    public bool HasBlueRing { get; set; }
    public bool HasRedRing { get; set; }
    public bool HasMagicShield { get; set; }

    // --- Other ---
    public bool HasMagicKey { get; set; }
    public bool HasLetter { get; set; }
    public bool HasFood { get; set; }

    // --- Dungeon progress ---
    /// <summary>Collected triforce pieces (dungeon numbers 1-8).</summary>
    public HashSet<int> TriforcePieces { get; set; } = new();

    /// <summary>Completed dungeons (dungeon numbers 1-9).</summary>
    public HashSet<int> CompletedDungeons { get; set; } = new();
}
