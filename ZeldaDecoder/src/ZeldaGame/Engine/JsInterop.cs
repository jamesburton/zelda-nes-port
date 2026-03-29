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
    /// Optional callback for the NES emulator game loop.
    /// When set, Tick() calls this instead of the legacy GameLoop.
    /// </summary>
    public static Action? TickCallback { get; set; }

    /// <summary>
    /// Called by JS on each requestAnimationFrame tick.
    /// </summary>
    [JSExport]
    public static void Tick(double timestamp)
    {
        if (TickCallback != null)
            TickCallback();
        else
            GameLoop.Instance?.Tick(timestamp);
    }

    // --- ROM file upload ---

    /// <summary>
    /// Shows a file picker dialog for .nes files and returns the contents as base64.
    /// Returns empty string if cancelled.
    /// </summary>
    [JSImport("gameInterop.pickRomFile", "GameInterop")]
    public static partial Task<string> PickRomFile();

    /// <summary>
    /// Initializes drag-and-drop ROM loading on the canvas element.
    /// </summary>
    [JSImport("gameInterop.initRomDropZone", "GameInterop")]
    public static partial void InitRomDropZone();

    /// <summary>
    /// Callback invoked when a ROM is loaded via drag-and-drop.
    /// </summary>
    public static Action<byte[]>? RomLoadedCallback { get; set; }

    /// <summary>
    /// Called by JS when a ROM file is dropped on the canvas.
    /// </summary>
    [JSExport]
    public static void OnRomLoaded(string base64RomData)
    {
        if (!string.IsNullOrEmpty(base64RomData) && RomLoadedCallback != null)
        {
            var romBytes = Convert.FromBase64String(base64RomData);
            RomLoadedCallback(romBytes);
        }
    }

    // --- Audio methods ---

    /// <summary>
    /// Initialize the Web Audio API audio context and oscillator nodes.
    /// </summary>
    [JSImport("gameInterop.initAudio", "GameInterop")]
    public static partial void InitAudio();

    /// <summary>
    /// Set a channel's frequency, volume, and duty cycle.
    /// </summary>
    [JSImport("gameInterop.setChannel", "GameInterop")]
    public static partial void SetChannel(int channel, double frequency, double volume, int dutyCycle);

    /// <summary>
    /// Set the master audio volume (0.0 - 1.0).
    /// </summary>
    [JSImport("gameInterop.setMasterVolume", "GameInterop")]
    public static partial void SetMasterVolume(double volume);

    /// <summary>
    /// Mute or unmute all audio.
    /// </summary>
    [JSImport("gameInterop.setMuted", "GameInterop")]
    public static partial void SetMuted(bool muted);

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

    /// <summary>
    /// Load a sprite sheet PNG and return flat 2bpp color indices as base64 string.
    /// Decode with Convert.FromBase64String. Tile count = result.Length / 64.
    /// </summary>
    [JSImport("gameInterop.loadSpriteIndices", "GameInterop")]
    public static partial Task<string> LoadSpriteIndices(string url);

    // --- localStorage save/load methods ---

    /// <summary>
    /// Loads save data JSON from localStorage for the given slot.
    /// Returns null if slot is empty.
    /// </summary>
    [JSImport("gameInterop.loadSave", "GameInterop")]
    public static partial string? LoadSave(int slot);

    /// <summary>
    /// Writes save data JSON to localStorage for the given slot.
    /// </summary>
    [JSImport("gameInterop.writeSave", "GameInterop")]
    public static partial void WriteSave(int slot, string json);

    /// <summary>
    /// Deletes save data from localStorage for the given slot.
    /// </summary>
    [JSImport("gameInterop.deleteSave", "GameInterop")]
    public static partial void DeleteSave(int slot);
}
