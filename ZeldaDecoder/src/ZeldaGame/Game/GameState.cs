using ZeldaGame.Audio;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.Caves;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.HUD;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.Save;
using ZeldaGame.Game.Title;
using ZeldaGame.Game.Transitions;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game;

public enum GameMode
{
    TitleScreen,
    FileSelect,
    NameEntry,
    Loading,
    Playing,
    ScrollTransition,
    CascadeWipe,
    Paused,
    Dead,
    Inventory,
    InventoryTransition,
    GameOver
}

/// <summary>
/// Top-level game state machine. Dispatches Update/Render to mode-specific logic.
/// </summary>
public sealed class GameState
{
    public GameMode Mode { get; set; } = GameMode.TitleScreen;

    /// <summary>Player state (position, health, direction, animation).</summary>
    public PlayerState Player { get; set; } = new();

    /// <summary>Collision map for the current screen.</summary>
    public CollisionMap CollisionMap { get; set; } = new();

    /// <summary>Player sprite renderer.</summary>
    public PlayerRenderer PlayerRenderer { get; set; } = new();

    /// <summary>HUD renderer for top 56 pixels.</summary>
    public HudRenderer HudRenderer { get; set; } = new();

    /// <summary>Overworld map (16x8 grid of screens).</summary>
    public OverworldMap? OverworldMap { get; set; }

    /// <summary>Current screen data for rendering.</summary>
    public ScreenEntry? CurrentScreen { get; set; }

    /// <summary>Metatile definitions for tile resolution.</summary>
    public MetatileData? Metatiles { get; set; }

    /// <summary>Pre-computed tile lookup for rendering.</summary>
    public TileLookup? TileLookup { get; set; }

    /// <summary>Enemy manager for the current screen.</summary>
    public EnemyManager EnemyManager { get; set; } = new();

    /// <summary>Active scroll transition (non-null during ScrollTransition mode).</summary>
    public ScrollTransition? ActiveScrollTransition { get; set; }

    /// <summary>Active cascade wipe (non-null during CascadeWipe mode).</summary>
    public CascadeWipe? ActiveCascadeWipe { get; set; }

    /// <summary>Scene manager for overworld/dungeon/cave switching.</summary>
    public SceneManager? SceneManager { get; set; }

    /// <summary>Screen data before scroll transition (for rendering during scroll).</summary>
    public ScreenEntry? OldScreen { get; set; }

    /// <summary>Active inventory scroll transition.</summary>
    public InventoryTransition? ActiveInventoryTransition { get; set; }

    /// <summary>Inventory screen handler.</summary>
    public InventoryScreen InventoryScreen { get; set; } = new();

    /// <summary>Game over screen handler.</summary>
    public GameOverScreen? GameOverScreen { get; set; }

    /// <summary>Dungeon progression tracking (keys, doors, triforce).</summary>
    public DungeonProgression DungeonProgression { get; set; } = new();

    /// <summary>Second Quest manager.</summary>
    public SecondQuest SecondQuest { get; set; } = new();

    /// <summary>Cave renderer for cave interior scenes.</summary>
    public CaveRenderer CaveRenderer { get; set; } = new();

    /// <summary>Shop interaction handler.</summary>
    public ShopInteraction? ShopInteraction { get; set; }

    /// <summary>Item pickup manager for dropped/room items.</summary>
    public ItemPickup ItemPickup { get; set; } = new();

    /// <summary>Overworld secrets (bombable walls, burnable trees).</summary>
    public OverworldSecrets OverworldSecrets { get; set; } = new();

    /// <summary>Player name (for "ZELDA" Second Quest trigger).</summary>
    public string PlayerName { get; set; } = "";

    /// <summary>Title screen handler.</summary>
    public TitleScreen TitleScreenHandler { get; set; } = new();

    /// <summary>File select screen handler.</summary>
    public FileSelectScreen? FileSelectScreenHandler { get; set; }

    /// <summary>Name entry screen handler.</summary>
    public NameEntryScreen? NameEntryScreenHandler { get; set; }

    /// <summary>
    /// PPU nametable snapshot of the starting screen, exported by the emulator.
    /// When set, RenderPlaying uses RenderNametableScreen instead of the metatile path
    /// for pixel-accurate background rendering.
    /// </summary>
    public NametableScreen? NametableStartScreen { get; set; }

    /// <summary>
    /// All available nametable screens keyed by screen ID.
    /// Used to look up nametable data on screen transitions; screens not in this
    /// dictionary fall back to metatile rendering.
    /// </summary>
    public Dictionary<int, NametableScreen>? NametableScreens { get; set; }

    /// <summary>True when game data has finished loading (can transition from title to gameplay).</summary>
    public bool DataLoaded { get; set; }

    /// <summary>Palette index offset where sprite palettes begin (from GameDataLoader).</summary>
    public int SpritePaletteOffset { get; set; }

    /// <summary>Tile index offset where sprite tiles begin (background tiles occupy 0 to SpriteTileOffset-1).</summary>
    public int SpriteTileOffset { get; set; }

