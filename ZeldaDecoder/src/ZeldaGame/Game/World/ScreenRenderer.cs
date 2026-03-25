using ZeldaGame.Data;
using ZeldaGame.Engine;

namespace ZeldaGame.Game.World;

/// <summary>
/// Renders an overworld screen's metatile grid to the pixel buffer.
/// Game area starts at Y=HudHeight (56px), below the HUD.
/// </summary>
public static class ScreenRenderer
{
    public const int HudHeight = 56;

    public static void RenderScreen(PixelBuffer buffer, ScreenEntry screen, MetatileData metatiles, TileLookup tileLookup)
    {
        throw new NotImplementedException();
    }
}
