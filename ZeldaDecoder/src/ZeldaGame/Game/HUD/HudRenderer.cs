using ZeldaGame.Engine;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Game.HUD;

/// <summary>
/// Renders the HUD in the top 56 pixels of the screen.
/// </summary>
public sealed class HudRenderer
{
    public const int HudHeight = 56;
    public const int HeartsRow = 3;
    public const int HeartsStartX = 176;

    public void Render(PixelBuffer buffer, PlayerState player)
    {
        throw new NotImplementedException();
    }
}