    /// <summary>Active save slot index (1-3) for save triggers.</summary>
    public int ActiveSaveSlot { get; set; }

    /// <summary>Master volume (0.0-1.0).</summary>
    public double MasterVolume { get; set; } = 1.0;

    /// <summary>Volume overlay display timer (frames remaining).</summary>
    private int _volumeOverlayTimer;

    /// <summary>Text to display in volume overlay.</summary>
    private string _volumeOverlayText = "";

    /// <summary>The last GameMode that had music set, to avoid redundant PlayTrack calls.</summary>
    private GameMode _lastMusicMode = (GameMode)(-1);

    /// <summary>Death animation frame counter.</summary>
    private int _deathAnimationFrame;

    /// <summary>Screen-to-cave lookup built from decoded cave data.</summary>
    private Dictionary<int, CaveFileEntry>? _cavesByScreen;

    // Screen edge detection constants (game area: 256x176)
    private const int GameAreaWidth = 256;
    private const int GameAreaHeight = 176;

    /// <summary>
    /// Update game logic based on current mode.
    /// </summary>
    public void Update(InputState input, double deltaMs)
    {
        // Handle mute/volume keys (non-NES keys, any mode)
        HandleAudioKeys();

        // Switch music track on mode change
        HandleMusicForMode();

        switch (Mode)
        {
            case GameMode.TitleScreen:
                UpdateTitleScreen(input);
                break;
            case GameMode.FileSelect:
                UpdateFileSelect(input);
                break;
            case GameMode.NameEntry:
                UpdateNameEntry(input);
                break;
            case GameMode.Loading:
                UpdateLoading(input, deltaMs);
                break;
            case GameMode.Playing:
                UpdatePlaying(input, deltaMs);
                break;
            case GameMode.ScrollTransition:
                UpdateScrollTransition(deltaMs);
                break;
            case GameMode.CascadeWipe:
                UpdateCascadeWipe(deltaMs);
                break;
            case GameMode.Paused:
                UpdatePaused(input);
                break;
            case GameMode.Dead:
                UpdateDead(input, deltaMs);
                break;
            case GameMode.Inventory:
                UpdateInventory(input);
                break;
            case GameMode.InventoryTransition:
                UpdateInventoryTransition(input, deltaMs);
                break;
            case GameMode.GameOver:
                UpdateGameOver(input);
                break;
        }
    }

    /// <summary>
    /// Render current mode to pixel buffer.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        switch (Mode)
        {
            case GameMode.TitleScreen:
                TitleScreenHandler.Render(buffer);
                break;
            case GameMode.FileSelect:
                FileSelectScreenHandler?.Render(buffer);
                break;
            case GameMode.NameEntry:
                NameEntryScreenHandler?.Render(buffer);
                break;
            case GameMode.Loading:
                RenderLoading(buffer);
                break;
            case GameMode.Playing:
                RenderPlaying(buffer);
                break;
            case GameMode.ScrollTransition:
                RenderScrollTransition(buffer);
                break;
            case GameMode.CascadeWipe:
                RenderCascadeWipe(buffer);
                break;
            case GameMode.Paused:
                RenderPaused(buffer);
                break;
            case GameMode.Dead:
                RenderDead(buffer);
                break;
            case GameMode.Inventory:
                RenderInventory(buffer);
                break;
            case GameMode.InventoryTransition:
                RenderInventoryTransition(buffer);
                break;
            case GameMode.GameOver:
                RenderGameOver(buffer);
                break;
        }

