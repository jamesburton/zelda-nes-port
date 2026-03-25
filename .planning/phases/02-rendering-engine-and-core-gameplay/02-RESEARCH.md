# Phase 2: Rendering Engine and Core Gameplay - Research

**Researched:** 2026-03-25
**Domain:** Blazor WebAssembly game engine with pixel-buffer rendering, NES Zelda movement/combat
**Confidence:** HIGH

## Summary

Phase 2 builds a playable Blazor WebAssembly game that loads Phase 1's decoded JSON/PNG data and renders the Legend of Zelda overworld and dungeons at 256x240 resolution, 60fps, with player movement, collision, screen transitions, and basic sword combat. The architecture centers on a C# game loop driven by `requestAnimationFrame` via JS interop, writing a 256x240 RGBA pixel buffer each frame and pushing it to a canvas via a single `putImageData` call.

The critical technical decisions are: (1) using `[JSImport]`/`[JSExport]` attributes from `System.Runtime.InteropServices.JavaScript` for high-performance interop rather than `IJSRuntime`, (2) passing the pixel buffer as `ArraySegment<byte>` which maps to JS `MemoryView` with zero-copy semantics, (3) pre-computing all palette-applied tile pixel data at load time to eliminate per-pixel math during rendering, and (4) implementing NES-faithful subpixel movement with 8-pixel grid alignment correction.

**Primary recommendation:** Create a standalone Blazor WebAssembly project (`ZeldaGame`) alongside the existing `ZeldaDecoder`, using `[JSImport]`/`[JSExport]` interop for the game loop, `ArraySegment<byte>` for zero-copy pixel buffer transfer, and a state-machine architecture for game state management.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- Load all decoder JSON files (screens.json, palettes.json, quest1/2.json, etc.) at startup via HttpClient + manifest.json discovery -- zero file I/O at runtime, all data in memory (~2MB)
- Pre-render palette variants at load time: for each tile x palette combination, pre-compute RGBA pixel arrays stored in lookup[tileId][paletteId] -- zero per-pixel palette math during rendering
- NES-faithful sprite priority layering: background tiles first, sprites in priority order (sprite 0 highest), behind-background sprites render between BG and priority mask
- HUD rendered as fixed tile region in top 56 pixels (rows 0-6 of tile grid), matching NES layout exactly -- not HTML overlay. Game world renders in remaining 184 pixels below HUD
- PNG sprite sheets loaded as texture atlases in memory
- Overworld screen-scroll: snappier than NES original -- ~16 frames (~267ms at 60fps). Player freezes during scroll. Old screen scrolls out, new screen scrolls in from the edge
- Cave and dungeon entry: NES-faithful column-by-column cascade wipe effect -- exact recreation of the hardware transition
- Dungeon room-to-room: same scroll mechanic as overworld (scroll in the direction of the door)
- Player position during transitions: freeze and reposition -- after scroll completes, player appears at the opposite edge of the new screen
- NES grid-aligned movement: Link moves in 1-pixel increments, snaps to 8-pixel grid for alignment. Speed: 1.5 pixels/frame (~90px/sec). Direction changes only when grid-aligned
- Metatile collision map: each 16x16 metatile has a collision type (walkable, solid, water, stairs, etc.). Link's hitbox checked against metatile grid
- Two-frame NES walking animation: alternates between 2 sprite frames every 8 pixels of movement, one idle frame per direction
- NES-faithful sword attack: ~12 frame thrust, Link freezes during attack, sword hitbox extends one tile in facing direction. No combo/charge (Phase 3)
- C# game loop via JS interop: Blazor registers JS requestAnimationFrame callback that calls into C# Tick() method. C# runs Update() + Render(), writes pixel buffer, JS does single putImageData
- Keyboard mapping: Arrow keys = D-pad, Z = sword (B), X = item (A), Enter = Start, Shift = Select
- Include a settings toggle to switch between ArrowKeys+Z/X and WASD+J/K input schemes
- Blazor WASM project added to existing ZeldaDecoder.sln as ZeldaGame project alongside ZeldaDecoder CLI

### Claude's Discretion
- Game state architecture (state machine vs ECS vs hybrid -- state machine + game objects recommended)
- Blazor project internal folder structure (Engine/, Game/, Components/, etc.)
- JS interop implementation details (marshalling pixel buffer, input capture mechanism)
- Enemy rendering and placeholder behavior for Phase 2 (enemies visible but AI/combat is Phase 3 except basic damage)
- Loading screen design during startup data fetch
- Canvas scaling approach for displaying 256x240 in modern browser viewports

