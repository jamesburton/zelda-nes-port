namespace ZeldaGame.Game.Items;

/// <summary>
/// Tracks all items the player has collected, their quantities, and which weapon
/// is equipped to the B-button. Provides ammo consumption and damage reduction.
/// </summary>
public sealed class Inventory
{
    // --- Sword ---
    /// <summary>Sword level: 0=none, 1=wooden, 2=white, 3=magical.</summary>
    public int SwordLevel { get; set; }

    // --- B-button weapons ---
    public bool HasBoomerang { get; set; }
    public bool HasMagicalBoomerang { get; set; }
    public bool HasBow { get; set; }
    public bool HasSilverArrow { get; set; }
    public int BombCount { get; set; }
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

    // --- Currency and keys ---
    public int RupeeCount { get; set; }
    public bool HasMagicKey { get; set; }
    private readonly Dictionary<int, int> _dungeonKeys = new();

    // --- Dungeon collectibles (per-dungeon) ---
    private readonly HashSet<int> _maps = new();
    private readonly HashSet<int> _compasses = new();
    private readonly HashSet<int> _triforcePieces = new();

    // --- Other ---
    public bool HasLetter { get; set; }
    public int PotionCount { get; set; } // 0=none, 1=blue, 2=red (red = 2 uses)
    public bool HasFood { get; set; }

    // --- B-button selection ---
    public ItemId EquippedBItem { get; set; } = ItemId.None;

    // --- Ammo consumption ---

    /// <summary>Consumes 1 rupee. Returns false if insufficient.</summary>
    public bool ConsumeRupee()
    {
        if (RupeeCount <= 0) return false;
        RupeeCount--;
        return true;
    }

    /// <summary>Consumes 1 bomb. Returns false if insufficient.</summary>
    public bool ConsumeBomb()
    {
        if (BombCount <= 0) return false;
        BombCount--;
        return true;
    }

    // --- Key management (per-dungeon) ---

    public void AddKey(int dungeonId)
    {
        if (!_dungeonKeys.ContainsKey(dungeonId))
            _dungeonKeys[dungeonId] = 0;
        _dungeonKeys[dungeonId]++;
    }

    public int GetKeyCount(int dungeonId)
    {
        return _dungeonKeys.TryGetValue(dungeonId, out var count) ? count : 0;
    }

    /// <summary>Consumes 1 key for dungeon. Magic key never consumed. Returns false if insufficient.</summary>
    public bool ConsumeKey(int dungeonId)
    {
        if (HasMagicKey) return true;
        if (GetKeyCount(dungeonId) <= 0) return false;
        _dungeonKeys[dungeonId]--;
        return true;
    }

    /// <summary>Resets all dungeon keys to 0 (NES continue behavior).</summary>
    public void ResetKeys()
    {
        _dungeonKeys.Clear();
    }

    // --- Dungeon collectibles ---

    public void AddMap(int dungeonId) => _maps.Add(dungeonId);
    public bool HasMap(int dungeonId) => _maps.Contains(dungeonId);

    public void AddCompass(int dungeonId) => _compasses.Add(dungeonId);
    public bool HasCompass(int dungeonId) => _compasses.Contains(dungeonId);

    public void AddTriforcePiece(int dungeonId) => _triforcePieces.Add(dungeonId);
    public bool HasTriforcePiece(int dungeonId) => _triforcePieces.Contains(dungeonId);
    public int TriforcePieceCount => _triforcePieces.Count;

    // --- Damage reduction ---

    /// <summary>
    /// Applies ring-based damage reduction. Blue ring halves, red ring quarters.
    /// Minimum 1 damage.
    /// </summary>
    public int ApplyDamageReduction(int rawDamage)
    {
        if (HasRedRing)
            return Math.Max(1, rawDamage / 4);
        if (HasBlueRing)
            return Math.Max(1, rawDamage / 2);
        return rawDamage;
    }
}