        // Volume/mute overlay on top of everything
        RenderVolumeOverlay(buffer);
    }

    // --- Mode-specific update methods ---

    private void UpdateTitleScreen(InputState input)
    {
        var result = TitleScreenHandler.Update(input);
        if (result == GameMode.FileSelect)
        {
            // Initialize file select with SaveManager
            if (SaveManager.Instance != null)
            {
                FileSelectScreenHandler = new FileSelectScreen(SaveManager.Instance);
                FileSelectScreenHandler.Enter();
            }
            Mode = GameMode.FileSelect;
        }
    }

    private void UpdateFileSelect(InputState input)
    {
        if (FileSelectScreenHandler == null) return;

        var result = FileSelectScreenHandler.Update(input);

        switch (result)
        {
            case GameMode.Playing:
                // Start game with selected save data
                ActiveSaveSlot = FileSelectScreenHandler.CursorIndex + 1;
                var saveData = FileSelectScreenHandler.SelectedSaveData;
                if (saveData != null)
                {
                    PlayerName = saveData.PlayerName;
                    Player.MaxHP = saveData.MaxHP;
                    Player.HP = 6; // NES: reset HP to 3 hearts on load (not MaxHP)
                    Player.RetryCount = saveData.DeathCount;
                    SaveManager.ApplyToInventory(saveData, Player.Inventory);
                    if (SecondQuest.CheckNameTrigger(saveData.PlayerName))
                    {
                        SecondQuest.QuestNumber = saveData.QuestNumber;
                    }
                }
                // Reset position/rupees/keys/bombs (NES continue behavior)
                Player.X = 120;
                Player.Y = 136;
                Player.Inventory.RupeeCount = 0;
                Player.Inventory.ResetKeys();
                Player.Inventory.BombCount = 8;
                // Transition through Loading if data not yet loaded
                Mode = DataLoaded ? GameMode.Playing : GameMode.Loading;
                break;

            case GameMode.NameEntry:
                NameEntryScreenHandler = new NameEntryScreen(FileSelectScreenHandler.SelectedSlotForEntry);
                Mode = GameMode.NameEntry;
                break;

            case GameMode.TitleScreen:
                TitleScreenHandler = new TitleScreen();
                Mode = GameMode.TitleScreen;
                break;
        }
    }

    private void UpdateNameEntry(InputState input)
    {
        if (NameEntryScreenHandler == null) return;

        var result = NameEntryScreenHandler.Update(input);

        if (result == GameMode.Playing)
        {
            // Create new save data with entered name
            var name = NameEntryScreenHandler.CurrentName;
            PlayerName = name;

            var newSave = new SaveData
            {
                PlayerName = name,
                QuestNumber = NameEntryScreenHandler.IsSecondQuestTriggered ? 2 : 1
            };

            // Set active save slot and save immediately (so slot shows up next time)
            ActiveSaveSlot = NameEntryScreenHandler.SelectedSaveSlot;
            SaveManager.Instance?.SaveSlot(ActiveSaveSlot, newSave);

            // Check for Second Quest trigger
            if (NameEntryScreenHandler.IsSecondQuestTriggered)
            {
                SecondQuest.TriggerSecondQuest();
            }

            // Reset player state for new game (3 hearts, default inventory)
            Player = new PlayerState();

            // Transition through Loading if data not yet loaded
            Mode = DataLoaded ? GameMode.Playing : GameMode.Loading;
        }
    }

    private void UpdateLoading(InputState input, double deltaMs)
    {
        if (DataLoaded)
        {
            Mode = GameMode.Playing;
        }
    }

    private void UpdatePlaying(InputState input, double deltaMs)
    {
        // Check Start button for inventory
        if (input.IsButtonDown(NesButton.Start))
        {
            ActiveInventoryTransition = new InventoryTransition(InventoryTransitionDirection.Opening);
            Mode = GameMode.InventoryTransition;
            return;
        }

        // Update player movement and collision
        PlayerController.Update(Player, input, CollisionMap);

        // Update sword combat (check hits against enemies)
        PlayerCombat.Update(Player, input, EnemyManager.Enemies);

        // Check enemy contact damage
        EnemyContactDamage.CheckContactDamage(Player, EnemyManager.Enemies, CollisionMap);

        // Update enemy AI and movement
        EnemyManager.UpdateAll(Player, CollisionMap);

        // Remove dead enemies and trigger drops
        EnemyManager.CleanupDead();

        // Update enemy visual timers
        EnemyRenderer.UpdateTimers(EnemyManager.Enemies);

        // Check player death
        if (Player.HP <= 0)
        {
            Mode = GameMode.Dead;
            _deathAnimationFrame = 0;
            return;
        }

        // Low-health beep: play when HP <= 2 (1 heart or less)
        if (Player.HP > 0 && Player.HP <= 2)
        {
            var audio = AudioManager.Instance;
            if (audio != null && !audio.IsSfxPlaying(SfxId.LowHealthBeep))
            {
                audio.PlaySfx(SfxId.LowHealthBeep);
            }
        }

        // Detect screen edge transitions (overworld or dungeon room)
        if (SceneManager?.CurrentScene == SceneType.Dungeon)
            DetectDungeonRoomEdge();
        else
            DetectScreenEdge();

        // Detect cave/dungeon entry via collision type
        DetectCaveEntry();
    }

    private void UpdateScrollTransition(double deltaMs)
    {
        if (ActiveScrollTransition == null) return;

        ActiveScrollTransition.Update();

        if (ActiveScrollTransition.IsComplete)
        {
            if (SceneManager?.CurrentScene == SceneType.Dungeon && SceneManager.ActiveDungeon != null)
            {
                // Dungeon room-to-room transition completion
                SceneManager.ActiveDungeon.MoveToRoom(ActiveScrollTransition.Direction);
                var newRoom = SceneManager.ActiveDungeon.GetCurrentRoom();
                if (newRoom != null && Metatiles != null)
                {
                    CollisionMap = CollisionMapBuilder.BuildFromRoom(newRoom, Metatiles);
                }
            }
            else
            {
                // Overworld screen transition completion
                int newRow = ActiveScrollTransition.NewRow;
                int newCol = ActiveScrollTransition.NewCol;

                if (SceneManager != null)
                {
                    if (SceneManager.CurrentScene == SceneType.Overworld && SceneManager.Overworld != null)
                    {
                        SceneManager.Overworld.MoveToScreen(newRow, newCol);
                        CurrentScreen = SceneManager.Overworld.GetCurrentScreen();
                        if (CurrentScreen != null && Metatiles != null)
                        {
                            CollisionMap = CollisionMapBuilder.BuildFromScreen(CurrentScreen, Metatiles);
                        }
                    }
                }
                else if (OverworldMap != null)
                {
                    OverworldMap.MoveToScreen(newRow, newCol);
                    CurrentScreen = OverworldMap.GetCurrentScreen();
                    if (CurrentScreen != null && Metatiles != null)
                    {
                        CollisionMap = CollisionMapBuilder.BuildFromScreen(CurrentScreen, Metatiles);
                    }
                }
            }

            // Reposition player to opposite edge
            RepositionPlayerAfterScroll(ActiveScrollTransition.Direction);

            // Update nametable data for the new screen (or clear to fall back to metatile rendering)
            int newScreenId = CalculateCurrentScreenId();
            if (NametableScreens != null && NametableScreens.TryGetValue(newScreenId, out var nametable))
                NametableStartScreen = nametable;
            else
                NametableStartScreen = null; // Fall back to metatile rendering

            // Spawn enemies for the new screen/room
            EnemyManager.LoadForScreen(newScreenId);

            // Clean up transition
            OldScreen = null;
            ActiveScrollTransition = null;
            Mode = GameMode.Playing;
        }
    }

    private void UpdateCascadeWipe(double deltaMs)
    {
        if (ActiveCascadeWipe == null) return;

        ActiveCascadeWipe.Update();

        if (ActiveCascadeWipe.IsComplete)
        {
            // Rebuild collision map for the new scene
            if (SceneManager?.CurrentScene == SceneType.Dungeon && SceneManager.ActiveDungeon != null && Metatiles != null)
            {
                var room = SceneManager.ActiveDungeon.GetCurrentRoom();
                if (room != null)
                {
                    CollisionMap = CollisionMapBuilder.BuildFromRoom(room, Metatiles);
                }
            }

            // Spawn enemies for the new screen/room
            EnemyManager.LoadForScreen(CalculateCurrentScreenId());

            ActiveCascadeWipe = null;
            Mode = GameMode.Playing;
        }
    }

    private void UpdatePaused(InputState input)
    {
        // Placeholder: pause menu
    }

    private void UpdateDead(InputState input, double deltaMs)
    {
        _deathAnimationFrame++;

        // Death animation: ~60 frames of spinning, then transition to GameOver
        if (_deathAnimationFrame >= 60)
        {
            GameOverScreen = new GameOverScreen();
            Mode = GameMode.GameOver;
        }
    }

    private void UpdateInventory(InputState input)
    {
        // Start button closes inventory
        if (input.IsButtonDown(NesButton.Start))
        {
            ActiveInventoryTransition = new InventoryTransition(InventoryTransitionDirection.Closing);
            Mode = GameMode.InventoryTransition;
            return;
        }

        // Select button = Save & Quit (return to title screen)
        if (input.IsButtonDown(NesButton.Select))
        {
            SaveCurrentProgress();
            AudioManager.Instance?.PlayTrack(MusicTrackId.Title);
            Mode = GameMode.TitleScreen;
            TitleScreenHandler = new TitleScreen();
            ActiveInventoryTransition = null;
            return;
        }

        InventoryScreen.Update(input, Player);
    }

    private void UpdateInventoryTransition(InputState input, double deltaMs)
    {
        if (ActiveInventoryTransition == null) return;

        ActiveInventoryTransition.Update();

        if (ActiveInventoryTransition.IsComplete)
        {
            if (ActiveInventoryTransition.Direction == InventoryTransitionDirection.Opening)
            {
                Mode = GameMode.Inventory;
            }
            else
            {
                Mode = GameMode.Playing;
            }
            ActiveInventoryTransition = null;
        }
    }

    private void UpdateGameOver(InputState input)
    {
        if (GameOverScreen == null) return;
        GameOverScreen.Update(input);

        if (GameOverScreen.ContinueSelected)
        {
            HandleContinue();
        }
        else if (GameOverScreen.SaveSelected)
        {
            // Save progress, then return to title screen
            Player.RetryCount++;
            SaveCurrentProgress();
            Mode = GameMode.TitleScreen;
            TitleScreenHandler = new TitleScreen();
            GameOverScreen = null;
            _deathAnimationFrame = 0;
        }
    }

    // --- Mode-specific render methods ---

    private void RenderLoading(PixelBuffer buffer)
    {
        // Render a dark green screen as loading indicator
        buffer.Clear(0x00, 0x30, 0x00, 0xFF);
    }

    private void RenderPlaying(PixelBuffer buffer)
    {
        // 1. Clear buffer
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        // 2. Render scene — prefer emulator nametable data (pixel-accurate) over metatile system
        if (NametableStartScreen != null && TileLookup != null)
            ScreenRenderer.RenderNametableScreen(buffer, NametableStartScreen, TileLookup);
        else if (SceneManager != null && Metatiles != null && TileLookup != null)
            SceneManager.RenderCurrentScene(buffer, Metatiles, TileLookup);
        else if (CurrentScreen != null && Metatiles != null && TileLookup != null)
            ScreenRenderer.RenderScreen(buffer, CurrentScreen, Metatiles, TileLookup);

        // 3. Render enemies between background and player (use TileLookup when available)
        if (TileLookup != null)
            EnemyRenderer.RenderWithTileLookup(buffer, EnemyManager.Enemies, TileLookup, SpritePaletteOffset, SpriteTileOffset);
        else
            EnemyRenderer.Render(buffer, EnemyManager.Enemies);

        // 4. Render player sprite on top of enemies (use TileLookup when available)
        if (TileLookup != null)
            PlayerRenderer.RenderWithTileLookup(buffer, Player, TileLookup, SpritePaletteOffset, SpriteTileOffset);
        else
            PlayerRenderer.Render(buffer, Player);

        // 5. Render HUD in top 56 pixels — skip when nametable provides the HUD
        if (NametableStartScreen == null)
        {
            int screenRow = SceneManager?.Overworld?.CurrentRow ?? OverworldMap?.CurrentRow ?? 7;
            int screenCol = SceneManager?.Overworld?.CurrentCol ?? OverworldMap?.CurrentCol ?? 7;
            int currentDungeon = SceneManager?.ActiveDungeon != null ? SceneManager.ActiveDungeon.DungeonNumber : 0;
            HudRenderer.Render(buffer, Player, screenRow, screenCol, currentDungeon);
        }
        else
        {
            // Nametable HUD is static — overlay the minimap position dot dynamically.
            // Minimap: 16x8 grid at pixel (16,8), each cell 4x4 pixels.
            int mapRow = SceneManager?.Overworld?.CurrentRow ?? OverworldMap?.CurrentRow ?? 7;
            int mapCol = SceneManager?.Overworld?.CurrentCol ?? OverworldMap?.CurrentCol ?? 7;
            int dotX = HudRenderer.MinimapStartX + mapCol * 4;
            int dotY = HudRenderer.MinimapStartY + mapRow * 4;
            for (int py = dotY; py < dotY + 4 && py < HudRenderer.HudHeight; py++)
                for (int px = dotX; px < dotX + 4 && px < PixelBuffer.Width; px++)
                    buffer.SetPixel(px, py, 0x43, 0xF6, 0x11, 0xFF); // Bright green
        }
    }

    private void RenderScrollTransition(PixelBuffer buffer)
    {
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        if (ActiveScrollTransition != null && Metatiles != null && TileLookup != null)
        {
            ActiveScrollTransition.Render(buffer, OldScreen, CurrentScreen, Metatiles, TileLookup);
        }

        // HUD stays on top during scroll
        {
            int sRow = SceneManager?.Overworld?.CurrentRow ?? OverworldMap?.CurrentRow ?? 7;
            int sCol = SceneManager?.Overworld?.CurrentCol ?? OverworldMap?.CurrentCol ?? 7;
            int sDungeon = SceneManager?.ActiveDungeon != null ? SceneManager.ActiveDungeon.DungeonNumber : 0;
            HudRenderer.Render(buffer, Player, sRow, sCol, sDungeon);
        }
    }

    private void RenderCascadeWipe(PixelBuffer buffer)
    {
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        // Render the current scene behind the wipe
        if (SceneManager != null && Metatiles != null && TileLookup != null)
            SceneManager.RenderCurrentScene(buffer, Metatiles, TileLookup);
        else if (CurrentScreen != null && Metatiles != null && TileLookup != null)
            ScreenRenderer.RenderScreen(buffer, CurrentScreen, Metatiles, TileLookup);

        // Overlay the cascade wipe effect
        ActiveCascadeWipe?.Render(buffer);

        // HUD stays on top
        {
            int wRow = SceneManager?.Overworld?.CurrentRow ?? OverworldMap?.CurrentRow ?? 7;
            int wCol = SceneManager?.Overworld?.CurrentCol ?? OverworldMap?.CurrentCol ?? 7;
            int wDungeon = SceneManager?.ActiveDungeon != null ? SceneManager.ActiveDungeon.DungeonNumber : 0;
            HudRenderer.Render(buffer, Player, wRow, wCol, wDungeon);
        }
    }

    private void RenderPaused(PixelBuffer buffer)
    {
        // Placeholder
        buffer.Clear(0x10, 0x10, 0x10, 0xFF);
    }

    private void RenderDead(PixelBuffer buffer)
    {
        // Death animation: flash red, spin player sprite
        byte redIntensity = (byte)(0x40 + Math.Min(0xBF, _deathAnimationFrame * 3));
        buffer.Clear(redIntensity, 0x00, 0x00, 0xFF);
    }

    private void RenderInventory(PixelBuffer buffer)
    {
        InventoryScreen.Render(buffer, Player);
    }

    private void RenderInventoryTransition(PixelBuffer buffer)
    {
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);
        // During transition, both game and inventory are partially visible
        // based on scroll offset. Full rendering would composite both;
        // for now render inventory when opening or game when closing.
        if (ActiveInventoryTransition != null)
        {
            if (ActiveInventoryTransition.Direction == InventoryTransitionDirection.Opening)
            {
                InventoryScreen.Render(buffer, Player);
            }
            else
            {
                RenderPlaying(buffer);
            }
        }
    }

    private void RenderGameOver(PixelBuffer buffer)
    {
        GameOverScreen?.Render(buffer);
    }

    /// <summary>
    /// Handles the Continue selection from game over screen.
    /// Saves progress (with death count increment), resets HP to 6 (3 hearts),
    /// resets position/rupees/keys/bombs, respawns at correct location.
    /// </summary>
    private void HandleContinue()
    {
        // 1. Increment retry/death count
        Player.RetryCount++;

        // 2. Save progress before resetting (NES-faithful: save on continue)
        SaveCurrentProgress();

        // 3. Reset HP to 3 hearts (6 half-hearts) -- locked decision, NOT MaxHP
        Player.HP = 6;

        // 4. MaxHP preserved (heart containers kept)
        // 5. Inventory preserved (items kept), but reset consumables per NES behavior
        Player.Inventory.RupeeCount = 0;
        Player.Inventory.ResetKeys();
        Player.Inventory.BombCount = 8; // Reset to starting bomb count

        // 6. Respawn location
        if (Player.DiedInDungeon && SceneManager != null)
        {
            // Respawn at dungeon entrance room
            SceneManager.EnterDungeon(Player.CurrentDungeonNumber);
        }
        else
        {
            // Respawn at starting screen (row 7, col 7 = screen 119)
            Player.X = 120;
            Player.Y = 85;  // Center of starting screen
            if (SceneManager != null)
            {
                SceneManager.ExitToOverworld(7, 7);
            }
        }

        // 7. Return to playing
        _deathAnimationFrame = 0;
        GameOverScreen = null;
        Mode = GameMode.Playing;
    }

    /// <summary>
    /// Saves current game progress to the active save slot.
    /// Called from continue, save-quit, and game over save.
    /// </summary>
    private void SaveCurrentProgress()
    {
        if (SaveManager.Instance == null || ActiveSaveSlot <= 0) return;

        var saveData = SaveManager.Instance.LoadSlot(ActiveSaveSlot) ?? new SaveData();
        saveData.PlayerName = PlayerName;
        saveData.MaxHP = Player.MaxHP;
        saveData.DeathCount = Player.RetryCount;
        saveData.QuestNumber = SecondQuest.QuestNumber;
        SaveManager.PopulateFromInventory(saveData, Player.Inventory);
        SaveManager.Instance.SaveSlot(ActiveSaveSlot, saveData);
    }

    /// <summary>
    /// Detects if the player has reached a screen edge, triggering a scroll transition.
    /// </summary>
    private void DetectScreenEdge()
    {
        TransitionDirection? direction = null;

        if (Player.X <= 0 && Player.Facing == Direction.Left)
            direction = TransitionDirection.Left;
        else if (Player.X >= GameAreaWidth - 16 && Player.Facing == Direction.Right)
            direction = TransitionDirection.Right;
        else if (Player.Y <= 0 && Player.Facing == Direction.Up)
            direction = TransitionDirection.Up;
        else if (Player.Y >= GameAreaHeight - 16 && Player.Facing == Direction.Down)
            direction = TransitionDirection.Down;

        if (direction == null) return;

        // Check if adjacent screen exists
        var map = SceneManager?.Overworld ?? OverworldMap;
        if (map == null) return;

        var adjacent = map.GetAdjacentScreen(direction.Value);
        if (adjacent == null) return;

        // Start scroll transition
        int oldRow = map.CurrentRow;
        int oldCol = map.CurrentCol;
        int newRow = adjacent.Row;
        int newCol = adjacent.Col;

        OldScreen = CurrentScreen;
        CurrentScreen = adjacent;

        ActiveScrollTransition = new ScrollTransition(direction.Value, oldRow, oldCol, newRow, newCol);
        Mode = GameMode.ScrollTransition;

        // Freeze player during transition
        Player.IsMoving = false;
    }

    /// <summary>
    /// Test helper: invokes DetectDungeonRoomEdge for unit testing.
    /// </summary>
    public void InvokeDetectDungeonRoomEdge() => DetectDungeonRoomEdge();

    /// <summary>
    /// Detects if the player has reached a dungeon room edge, triggering a scroll transition
    /// to the adjacent room. Dungeon rooms have 32px borders; player must pass through
    /// door openings in the border to reach the actual screen edge.
    /// </summary>
    private void DetectDungeonRoomEdge()
    {
        if (SceneManager?.ActiveDungeon == null) return;

        TransitionDirection? direction = null;

        if (Player.X <= 0 && Player.Facing == Direction.Left)
            direction = TransitionDirection.Left;
        else if (Player.X >= GameAreaWidth - 16 && Player.Facing == Direction.Right)
            direction = TransitionDirection.Right;
        else if (Player.Y <= 0 && Player.Facing == Direction.Up)
            direction = TransitionDirection.Up;
        else if (Player.Y >= GameAreaHeight - 16 && Player.Facing == Direction.Down)
            direction = TransitionDirection.Down;

        if (direction == null) return;

        // Check if adjacent room exists (door state checked by DungeonMap.GetAdjacentRoom)
        var adjacent = SceneManager.ActiveDungeon.GetAdjacentRoom(direction.Value);
        if (adjacent == null) return;

        // Check door state -- locked/shutter doors block transition
        var currentRoom = SceneManager.ActiveDungeon.GetCurrentRoom();
        if (currentRoom?.DoorStates != null)
        {
            string doorState = direction.Value switch
            {
                TransitionDirection.Up => currentRoom.DoorStates.North,
                TransitionDirection.Down => currentRoom.DoorStates.South,
                TransitionDirection.Left => currentRoom.DoorStates.West,
                TransitionDirection.Right => currentRoom.DoorStates.East,
                _ => "Wall"
            };

            // Only Open and Bombed doors allow passage
            if (doorState != "Open" && doorState != "Bombed") return;
        }

        // Start scroll transition for dungeon room-to-room movement
        // Row/Col not used for dungeon transitions but needed by ScrollTransition constructor
        ActiveScrollTransition = new ScrollTransition(direction.Value, 0, 0, 0, 0);
        Mode = GameMode.ScrollTransition;
        Player.IsMoving = false;
    }

    /// <summary>
    /// Sets cave data from decoded caves.json, building screen-to-cave lookup.
    /// </summary>
    public void SetCaveData(CaveFileEntry[] caves)
    {
        _cavesByScreen = new Dictionary<int, CaveFileEntry>();
        foreach (var cave in caves)
        {
            // Use first cave entry per screen (avoid duplicates)
            _cavesByScreen.TryAdd(cave.ScreenId, cave);
        }
    }

    /// <summary>
    /// Looks up cave data for a given overworld screen ID.
    /// Returns null if no cave is mapped to this screen.
    /// </summary>
    public CaveFileEntry? LookupCaveForScreen(int screenId)
    {
        if (_cavesByScreen == null)
            return null;
        _cavesByScreen.TryGetValue(screenId, out var entry);
        return entry;
    }

    /// <summary>
    /// Test helper: invokes DetectCaveEntry for unit testing.
    /// </summary>
    public void InvokeDetectCaveEntry() => DetectCaveEntry();

    /// <summary>
    /// Detects if the player is standing on a cave/stairs collision tile.
    /// Triggers cascade wipe for cave/dungeon entry.
    /// Uses data-driven cave lookup instead of hardcoded IDs.
    /// </summary>
    private void DetectCaveEntry()
    {
        // Get collision type at player center
        int centerX = Player.X + 8;
        int centerY = Player.Y + 8;
        int gridX = centerX / CollisionMap.MetatileSize;
        int gridY = centerY / CollisionMap.MetatileSize;

        if (gridX < 0 || gridX >= CollisionMap.GridWidth || gridY < 0 || gridY >= CollisionMap.GridHeight)
            return;

        var tileType = CollisionMap[gridX, gridY];

        if ((tileType == CollisionType.Cave || tileType == CollisionType.Stairs) && Player.Facing == Direction.Up)
        {
            // Look up cave data for the current screen
            var map = SceneManager?.Overworld ?? OverworldMap;
            int screenId = (map?.CurrentRow ?? 0) * 16 + (map?.CurrentCol ?? 0);
            var caveEntry = LookupCaveForScreen(screenId);

            if (caveEntry == null)
            {
                // No cave data for this screen -- skip (defensive)
                System.Console.Error.WriteLine($"DetectCaveEntry: No cave data for screen {screenId}");
                return;
            }

            // SFX: stairs/cave entry
            AudioManager.Instance?.PlaySfx(SfxId.Stairs);

            // Start cascade wipe for cave/dungeon entry
            ActiveCascadeWipe = new CascadeWipe();
            ActiveCascadeWipe.OnWipeOutComplete = () =>
            {
                // Load target scene when wipe out completes
                if (SceneManager != null)
                {
                    if (caveEntry.CaveType == "DungeonEntrance")
                    {
                        int dungeonNum = caveEntry.GetDungeonNumber();
                        SceneManager.EnterDungeon(dungeonNum > 0 ? dungeonNum : 1);
                    }
                    else
                    {
                        SceneManager.EnterCave(caveEntry.CaveId);
                    }
                }
            };

            Mode = GameMode.CascadeWipe;
            Player.IsMoving = false;
        }
    }

    // --- Audio integration ---

    /// <summary>
    /// Handles mute toggle (M key) and volume +/- keys.
    /// Key codes: M=77, =/+=187 or numpad+=107, -=189 or numpad-=109
    /// </summary>
    private void HandleAudioKeys()
    {
        var im = InputManager.Instance;
        var audio = AudioManager.Instance;
        if (audio == null) return;

        // M key toggles mute
        if (im.ConsumeKeyPress(77))
        {
            audio.SetMuted(!audio.IsMuted);
            ShowVolumeOverlay(audio.IsMuted ? "MUTED" : $"VOL {(int)(MasterVolume * 100)}%");
        }

        // + key (= key 187, numpad + 107) increases volume
        if (im.ConsumeKeyPress(187) || im.ConsumeKeyPress(107))
        {
            MasterVolume = Math.Min(1.0, MasterVolume + 0.1);
            audio.SetMusicVolume(MasterVolume);
            audio.SetSfxVolume(MasterVolume);
            ShowVolumeOverlay($"VOL {(int)(MasterVolume * 100)}%");
        }

        // - key (189, numpad - 109) decreases volume
        if (im.ConsumeKeyPress(189) || im.ConsumeKeyPress(109))
        {
            MasterVolume = Math.Max(0.0, MasterVolume - 0.1);
            audio.SetMusicVolume(MasterVolume);
            audio.SetSfxVolume(MasterVolume);
            ShowVolumeOverlay($"VOL {(int)(MasterVolume * 100)}%");
        }
    }

    private void ShowVolumeOverlay(string text)
    {
        _volumeOverlayText = text;
        _volumeOverlayTimer = 60; // Show for 1 second
    }

    /// <summary>
    /// Switches music track based on current game mode. Only triggers on mode change.
    /// </summary>
    private void HandleMusicForMode()
    {
        if (Mode == _lastMusicMode) return;
        _lastMusicMode = Mode;

        var audio = AudioManager.Instance;
        if (audio == null) return;

        switch (Mode)
        {
            case GameMode.TitleScreen:
                audio.PlayTrack(MusicTrackId.Title);
                break;
            case GameMode.Playing:
                // Music depends on scene type
                if (SceneManager != null)
                {
                    switch (SceneManager.CurrentScene)
                    {
                        case SceneType.Overworld:
                            audio.PlayTrack(MusicTrackId.Overworld);
                            break;
                        case SceneType.Dungeon:
                            audio.PlayTrack(MusicTrackId.Dungeon);
                            break;
                        case SceneType.Cave:
                            audio.StopMusic();
                            break;
                    }
                }
                else
                {
                    audio.PlayTrack(MusicTrackId.Overworld);
                }
                break;
            case GameMode.Dead:
                audio.StopMusic();
                break;
            case GameMode.GameOver:
                audio.PlayTrack(MusicTrackId.GameOver);
                break;
            // Paused/Inventory: music continues (NES behavior)
        }
    }

    /// <summary>
    /// Renders the volume/mute overlay text when active (60 frames).
    /// Called at the end of Render() to overlay on top of everything.
    /// </summary>
    private void RenderVolumeOverlay(PixelBuffer buffer)
    {
        if (_volumeOverlayTimer <= 0) return;
        _volumeOverlayTimer--;

        // Render overlay text centered near top of screen
        int x = (256 - _volumeOverlayText.Length * 8) / 2;
        int y = 4;

        // Dark background for readability
        for (int py = y - 1; py < y + 8; py++)
            for (int px = x - 2; px < x + _volumeOverlayText.Length * 8 + 2 && px < 256; px++)
                if (px >= 0 && py >= 0 && py < PixelBuffer.Height)
                    buffer.SetPixel(px, py, 0x00, 0x00, 0x00, 0xFF);

        // White text using TitleScreen glyph system
        for (int i = 0; i < _volumeOverlayText.Length; i++)
        {
            var glyph = Title.TitleScreen.GetGlyph(_volumeOverlayText[i]);
            if (glyph == null) continue;
            for (int row = 0; row < 7; row++)
                for (int col = 0; col < 5; col++)
                    if (((glyph[row] >> (4 - col)) & 1) == 1)
                        buffer.SetPixel(x + i * 8 + col, y + row, 0xFF, 0xFF, 0xFF, 0xFF);
        }
    }

    /// <summary>
    /// Calculates the current screen ID for enemy spawning.
    /// Overworld: row*16+col. Dungeon: room position.
    /// </summary>
    public int CalculateCurrentScreenId()
    {
        if (SceneManager?.CurrentScene == SceneType.Dungeon && SceneManager.ActiveDungeon != null)
        {
            var room = SceneManager.ActiveDungeon.GetCurrentRoom();
            return room?.Position ?? 0;
        }
        var map = SceneManager?.Overworld ?? OverworldMap;
        return (map?.CurrentRow ?? 0) * 16 + (map?.CurrentCol ?? 0);
    }

    /// <summary>
    /// Repositions the player to the opposite edge after a scroll transition completes.
    /// </summary>
    private void RepositionPlayerAfterScroll(TransitionDirection direction)
    {
        switch (direction)
        {
            case TransitionDirection.Left:
                Player.X = GameAreaWidth - 17; // Near right edge
                break;
            case TransitionDirection.Right:
                Player.X = 1; // Near left edge
                break;
            case TransitionDirection.Up:
                Player.Y = GameAreaHeight - 17; // Near bottom edge
                break;
            case TransitionDirection.Down:
                Player.Y = 1; // Near top edge
                break;
        }
    }
}
