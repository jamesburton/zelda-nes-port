using ZeldaGame.Game.Items;

namespace ZeldaGame.Game.World;

/// <summary>
/// Compass directions for dungeon door positioning.
/// Separate from Engine.Direction to avoid ambiguity (Up/Down vs North/South).
/// </summary>
public enum DungeonDirection
{
    North,
    South,
    East,
    West
}

/// <summary>
/// Manages per-dungeon progression state: door states, key usage, shutter doors,
/// triforce piece tracking, and dungeon access checks (item gates).
/// </summary>
public sealed class DungeonProgression
{
    /// <summary>
    /// Door states keyed by (dungeonNum, roomId, direction).
    /// Persists across room transitions for the duration of the game session.
    /// </summary>
    private readonly Dictionary<(int dungeon, int roomId, DungeonDirection door), DoorState> _doorStates = new();

    /// <summary>
    /// Initial enemy count at room entry for shutter door logic.
    /// Keyed by (dungeonNum, roomId).
    /// </summary>
    private readonly Dictionary<(int dungeon, int roomId), int> _roomEntryEnemyCount = new();

    /// <summary>
    /// Rooms where all enemies have been cleared (shutter doors stay open).
    /// </summary>
    private readonly HashSet<(int dungeon, int roomId)> _clearedRooms = new();

    /// <summary>
    /// Triforce pieces collected (one per dungeon 1-8).
    /// </summary>
    private readonly HashSet<int> _triforcePieces = new();

    /// <summary>
    /// Revealed secrets keyed by (dungeonNum, roomId, direction).
    /// Bombable walls and other one-time reveals.
    /// </summary>
    private readonly HashSet<(int dungeon, int roomId, DungeonDirection dir)> _revealedSecrets = new();

    // --- Door state management ---

    /// <summary>
    /// Gets the door state for a specific door in a room. Returns Wall if not set.
    /// </summary>
    public DoorState GetDoorState(int dungeonNum, int roomId, DungeonDirection direction)
    {
        return _doorStates.TryGetValue((dungeonNum, roomId, direction), out var state)
            ? state
            : DoorState.Wall;
    }

    /// <summary>
    /// Sets the door state for a specific door in a room.
    /// </summary>
    public void SetDoorState(int dungeonNum, int roomId, DungeonDirection direction, DoorState state)
    {
        _doorStates[(dungeonNum, roomId, direction)] = state;
    }

    // --- Key / Lock management ---

    /// <summary>
    /// Uses a key to unlock a locked door. Consumes a dungeon key from inventory
    /// (magic key is never consumed). Returns false if no keys available.
    /// </summary>
    public bool UseKey(int dungeonNum, int roomId, DungeonDirection door, Inventory inventory)
    {
        if (!inventory.ConsumeKey(dungeonNum))
            return false;

        _doorStates[(dungeonNum, roomId, door)] = DoorState.Open;
        return true;
    }

    // --- Shutter door management ---

    /// <summary>
    /// Called when entering a room. Records the initial enemy count for shutter door tracking.
    /// </summary>
    public void OnRoomEntry(int dungeonNum, int roomId, int enemyCount)
    {
        _roomEntryEnemyCount[(dungeonNum, roomId)] = enemyCount;
    }

    /// <summary>
    /// Checks if all enemies in a room are dead and opens any shutter doors.
    /// Returns true if shutter doors were opened.
    /// Splitting enemies do NOT increase required count (uses entry count, not current).
    /// </summary>
    public bool CheckShutterDoor(int dungeonNum, int roomId, int aliveEnemyCount)
    {
        // Must have had enemies at room entry to trigger shutter open
        if (!_roomEntryEnemyCount.TryGetValue((dungeonNum, roomId), out var entryCount) || entryCount == 0)
            return false;

        if (aliveEnemyCount > 0)
            return false;

        // Mark room as cleared
        _clearedRooms.Add((dungeonNum, roomId));

        // Open all shutter doors in this room
        bool opened = false;
        var shutterKeys = new List<(int, int, DungeonDirection)>();
        foreach (var kvp in _doorStates)
        {
            if (kvp.Key.dungeon == dungeonNum && kvp.Key.roomId == roomId && kvp.Value == DoorState.Shutter)
                shutterKeys.Add(kvp.Key);
        }

        foreach (var key in shutterKeys)
        {
            _doorStates[key] = DoorState.Open;
            opened = true;
        }

        return opened;
    }

    /// <summary>
    /// Checks if a room has been previously cleared of all enemies.
    /// </summary>
    public bool IsRoomCleared(int dungeonNum, int roomId) =>
        _clearedRooms.Contains((dungeonNum, roomId));

    // --- Triforce tracking ---

    /// <summary>
    /// Collects a triforce piece from the given dungeon (1-8).
    /// </summary>
    public void CollectTriforce(int dungeonNum)
    {
        if (dungeonNum >= 1 && dungeonNum <= 8)
            _triforcePieces.Add(dungeonNum);
    }

    /// <summary>
    /// Returns true if the triforce piece for the given dungeon has been collected.
    /// </summary>
    public bool HasTriforce(int dungeonNum) => _triforcePieces.Contains(dungeonNum);

    /// <summary>
    /// Returns true when all 8 triforce pieces (dungeons 1-8) have been collected.
    /// </summary>
    public bool AllTriforceCollected() => _triforcePieces.Count >= 8;

    // --- Bombable walls ---

    /// <summary>
    /// Reveals a bombable wall, opening the passage permanently.
    /// </summary>
    public void RevealBombableWall(int dungeonNum, int roomId, DungeonDirection direction)
    {
        _doorStates[(dungeonNum, roomId, direction)] = DoorState.Open;
        _revealedSecrets.Add((dungeonNum, roomId, direction));
    }

    /// <summary>
    /// Checks if a secret (bombable wall, etc.) has been revealed.
    /// </summary>
    public bool IsSecretRevealed(int dungeonNum, int roomId, DungeonDirection direction) =>
        _revealedSecrets.Contains((dungeonNum, roomId, direction));

    // --- Dungeon access / item gates ---

    /// <summary>
    /// Checks if the player can access a dungeon based on inventory items.
    /// Dungeons 1-4: always accessible.
    /// Dungeon 5: requires raft (cross water).
    /// Dungeon 6: requires ladder (bridge gaps).
    /// Dungeon 7: requires recorder (warp).
    /// Dungeon 8: requires power bracelet (push rocks).
    /// Dungeon 9: requires all 8 triforce pieces.
    /// </summary>
    public bool CheckDungeonAccess(int dungeonNum, Inventory inventory)
    {
        return dungeonNum switch
        {
            >= 1 and <= 4 => true,
            5 => inventory.HasRaft,
            6 => inventory.HasLadder,
            7 => inventory.HasRecorder,
            8 => inventory.HasPowerBracelet,
            9 => AllTriforceCollected(),
            _ => false
        };
    }

    /// <summary>
    /// Resets all progression state (used for Second Quest).
    /// </summary>
    public void Reset()
    {
        _doorStates.Clear();
        _roomEntryEnemyCount.Clear();
        _clearedRooms.Clear();
        _triforcePieces.Clear();
        _revealedSecrets.Clear();
    }
}
