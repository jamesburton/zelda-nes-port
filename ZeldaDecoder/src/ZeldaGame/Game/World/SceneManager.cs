using ZeldaGame.Audio;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.Transitions;

namespace ZeldaGame.Game.World;

/// <summary>
/// Scene types in the game.
/// </summary>
public enum SceneType
{
    Overworld,
    Dungeon,
    Cave
}

/// <summary>
/// Manages scene switching between overworld, dungeon, and cave scenes.
/// Handles transitions and provides current scene data for rendering/collision.
/// </summary>
public sealed class SceneManager
{
    public SceneType CurrentScene { get; private set; } = SceneType.Overworld;

    /// <summary>Reference to the overworld map.</summary>
    public OverworldMap? Overworld { get; set; }

    /// <summary>Active dungeon map (null when in overworld).</summary>
    public DungeonMap? ActiveDungeon { get; private set; }

    /// <summary>Quest data for loading dungeons.</summary>
    public QuestFile? QuestData { get; set; }

    /// <summary>Second Quest manager for quest-appropriate data selection.</summary>
    public SecondQuest? SecondQuest { get; set; }

    /// <summary>Currently active cave ID (when in cave scene).</summary>
    public int ActiveCaveId { get; private set; }

    /// <summary>Return position on overworld when exiting cave/dungeon.</summary>
    public int ReturnRow { get; private set; }
    public int ReturnCol { get; private set; }

    /// <summary>
    /// Enters a cave scene. Stores return position for exit.
    /// </summary>
    public void EnterCave(int caveId)
    {
        if (Overworld != null)
        {
            ReturnRow = Overworld.CurrentRow;
            ReturnCol = Overworld.CurrentCol;
        }
        ActiveCaveId = caveId;
        CurrentScene = SceneType.Cave;
        // Caves are silent in NES Zelda
        AudioManager.Instance?.StopMusic();
    }

    /// <summary>
    /// Enters a dungeon scene. Loads dungeon data and sets initial room.
    /// </summary>
    public void EnterDungeon(int dungeonNumber)
    {
        if (Overworld != null)
        {
            ReturnRow = Overworld.CurrentRow;
            ReturnCol = Overworld.CurrentCol;
        }

        var dungeon = new DungeonMap();

        // Use SecondQuest for quest-appropriate dungeon data, fallback to QuestData
        DungeonEntry? dungeonEntry = null;
        if (SecondQuest != null)
        {
            dungeonEntry = SecondQuest.GetDungeonEntrance(dungeonNumber);
        }
        else if (QuestData != null)
        {
            dungeonEntry = Array.Find(QuestData.Dungeons, d => d.DungeonNumber == dungeonNumber);
        }

        if (dungeonEntry != null)
        {
            dungeon.Initialize(dungeonEntry);
        }

        ActiveDungeon = dungeon;
        CurrentScene = SceneType.Dungeon;
        AudioManager.Instance?.PlayTrack(MusicTrackId.Dungeon);
    }

    /// <summary>
    /// Exits to overworld from cave or dungeon.
    /// </summary>
    public void ExitToOverworld(int screenRow, int screenCol)
    {
        ActiveDungeon = null;
        CurrentScene = SceneType.Overworld;
        Overworld?.MoveToScreen(screenRow, screenCol);
        AudioManager.Instance?.PlayTrack(MusicTrackId.Overworld);
    }

    /// <summary>
    /// Exits to the stored return position on the overworld.
    /// </summary>
    public void ExitToOverworld()
    {
        ExitToOverworld(ReturnRow, ReturnCol);
    }

    /// <summary>
    /// Gets the collision map for the current scene.
    /// </summary>
    public CollisionMap GetCurrentCollisionMap(MetatileData metatiles)
    {
        switch (CurrentScene)
        {
            case SceneType.Overworld:
                var screen = Overworld?.GetCurrentScreen();
                if (screen != null)
                    return CollisionMapBuilder.BuildFromScreen(screen, metatiles);
                break;

            case SceneType.Dungeon:
                if (ActiveDungeon != null)
                {
                    var room = ActiveDungeon.GetCurrentRoom();
                    if (room != null)
                        return CollisionMapBuilder.BuildFromRoom(room, metatiles);
                }
                break;
        }

        return new CollisionMap();
    }

    /// <summary>
    /// Renders the current scene to the pixel buffer.
    /// </summary>
    public void RenderCurrentScene(PixelBuffer buffer, MetatileData metatiles, TileLookup tileLookup)
    {
        switch (CurrentScene)
        {
            case SceneType.Overworld:
                var screen = Overworld?.GetCurrentScreen();
                if (screen != null)
                    ScreenRenderer.RenderScreen(buffer, screen, metatiles, tileLookup);
                break;

            case SceneType.Dungeon:
                if (ActiveDungeon != null)
                    RoomRenderer.RenderRoom(buffer, ActiveDungeon.GetCurrentRoom(), metatiles, tileLookup);
                break;

            case SceneType.Cave:
                // Cave rendering - simplified single room
                break;
        }
    }
}
