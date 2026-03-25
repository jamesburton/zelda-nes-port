using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game;

public enum GameMode
{
    Loading,
    Playing,
    ScrollTransition,
    CascadeWipe,
    Paused,
    Dead
}

/// <summary>
/// Top-level game state machine. Dispatches Update/Render to mode-specific logic.
/// </summary>
public sealed class GameState
{
    public GameMode Mode { get; set; } = GameMode.Loading;

    /// <summary>Player state (position, health, direction, animation).</summary>
    public PlayerState Player { get; set; } = new();

    /// <summary>Collision map for the current screen.</summary>
    public CollisionMap CollisionMap { get; set; } = new();

    /// <summary>Player sprite renderer.</summary>
    public PlayerRenderer PlayerRenderer { get; set; } = new();

    // Screen edge detection constants (game area: 256x176)
    private const int GameAreaWidth = 256;
    private const int GameAreaHeight = 176;

    /// <summary>
    /// Update game logic based on current mode.
    /// </summary>
    public void Update(InputState input, double deltaMs)
    {
        switch (Mode)
        {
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
        }
    }

    /// <summary>
    /// Render current mode to pixel buffer.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        switch (Mode)
        {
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
        }
    }

    // --- Mode-specific update stubs ---

    private void UpdateLoading(InputState input, double deltaMs)
    {
        // Placeholder: transition to Playing once data loaded
    }

    private void UpdatePlaying(InputState input, double deltaMs)
    {
        // Update player movement and collision
        PlayerController.Update(Player, input, CollisionMap);

        // Detect screen edge transitions (detection only; actual transition in Plan 04)
        DetectScreenEdge();
    }

    private void UpdateScrollTransition(double deltaMs)
    {
        // Placeholder: screen scroll animation
    }

    private void UpdateCascadeWipe(double deltaMs)
    {
        // Placeholder: cave/dungeon entry wipe
    }

    private void UpdatePaused(InputState input)
    {
        // Placeholder: pause menu
    }

    private void UpdateDead(InputState input, double deltaMs)
    {
        // Placeholder: death animation
    }

    // --- Mode-specific render stubs ---

    private void RenderLoading(PixelBuffer buffer)
    {
        // Render a dark green screen as loading indicator
        buffer.Clear(0x00, 0x30, 0x00, 0xFF);
    }

    private void RenderPlaying(PixelBuffer buffer)
    {
        // 1. Clear/render background (placeholder black)
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        // 2. Render world tiles (TODO: Plan 02-04 screen rendering)

        // 3. Render player sprite on top of background
        PlayerRenderer.Render(buffer, Player);

        // 4. Render HUD (TODO: Plan 02-04)
    }

    private void RenderScrollTransition(PixelBuffer buffer)
    {
        // Placeholder
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);
    }

    private void RenderCascadeWipe(PixelBuffer buffer)
    {
        // Placeholder
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);
    }

    private void RenderPaused(PixelBuffer buffer)
    {
        // Placeholder
        buffer.Clear(0x10, 0x10, 0x10, 0xFF);
    }

    private void RenderDead(PixelBuffer buffer)
    {
        // Placeholder: red tint
        buffer.Clear(0x40, 0x00, 0x00, 0xFF);
    }

    /// <summary>
    /// Detects if the player has reached a screen edge, which would trigger a scroll transition.
    /// Sets up state for screen transition (actual scroll in Plan 04).
    /// </summary>
    private void DetectScreenEdge()
    {
        // Player at screen edge? (using game-area coordinates, not screen coordinates)
        if (Player.X <= 0 && Player.Facing == Direction.Left)
        {
            // Would transition left
        }
        else if (Player.X >= GameAreaWidth - 16 && Player.Facing == Direction.Right)
        {
            // Would transition right
        }
        else if (Player.Y <= 0 && Player.Facing == Direction.Up)
        {
            // Would transition up
        }
        else if (Player.Y >= GameAreaHeight - 16 && Player.Facing == Direction.Down)
        {
            // Would transition down
        }
    }
}
