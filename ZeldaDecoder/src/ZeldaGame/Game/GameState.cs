using ZeldaGame.Engine;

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

    // Stubs for future plans
    // public PlayerState Player { get; set; }
    // public WorldState World { get; set; }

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
        // Placeholder: will be filled by later plans (player movement, combat, etc.)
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
        // Placeholder: will render world, sprites, HUD
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);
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
}
