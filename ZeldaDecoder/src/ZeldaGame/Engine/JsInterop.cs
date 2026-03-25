using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace ZeldaGame.Engine;

/// <summary>
/// JavaScript interop layer for canvas rendering and input capture.
/// Uses [JSImport]/[JSExport] for zero-overhead interop (not IJSRuntime).
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class JsInterop
{
    /// <summary>
    /// Initialize the canvas with specified dimensions.
    /// </summary>
    [JSImport("gameInterop.initCanvas", "GameInterop")]
    public static partial void InitCanvas(int width, int height);

    /// <summary>
    /// Push the pixel buffer to the canvas.
    /// Uses MemoryView for zero-copy transfer from .NET to JS.
    /// </summary>
    [JSImport("gameInterop.renderFrame", "GameInterop")]
    public static partial void RenderFrame(
        [JSMarshalAs<JSType.MemoryView>] ArraySegment<byte> pixelData);

    /// <summary>
    /// Start the requestAnimationFrame loop in JavaScript.
    /// </summary>
    [JSImport("gameInterop.startGameLoop", "GameInterop")]
    public static partial void StartGameLoop();

    /// <summary>
    /// Called by JS on each requestAnimationFrame tick.
    /// </summary>
    [JSExport]
    public static void Tick(double timestamp)
    {
        GameLoop.Instance?.Tick(timestamp);
    }

    /// <summary>
    /// Called by JS on keydown events.
    /// </summary>
    [JSExport]
    public static void OnKeyDown(int keyCode)
    {
        InputManager.Instance.KeyDown(keyCode);
    }

    /// <summary>
    /// Called by JS on keyup events.
    /// </summary>
    [JSExport]
    public static void OnKeyUp(int keyCode)
    {
        InputManager.Instance.KeyUp(keyCode);
    }
}
