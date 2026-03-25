using ZeldaGame.Data;

namespace ZeldaGame.Game.World;

/// <summary>
/// Manages dungeon room graph with door connectivity.
/// Tracks current room and provides navigation between rooms.
/// </summary>
public sealed class DungeonMap
{
    private DungeonEntry? _dungeonData;
    private int _currentRoomIndex;

    /// <summary>Active dungeon number (1-9).</summary>
    public int DungeonNumber => _dungeonData?.DungeonNumber ?? 0;

    /// <summary>Current room index in the dungeon.</summary>
    public int CurrentRoomIndex
    {
        get => _currentRoomIndex;
        set => _currentRoomIndex = value;
    }

    /// <summary>
    /// Initializes the dungeon map from decoded dungeon data.
    /// </summary>
    public void Initialize(DungeonEntry dungeon)
    {
        _dungeonData = dungeon;
        _currentRoomIndex = 0;
    }

    /// <summary>
    /// Returns the current room data.
    /// </summary>
    public RoomEntry? GetCurrentRoom()
    {
        if (_dungeonData == null || _currentRoomIndex < 0 || _currentRoomIndex >= _dungeonData.Rooms.Length)
            return null;
        return _dungeonData.Rooms[_currentRoomIndex];
    }

    /// <summary>
    /// Returns the adjacent room in the given direction, or null if no door exists.
    /// </summary>
    public RoomEntry? GetAdjacentRoom(TransitionDirection direction)
    {
        var currentRoom = GetCurrentRoom();
        if (currentRoom?.DoorStates == null) return null;

        // Check if door exists in the requested direction
        string doorState = direction switch
        {
            TransitionDirection.Up => currentRoom.DoorStates.North,
            TransitionDirection.Down => currentRoom.DoorStates.South,
            TransitionDirection.Left => currentRoom.DoorStates.West,
            TransitionDirection.Right => currentRoom.DoorStates.East,
            _ => "Wall"
        };

        if (doorState == "Wall") return null;

        // Find the adjacent room by position offset
        // Dungeon rooms are arranged in an 8x8 grid; position encodes row*16+col
        int currentPos = currentRoom.Position;
        int adjacentPos = direction switch
        {
            TransitionDirection.Up => currentPos - 16,
            TransitionDirection.Down => currentPos + 16,
            TransitionDirection.Left => currentPos - 1,
            TransitionDirection.Right => currentPos + 1,
            _ => -1
        };

        if (adjacentPos < 0 || _dungeonData == null) return null;

        return Array.Find(_dungeonData.Rooms, r => r.Position == adjacentPos);
    }

    /// <summary>
    /// Moves to the adjacent room in the given direction.
    /// Returns true if movement occurred.
    /// </summary>
    public bool MoveToRoom(TransitionDirection direction)
    {
        var adjacent = GetAdjacentRoom(direction);
        if (adjacent == null || _dungeonData == null) return false;

        _currentRoomIndex = Array.IndexOf(_dungeonData.Rooms, adjacent);
        return _currentRoomIndex >= 0;
    }

    /// <summary>
    /// Returns the total number of rooms in this dungeon.
    /// </summary>
    public int RoomCount => _dungeonData?.Rooms.Length ?? 0;
}