### Deferred Ideas (OUT OF SCOPE)
None -- discussion stayed within phase scope
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|-----------------|
| RENDER-01 | Game renders at NES-native 256x240 resolution with pixel-perfect tile accuracy | Pixel buffer architecture, pre-computed tile lookup, canvas setup at 256x240 |
| RENDER-02 | Game loop runs at stable 60fps using requestAnimationFrame driving C# game loop | JSImport/JSExport interop pattern, requestAnimationFrame callback into C# Tick() |
| RENDER-03 | Rendering uses pixel buffer pattern (full frame composited in C#, single putImageData per frame) | ArraySegment<byte> zero-copy transfer via MemoryView, JS canvas rendering |
| RENDER-04 | Overworld renders all 128 screens from decoded JSON data with correct tilesets | screens.json loading, metatile-to-tile resolution, palette lookup architecture |
| RENDER-05 | Dungeons render with correct room layouts, tilesets, and door states | quest1/quest2.json loading, RoomLayout model, door state rendering |
| RENDER-06 | HUD renders correctly as fixed top section (hearts, rupees, keys, current item, minimap) | Fixed 56px top region, HUD tile rendering from hud.png sprite sheet |
| RENDER-07 | Screen scroll transitions match NES timing (~32 frames) for overworld movement | 16-frame scroll implementation (snappier per user decision), transition state machine |
| PLAYER-01 | Player moves in 4 directions with NES-accurate speed and grid alignment | Subpixel movement system, 8px grid correction, 1.5px/frame speed |
| PLAYER-02 | Tile-based collision detection prevents movement through walls and obstacles | Metatile collision map with CollisionType enum, hitbox-to-grid checking |
| PLAYER-03 | Player can enter caves, dungeons, and staircases via correct trigger tiles | CollisionType.Cave/Stairs detection, cascade wipe transition, scene switching |
| PLAYER-04 | Player takes damage from enemies with correct knockback distance and invincibility frames | Knockback system (4px/frame for ~4 frames), invincibility timer, damage flash |
| COMBAT-01 | Sword attack works in 4 directions with correct hitbox and damage | 12-frame attack animation, sword hitbox one tile in facing direction, freeze during attack |
| INPUT-01 | Keyboard controls mapped to NES controller (arrows + two action buttons + start + select) | JS keydown/keyup capture, input state buffer, dual control scheme support |
</phase_requirements>

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Blazor WebAssembly (Standalone) | .NET 10.0 | Browser-hosted C# game engine | Matches existing .NET 10 decoder toolchain, WASM for browser deployment |
| System.Runtime.InteropServices.JavaScript | .NET 10.0 (built-in) | JSImport/JSExport high-performance interop | Zero-copy ArraySegment transfer, better perf than IJSRuntime for game loops |
| System.Text.Json | .NET 10.0 (built-in) | JSON deserialization of decoder output | Already used by Phase 1 decoder, camelCase naming policy matches output |
| HttpClient | .NET 10.0 (built-in) | Loading game data files from wwwroot at startup | Standard Blazor WASM approach for static asset loading |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| xUnit | 2.9.3 | Unit testing game logic (collision, movement, state) | Test project alongside game source |
| FluentAssertions | 8.9.0 | Expressive test assertions | Test project (matches Phase 1 pattern) |
| Microsoft.NET.Test.Sdk | 17.14.1 | Test runner infrastructure | Test project |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| [JSImport]/[JSExport] | IJSRuntime.InvokeAsync | IJSRuntime is simpler but slower (serialization overhead); JSImport/JSExport gives zero-copy MemoryView for pixel buffer |
| Blazor.Extensions.Canvas NuGet | Raw canvas via JS interop | NuGet wraps canvas API but adds interop overhead per draw call; raw putImageData is a single call per frame |
| SkiaSharp.Views.Blazor | Raw pixel buffer | SkiaSharp adds 2D drawing API but we only need putImageData; extra dependency and WASM binary size |

**Installation:**
```bash
dotnet new blazorwasm -n ZeldaGame -f net10.0 --no-restore
# Add to existing solution
dotnet sln ZeldaDecoder.slnx add ZeldaGame/ZeldaGame.csproj
# Test project
dotnet new xunit -n ZeldaGame.Tests -f net10.0 --no-restore
dotnet sln ZeldaDecoder.slnx add ZeldaGame.Tests/ZeldaGame.Tests.csproj
dotnet add ZeldaGame.Tests/ZeldaGame.Tests.csproj reference ZeldaGame/ZeldaGame.csproj
dotnet add ZeldaGame.Tests/ZeldaGame.Tests.csproj package FluentAssertions --version 8.9.0
```

## Architecture Patterns

### Recommended Project Structure
```
ZeldaGame/
  wwwroot/
    index.html              # Minimal HTML with canvas element
    css/
      app.css               # Canvas centering/scaling styles
    js/
      game-interop.js       # requestAnimationFrame loop, input capture, putImageData
    game-data/              # Copied from output/ (decoder JSON + PNGs)
      overworld/
        screens.json
      dungeons/
        quest1.json
        quest2.json
      graphics/
        overworld-tiles.png
        dungeon-tiles.png
        sprites.png
        hud.png
  Engine/
    GameLoop.cs             # Tick(), Update(), Render() orchestration
    PixelBuffer.cs          # 256x240 RGBA byte array management
    JsInterop.cs            # [JSImport]/[JSExport] declarations
    InputManager.cs         # Keyboard state tracking
    SpriteRenderer.cs       # Tile/sprite blitting to pixel buffer
    Camera.cs               # Viewport and scroll offset management
  Game/
    GameState.cs            # Top-level state machine (Loading, Playing, Transitioning, etc.)
    Player/
      PlayerController.cs   # Movement, grid alignment, animation
      PlayerCombat.cs       # Sword attack, damage, knockback
      PlayerRenderer.cs     # Sprite selection and rendering
    World/
      OverworldMap.cs       # 16x8 grid of screens, current screen tracking
      DungeonMap.cs         # Dungeon room graph, current room tracking
      ScreenRenderer.cs     # Renders a single overworld screen from metatile data
      RoomRenderer.cs       # Renders a dungeon room with doors
      CollisionMap.cs       # Metatile collision grid for current screen
    Transitions/
      ScrollTransition.cs   # 16-frame directional scroll
      CascadeWipe.cs        # Column-by-column cave/dungeon entry wipe
    HUD/
      HudRenderer.cs        # Fixed top 56px: hearts, rupees, keys, minimap
  Data/
    GameDataLoader.cs       # HttpClient JSON/PNG loading at startup
    ScreenData.cs           # Deserialized screen model
    DungeonData.cs          # Deserialized dungeon model
    TileLookup.cs           # Pre-computed [tileId][paletteId] -> RGBA pixels
    SpriteAtlas.cs          # PNG sprite sheet pixel extraction
  Components/
    GameCanvas.razor        # Blazor component hosting the canvas
  Program.cs                # Entry point, JSHost.ImportAsync, service registration
  ZeldaGame.csproj          # Project file
```

### Pattern 1: Game Loop via JSImport/JSExport

**What:** JavaScript drives the frame loop via `requestAnimationFrame` and calls into C# each frame. C# computes the frame, writes pixel data, then JS renders it to the canvas.

**When to use:** Every frame (60fps target).

**Example:**

C# side (`JsInterop.cs`):
```csharp
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace ZeldaGame.Engine;

[SupportedOSPlatform("browser")]
public static partial class JsInterop
{
    // Import: JS functions callable from C#
    [JSImport("gameInterop.initCanvas", "GameInterop")]
    public static partial void InitCanvas(int width, int height);

    [JSImport("gameInterop.renderFrame", "GameInterop")]
    public static partial void RenderFrame(
        [JSMarshalAs<JSType.MemoryView>] ArraySegment<byte> pixelData);

    [JSImport("gameInterop.startGameLoop", "GameInterop")]
    public static partial void StartGameLoop();

    // Export: C# methods callable from JS
    [JSExport]
    public static void Tick(double timestamp)
    {
        GameLoop.Instance.Tick(timestamp);
    }

    [JSExport]
    public static void OnKeyDown(int keyCode)
    {
        InputManager.Instance.KeyDown(keyCode);
    }

    [JSExport]
    public static void OnKeyUp(int keyCode)
    {
        InputManager.Instance.KeyUp(keyCode);
    }
}
```

JS side (`game-interop.js`):
```javascript
let canvas, ctx, imageData;
let dotnetExports;

export async function initCanvas(width, height) {
    canvas = document.getElementById('game-canvas');
    canvas.width = width;
    canvas.height = height;
    ctx = canvas.getContext('2d', { willReadFrequently: false });
    imageData = ctx.createImageData(width, height);

    // Get .NET exports for callbacks
    const { getAssemblyExports } = await globalThis.getDotnetRuntime(0);
    dotnetExports = await getAssemblyExports("ZeldaGame.dll");
}

export function renderFrame(pixelDataView) {
    // MemoryView gives direct access to WASM memory -- zero copy
    imageData.data.set(new Uint8ClampedArray(
        pixelDataView.slice()  // copy from WASM memory into ImageData
    ));
    ctx.putImageData(imageData, 0, 0);
}

export function startGameLoop() {
    function loop(timestamp) {
        dotnetExports.ZeldaGame.Engine.JsInterop.Tick(timestamp);
        requestAnimationFrame(loop);
    }
    requestAnimationFrame(loop);
}

// Input handling
document.addEventListener('keydown', (e) => {
    e.preventDefault();
    dotnetExports.ZeldaGame.Engine.JsInterop.OnKeyDown(e.keyCode);
});
document.addEventListener('keyup', (e) => {
    dotnetExports.ZeldaGame.Engine.JsInterop.OnKeyUp(e.keyCode);
});

export const gameInterop = { initCanvas, renderFrame, startGameLoop };
```

### Pattern 2: Pixel Buffer with Pre-Computed Tile Lookup

**What:** At load time, decode all tiles with all palette combinations into RGBA byte arrays. During rendering, blit pre-computed 8x8 or 16x16 pixel blocks directly into the frame buffer.

**When to use:** Every tile drawn to the pixel buffer.

**Example:**
```csharp
public class TileLookup
{
    // lookup[tileId][paletteId] = byte[64*4] (8x8 tile, 4 bytes per pixel RGBA)
    private readonly byte[][][] _tilePixels;

    public void PreComputeAll(SpriteAtlas atlas, PaletteData[] palettes)
    {
        for (int tileId = 0; tileId < atlas.TileCount; tileId++)
        {
            byte[] rawTile = atlas.GetTilePixels(tileId); // 2bpp indices
            for (int palId = 0; palId < palettes.Length; palId++)
            {
                var rgba = new byte[8 * 8 * 4];
                for (int p = 0; p < 64; p++)
                {
                    int colorIndex = rawTile[p];
                    var color = palettes[palId].Colors[colorIndex];
                    int offset = p * 4;
                    rgba[offset + 0] = color.R;
                    rgba[offset + 1] = color.G;
                    rgba[offset + 2] = color.B;
                    rgba[offset + 3] = colorIndex == 0 ? (byte)0 : (byte)255;
                }
                _tilePixels[tileId][palId] = rgba;
            }
        }
    }

    public void BlitTile(byte[] frameBuffer, int fbWidth,
                         int tileId, int paletteId, int destX, int destY)
    {
        byte[] tile = _tilePixels[tileId][paletteId];
        for (int row = 0; row < 8; row++)
        {
            int srcOffset = row * 8 * 4;
            int dstOffset = ((destY + row) * fbWidth + destX) * 4;
            Buffer.BlockCopy(tile, srcOffset, frameBuffer, dstOffset, 8 * 4);
        }
    }
}
```

### Pattern 3: State Machine for Game Flow

**What:** Top-level state machine manages distinct game modes (loading, playing, scrolling, cave transition, paused). Each state has its own Update() and Render() behavior.

**When to use:** Game state architecture (Claude's discretion -- state machine recommended).

**Example:**
```csharp
public enum GameMode
{
    Loading,
    Playing,
    ScrollTransition,
    CascadeWipe,
    Paused,
    Dead
}

public class GameState
{
    public GameMode Mode { get; private set; } = GameMode.Loading;
    public PlayerState Player { get; } = new();
    public WorldState World { get; } = new();
    public TransitionState? ActiveTransition { get; set; }

    public void Update(InputState input, double deltaTime)
    {
        switch (Mode)
        {
            case GameMode.Playing:
                Player.Update(input, World.CurrentCollisionMap, deltaTime);
                CheckScreenEdge();
                break;
            case GameMode.ScrollTransition:
                ActiveTransition!.Update(deltaTime);
                if (ActiveTransition.IsComplete)
                {
                    World.CommitTransition();
                    Player.RepositionAfterTransition(ActiveTransition.Direction);
                    ActiveTransition = null;
                    Mode = GameMode.Playing;
                }
                break;
            case GameMode.CascadeWipe:
                ActiveTransition!.Update(deltaTime);
                if (ActiveTransition.IsComplete)
                {
                    World.CommitSceneChange();
                    Mode = GameMode.Playing;
                }
                break;
        }
    }
}
```

### Pattern 4: NES Subpixel Movement with Grid Correction

**What:** Link moves with subpixel precision (1.5 px/frame via 4 movement ticks of fractional amounts), with automatic correction toward the 8-pixel half-tile grid. Direction changes only allowed when aligned to the grid.

**When to use:** Player movement every frame.

**Example:**
```csharp
public class PlayerMovement
{
    // NES uses subpixel: 4 ticks per frame, ~0.375 px/tick = 1.5 px/frame
    private const int TicksPerFrame = 4;
    private const int SubPixelSpeed = 96; // 96/256 = 0.375 per tick
    private const int SubPixelUnit = 256;
    private const int GridSize = 8; // half-tile grid

    private int _subX, _subY; // subpixel accumulators
    public int X { get; private set; } // pixel position
    public int Y { get; private set; }
    public Direction Facing { get; private set; }

    public void Update(InputState input, CollisionMap collision)
    {
        Direction desired = input.GetDirection();

        // Can only change direction when grid-aligned
        if (desired != Direction.None && IsGridAligned())
            Facing = desired;

        if (input.IsDirectionHeld(Facing))
        {
            for (int tick = 0; tick < TicksPerFrame; tick++)
            {
                MoveOneTick(Facing, collision);
                ApplyGridCorrection(Facing);
            }
        }
    }

    private bool IsGridAligned()
    {
        return (X % GridSize == 0) && (Y % GridSize == 0);
    }

    private void ApplyGridCorrection(Direction moveDir)
    {
        // While moving horizontally, correct Y toward nearest grid line
        // While moving vertically, correct X toward nearest grid line
        if (moveDir == Direction.Left || moveDir == Direction.Right)
        {
            int remainder = Y % GridSize;
            if (remainder != 0)
                Y += (remainder <= GridSize / 2) ? -1 : 1;
        }
        else
        {
            int remainder = X % GridSize;
            if (remainder != 0)
                X += (remainder <= GridSize / 2) ? -1 : 1;
        }
    }
}
```

### Anti-Patterns to Avoid
- **Using Blazor.Extensions.Canvas for rendering:** Each canvas draw call is a separate JS interop invocation. At 60fps with hundreds of tiles, the interop overhead kills performance. Use a single `putImageData` per frame instead.
- **Allocating byte arrays per frame:** The 256x240x4 = 245,760-byte pixel buffer must be allocated once and reused. GC pressure from per-frame allocation will cause stuttering.
- **Using IJSRuntime.InvokeAsync for the game loop:** Async overhead is unacceptable for 60fps. Use synchronous [JSImport]/[JSExport] with MemoryView for the hot path.
- **Rendering HTML elements for game UI:** The HUD, game world, and all UI must render through the pixel buffer, not DOM elements. DOM manipulation would fight Blazor's render cycle and cause tearing.
- **Loading game data on demand:** All JSON and sprite data must be loaded upfront during the loading screen. HttpClient calls during gameplay would cause frame drops.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| NES palette color table | Custom color values | NesPalette.cs from Phase 1 | Already has the correct 2C02G 64-color palette with hardware mirroring behavior |
| Collision type definitions | New collision enum | CollisionType enum from Phase 1 Metatile.cs | Already defines Walkable, Solid, Water, Ladder, Stairs, Cave, Special |
| JSON serialization settings | New serializer config | Match Phase 1's JsonExporter settings (camelCase, WriteIndented, StringEnumConverter) | Decoder output already uses these settings; deserialization must match |
| Screen/room data models | Guess at JSON structure | Deserialize to match actual screens.json and quest1/2.json output | Phase 1 output is the contract; models must match exactly |
| Sprite sheet pixel extraction | Manual PNG parsing | Use browser Image API in JS to decode PNGs, extract pixel data from canvas | PNG decoding in WASM is slow; let the browser handle it natively |

**Key insight:** Phase 1 already defines the data models and output format. The game engine's deserialization models must mirror the JSON structure exactly. Do not invent new schemas -- read the actual output files and create matching C# DTOs.

## Common Pitfalls

### Pitfall 1: JS Interop Performance Cliff
**What goes wrong:** Using `IJSRuntime.InvokeAsync` or `IJSRuntime.InvokeVoidAsync` for the per-frame render call adds async marshalling overhead that makes 60fps impossible.
**Why it happens:** `IJSRuntime` serializes parameters to JSON, crosses async boundaries, and deserializes on the JS side. This is fine for occasional calls but fatal for 60fps game loops.
**How to avoid:** Use `[JSImport]`/`[JSExport]` from `System.Runtime.InteropServices.JavaScript`. These compile to direct WASM interop calls. Pass the pixel buffer as `ArraySegment<byte>` which maps to `MemoryView` (zero-copy on the WASM side).
**Warning signs:** Frame times exceeding 16ms, GC pauses visible in browser profiler.

### Pitfall 2: Pixel Buffer Array Copy on Every Frame
**What goes wrong:** Passing `byte[]` (not `ArraySegment<byte>`) to JS creates a full copy of the 245KB array every frame.
**Why it happens:** The type mapping table shows `byte[]` marshals as a JS `Array` of `Number` with copy semantics, while `ArraySegment<byte>` marshals as `MemoryView` which wraps the WASM linear memory directly.
**How to avoid:** Declare the interop method parameter as `[JSMarshalAs<JSType.MemoryView>] ArraySegment<byte>`. On the JS side, the MemoryView provides direct access to WASM memory. Note: you still need to copy into `ImageData.data` on the JS side because `putImageData` requires a `Uint8ClampedArray`, but you avoid the C#-to-JS copy.
**Warning signs:** `ArraySegment` created for a `Span` only lives during the interop call; use `ArraySegment` backed by a persistent `byte[]` field.

### Pitfall 3: AllowUnsafeBlocks Required for JSImport/JSExport
**What goes wrong:** Build fails with cryptic errors when using `[JSImport]`/`[JSExport]`.
**Why it happens:** The Roslyn source generator for JS interop requires `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` in the project file.
**How to avoid:** Add `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` to the `<PropertyGroup>` in ZeldaGame.csproj from the start.
**Warning signs:** Compilation errors referencing pointer types or unsafe context.

### Pitfall 4: Screen Coordinate System Confusion
**What goes wrong:** Tiles render at wrong positions because the HUD occupies the top 56 pixels (7 rows of 8px tiles), shifting the game world viewport down.
**Why it happens:** NES Zelda's screen is 256x240 total, but the game world is only 256x176 (rows 7-21 of the 16x15 metatile grid). Overworld screens are 16 columns x 11 rows of 16x16 metatiles = 256x176 pixels. The top 56 pixels are HUD.
**How to avoid:** Establish clear coordinate constants: `HUD_HEIGHT = 56`, `GAME_AREA_Y = 56`, `GAME_AREA_HEIGHT = 176`. All game world rendering adds `HUD_HEIGHT` to Y coordinates.
**Warning signs:** Tiles overlapping the HUD area, player spawning at wrong vertical position.

### Pitfall 5: Metatile vs Tile Confusion
**What goes wrong:** Rendering code treats metatile IDs as tile IDs, producing garbage graphics.
**Why it happens:** The overworld uses metatiles (16x16, composed of 4 tiles of 8x8). The `screens.json` contains metatile IDs, not raw tile IDs. Each metatile must be resolved to its 4 constituent 8x8 tiles before rendering.
**How to avoid:** The rendering pipeline must: (1) look up metatile by ID, (2) get four tile IDs (TopLeft, TopRight, BottomLeft, BottomRight), (3) get palette index from metatile, (4) blit each 8x8 tile using the pre-computed lookup.
**Warning signs:** Screen appears as noise or wrong patterns despite correct screen data loading.

### Pitfall 6: Dungeon Room Dimensions Differ from Overworld
**What goes wrong:** Dungeon rooms render at wrong size or with distorted layout.
**Why it happens:** Overworld screens are 16 columns x 11 rows of metatiles (256x176). Dungeon rooms are 12 columns x 7 rows of metatiles (192x112), centered in the game area with border walls.
**How to avoid:** Use separate rendering logic for overworld screens and dungeon rooms, or parameterize the renderer with grid dimensions.
**Warning signs:** Dungeon walls appearing in wrong positions, empty gaps in dungeon rendering.

### Pitfall 7: requestAnimationFrame Timestamp vs Fixed Timestep
**What goes wrong:** Game runs at different speeds depending on monitor refresh rate (120Hz monitors run game 2x fast, or variable-rate displays cause stuttering).
**Why it happens:** Using `requestAnimationFrame` timestamp directly for delta time ties game speed to display refresh rate.
**How to avoid:** Implement a fixed timestep game loop: accumulate delta time, run Update() in fixed 16.67ms steps (60fps). Render() can run at display rate. This decouples game logic from display rate.
**Warning signs:** Game running too fast on 120Hz/144Hz displays, or inconsistent movement speed.

### Pitfall 8: PNG Loading Race Condition
**What goes wrong:** Game tries to extract tile pixels from sprite sheets before the PNG images have finished loading/decoding.
**Why it happens:** PNG loading via Image() in JS is asynchronous. The C# data loader may complete JSON loading before PNG pixel data is available.
**How to avoid:** Implement a proper loading state that waits for ALL assets (JSON + PNG pixel extraction) to complete before transitioning to the Playing state. Use Promise.all() on the JS side for PNG loads.
**Warning signs:** Missing or black tiles, occasional correct rendering on reload.

## Code Examples

### Blazor WASM Project File Configuration
```xml
<!-- ZeldaGame.csproj -->
<Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  </PropertyGroup>
</Project>
```
Source: Microsoft Learn -- JSImport/JSExport prerequisite

### Loading Game Data at Startup
```csharp
// Program.cs
using System.Runtime.InteropServices.JavaScript;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped(sp =>
    new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<GameDataLoader>();
builder.Services.AddSingleton<GameLoop>();

var host = builder.Build();

// Import JS module before starting
if (OperatingSystem.IsBrowser())
{
    await JSHost.ImportAsync("GameInterop", "./js/game-interop.js");
}

// Load all game data
var loader = host.Services.GetRequiredService<GameDataLoader>();
await loader.LoadAllAsync();

await host.RunAsync();
```
Source: Microsoft Learn -- JSHost.ImportAsync in Program.cs

### Canvas HTML Setup
```html
<!-- index.html -->
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <title>Zelda NES Port</title>
    <style>
        body { margin: 0; background: #000; display: flex;
               justify-content: center; align-items: center;
               min-height: 100vh; }
        #game-canvas {
            image-rendering: pixelated;
            image-rendering: crisp-edges;
            width: 768px;   /* 3x scale: 256*3 */
            height: 720px;  /* 3x scale: 240*3 */
        }
    </style>
</head>
<body>
    <canvas id="game-canvas"></canvas>
    <div id="app">Loading...</div>
    <script src="_framework/blazor.webassembly.js"></script>
</body>
</html>
```

### Pixel Buffer Management
```csharp
public class PixelBuffer
{
    public const int Width = 256;
    public const int Height = 240;
    public const int BytesPerPixel = 4; // RGBA
    public const int BufferSize = Width * Height * BytesPerPixel; // 245,760

    private readonly byte[] _buffer = new byte[BufferSize];

    public ArraySegment<byte> AsSegment() => new(_buffer);

    public void Clear(byte r = 0, byte g = 0, byte b = 0, byte a = 255)
    {
        for (int i = 0; i < BufferSize; i += 4)
        {
            _buffer[i + 0] = r;
            _buffer[i + 1] = g;
            _buffer[i + 2] = b;
            _buffer[i + 3] = a;
        }
    }

    public void SetPixel(int x, int y, byte r, byte g, byte b, byte a)
    {
        int offset = (y * Width + x) * BytesPerPixel;
        _buffer[offset + 0] = r;
        _buffer[offset + 1] = g;
        _buffer[offset + 2] = b;
        _buffer[offset + 3] = a;
    }

    /// <summary>
    /// Blit a pre-computed tile (8x8, RGBA) into the buffer.
    /// Uses Buffer.BlockCopy for row-at-a-time fast copy.
    /// </summary>
    public void BlitTile8x8(byte[] tileRgba, int destX, int destY)
    {
        for (int row = 0; row < 8; row++)
        {
            int srcOffset = row * 8 * BytesPerPixel;
            int dstOffset = ((destY + row) * Width + destX) * BytesPerPixel;
            Buffer.BlockCopy(tileRgba, srcOffset, _buffer, dstOffset, 8 * BytesPerPixel);
        }
    }
}
```

### Game Data Deserialization Models
```csharp
// Must match Phase 1 JsonExporter output (camelCase, StringEnumConverter)

public class ScreensFile
{
    public ScreenEntry[] Screens { get; set; } = [];
}

public class ScreenEntry
{
    public int ScreenId { get; set; }
    public int Row { get; set; }
    public int Col { get; set; }
    public int[] ColumnIds { get; set; } = [];
    public int[][] Metatiles { get; set; } = []; // [col][row] -- 16 columns, 11 rows
}

public class DungeonsFile
{
    public DungeonEntry[] Dungeons { get; set; } = [];
}

public class DungeonEntry
{
    public int DungeonNumber { get; set; }
    public RoomEntry[] Rooms { get; set; } = [];
}

public class RoomEntry
{
    public int Position { get; set; }
    public int TemplateId { get; set; }
    public Dictionary<string, string>? DoorStates { get; set; }
}
```

### Fixed Timestep Game Loop
```csharp
public class GameLoop
{
    private const double TargetFrameTime = 1000.0 / 60.0; // 16.67ms
    private double _lastTimestamp;
    private double _accumulator;

    private readonly PixelBuffer _pixelBuffer = new();
    private readonly GameState _gameState = new();

    public static GameLoop Instance { get; private set; } = null!;

    public void Initialize()
    {
        Instance = this;
        JsInterop.InitCanvas(PixelBuffer.Width, PixelBuffer.Height);
        JsInterop.StartGameLoop();
    }

    public void Tick(double timestamp)
    {
        double delta = timestamp - _lastTimestamp;
        _lastTimestamp = timestamp;

        // Clamp to prevent spiral of death
        if (delta > 100) delta = 100;

        _accumulator += delta;

        // Fixed timestep updates
        while (_accumulator >= TargetFrameTime)
        {
            var input = InputManager.Instance.GetState();
            _gameState.Update(input, TargetFrameTime);
            _accumulator -= TargetFrameTime;
        }

        // Render at display rate
        _pixelBuffer.Clear();
        _gameState.Render(_pixelBuffer);

        // Push to canvas -- single interop call per frame
        JsInterop.RenderFrame(_pixelBuffer.AsSegment());
    }
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| IJSUnmarshalledRuntime | [JSImport]/[JSExport] attributes | .NET 7 (2022) | Old API is obsolete; new API is source-generated with zero-copy MemoryView |
| IJSRuntime.InvokeAsync for hot paths | [JSImport] synchronous calls | .NET 7+ | Removes async overhead for per-frame interop calls |
| Blazor.Extensions.Canvas (many interop calls) | Raw putImageData (single call) | N/A (architecture choice) | Single interop call per frame vs hundreds; critical for 60fps |
| byte[] interop (copies array) | ArraySegment -> MemoryView (zero-copy) | .NET 7+ | Avoids 245KB copy per frame on the C#-to-JS boundary |

**Deprecated/outdated:**
- `IJSUnmarshalledRuntime`: Obsolete since .NET 7, replaced by `[JSImport]`/`[JSExport]`
- `Blazor.Extensions.Canvas` NuGet: Still works but inappropriate for game rendering (too many interop calls per frame)

## Open Questions

1. **PNG Sprite Sheet Pixel Extraction Strategy**
   - What we know: PNGs exist in output/graphics/. Need to extract individual tile pixels for the lookup table.
   - What's unclear: Whether to decode PNGs in C# (via ImageSharp in WASM, heavy) or in JS (via canvas drawImage + getImageData, native and fast).
   - Recommendation: Decode PNGs in JS using browser-native Image + canvas getImageData, then pass the raw pixel arrays back to C# via interop. The browser's PNG decoder is hardware-accelerated and avoids adding ImageSharp to the WASM binary (which would increase download size significantly).

2. **Metatile Definition Data Location**
   - What we know: Phase 1 decoder has Metatile.cs with TopLeft/TopRight/BottomLeft/BottomRight tile IDs, PaletteIndex, and CollisionType. The overworld screens.json contains metatile ID grids.
   - What's unclear: Whether metatile definitions are exported to a separate JSON file or if they need to be extracted from the sprite sheets. The output/ directory does not contain a metatiles.json.
   - Recommendation: Check if Phase 1 needs a patch to export metatile definitions as JSON. If not available, the definitions may need to be hardcoded or extracted from the tile PNG layout conventions. This is a potential blocker that should be resolved in Wave 0.

3. **Palette Data File**
   - What we know: Phase 1's PaletteSet.cs defines palette data with context (Overworld, Dungeon, Sprite). The CONTEXT.md mentions palettes.json in the output.
   - What's unclear: The output/ directory listing did not show a standalone palettes.json file. Palette data may be embedded in other files or may not have been exported.
   - Recommendation: Verify whether palettes.json exists or needs to be generated. If missing, may need to hardcode known NES Zelda palettes or add an export step to the decoder.

4. **Enemy Rendering in Phase 2**
   - What we know: Phase 2 includes PLAYER-04 (take damage from enemies) but full enemy AI is Phase 3.
   - What's unclear: Whether enemies should be visible but stationary, visible with simple back-and-forth movement, or invisible until Phase 3.
   - Recommendation: Render enemies as static sprites at their spawn positions using the sprites.png atlas. Apply simple contact damage when the player overlaps. No AI movement until Phase 3. This satisfies PLAYER-04 (damage + knockback) without prematurely implementing ENEMY-01/ENEMY-02.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.3 + FluentAssertions 8.9.0 |
| Config file | ZeldaGame.Tests/ZeldaGame.Tests.csproj (Wave 0) |
| Quick run command | `dotnet test ZeldaGame.Tests/ --filter "Category!=Integration" -x` |
| Full suite command | `dotnet test ZeldaGame.Tests/` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| RENDER-01 | Pixel buffer is 256x240x4 bytes, renders tiles at correct positions | unit | `dotnet test ZeldaGame.Tests/ --filter "PixelBufferTests" -x` | No -- Wave 0 |
| RENDER-02 | Game loop ticks at fixed 16.67ms timestep | unit | `dotnet test ZeldaGame.Tests/ --filter "GameLoopTests" -x` | No -- Wave 0 |
| RENDER-03 | RenderFrame produces ArraySegment with correct pixel data | unit | `dotnet test ZeldaGame.Tests/ --filter "RenderFrameTests" -x` | No -- Wave 0 |
| RENDER-04 | ScreenRenderer outputs correct pixels for known screen data | unit | `dotnet test ZeldaGame.Tests/ --filter "ScreenRendererTests" -x` | No -- Wave 0 |
| RENDER-05 | RoomRenderer outputs correct pixels for known dungeon room | unit | `dotnet test ZeldaGame.Tests/ --filter "RoomRendererTests" -x` | No -- Wave 0 |
| RENDER-06 | HUD renderer places elements in top 56 pixel rows | unit | `dotnet test ZeldaGame.Tests/ --filter "HudRendererTests" -x` | No -- Wave 0 |
| RENDER-07 | Scroll transition completes in 16 frames, shifts viewport correctly | unit | `dotnet test ZeldaGame.Tests/ --filter "ScrollTransitionTests" -x` | No -- Wave 0 |
| PLAYER-01 | Movement at 1.5px/frame with grid correction | unit | `dotnet test ZeldaGame.Tests/ --filter "PlayerMovementTests" -x` | No -- Wave 0 |
| PLAYER-02 | Collision prevents movement into solid metatiles | unit | `dotnet test ZeldaGame.Tests/ --filter "CollisionTests" -x` | No -- Wave 0 |
| PLAYER-03 | Cave/stair trigger tiles initiate scene transition | unit | `dotnet test ZeldaGame.Tests/ --filter "TriggerTileTests" -x` | No -- Wave 0 |
| PLAYER-04 | Damage applies knockback and invincibility frames | unit | `dotnet test ZeldaGame.Tests/ --filter "DamageTests" -x` | No -- Wave 0 |
| COMBAT-01 | Sword attack hitbox extends one tile in facing direction for 12 frames | unit | `dotnet test ZeldaGame.Tests/ --filter "SwordAttackTests" -x` | No -- Wave 0 |
| INPUT-01 | Key mappings produce correct input state | unit | `dotnet test ZeldaGame.Tests/ --filter "InputManagerTests" -x` | No -- Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test ZeldaGame.Tests/ --filter "Category!=Integration" -x`
- **Per wave merge:** `dotnet test ZeldaGame.Tests/`
- **Phase gate:** Full suite green before `/gsd:verify-work`

### Wave 0 Gaps
- [ ] `ZeldaGame.Tests/ZeldaGame.Tests.csproj` -- new test project creation
- [ ] `ZeldaGame.Tests/Engine/PixelBufferTests.cs` -- covers RENDER-01, RENDER-03
- [ ] `ZeldaGame.Tests/Engine/GameLoopTests.cs` -- covers RENDER-02
- [ ] `ZeldaGame.Tests/Game/Player/PlayerMovementTests.cs` -- covers PLAYER-01
- [ ] `ZeldaGame.Tests/Game/Player/CollisionTests.cs` -- covers PLAYER-02
- [ ] `ZeldaGame.Tests/Game/Player/PlayerCombatTests.cs` -- covers COMBAT-01, PLAYER-04
- [ ] `ZeldaGame.Tests/Engine/InputManagerTests.cs` -- covers INPUT-01
- [ ] Framework install: `dotnet new xunit -n ZeldaGame.Tests -f net10.0` -- no test infrastructure exists yet

## Sources

### Primary (HIGH confidence)
- [Microsoft Learn: JSImport/JSExport interop with Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/javascript-interoperability/import-export-interop?view=aspnetcore-10.0) -- JSImport/JSExport API, AllowUnsafeBlocks requirement, module loading pattern
- [Microsoft Learn: JSImport/JSExport type mappings](https://learn.microsoft.com/en-us/aspnet/core/client-side/dotnet-interop/?view=aspnetcore-10.0) -- Type mapping table showing ArraySegment<byte> -> MemoryView (zero-copy), byte[] -> Array (with copy)
- [Microsoft Learn: JS interop performance best practices](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/javascript-interoperability?view=aspnetcore-10.0) -- Performance guidance for Blazor JS interop
- [Red Candle: Legend of Zelda Technical Information](https://redcandle.us/Legend_of_Zelda/Technical_Information) -- NES Zelda movement mechanics: 4 ticks/frame, subpixel positioning, 8px grid, knockback at 1px/tick
- Phase 1 source code: ScreenLayout.cs, RoomLayout.cs, Metatile.cs, NesPalette.cs, PaletteSet.cs, PatternTable.cs, JsonExporter.cs

### Secondary (MEDIUM confidence)
- [Troy Gilbert: Deconstructing Zelda - Movement Mechanics](https://troygilbert.com/deconstructing-zelda/movement-mechanics/) -- Grid alignment, direction constraints, auto-correction behavior
- [PacManBlazor (GitHub)](https://github.com/SteveDunn/PacManBlazor) -- Proof that Blazor WASM can run games at 60fps with canvas interop; 16ms frame budget feasibility
- [Scott Harden: Blazor Canvas Animated Graphics](https://swharden.com/blog/2021-01-07-blazor-canvas-animated-graphics/) -- requestAnimationFrame + DotNetObjectReference pattern (older IJSRuntime approach)

### Tertiary (LOW confidence)
- WebSearch on Blazor WASM direct memory access patterns -- general community consensus that `putImageData` with pixel buffer is the correct approach for game rendering

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH -- .NET 10 Blazor WASM is the locked decision, JSImport/JSExport verified via official MS docs
- Architecture: HIGH -- Pixel buffer + putImageData is a proven pattern (PacManBlazor, Wolfenstein Blazor); state machine is well-understood
- Pitfalls: HIGH -- Interop performance cliff and type mapping (copy vs zero-copy) verified from official type mapping docs
- NES mechanics: MEDIUM -- Movement speed, grid alignment from community reverse-engineering docs (Red Candle, Troy Gilbert); well-established but not official
- Data integration: MEDIUM -- Phase 1 JSON structure verified from actual output files, but metatile definitions and palette export may have gaps

**Research date:** 2026-03-25
**Valid until:** 2026-04-25 (stable -- .NET 10 is released, NES mechanics are fixed)
