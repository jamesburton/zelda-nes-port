# Architecture Patterns

**Domain:** NES ROM Decoder + Blazor WebAssembly Game Recreation
**Researched:** 2026-03-25

## System Overview

Two distinct applications sharing a common data format:

```
                    zelda.nes (128KB ROM)
                          |
                    [ZeldaDecoder CLI]
                     /           \
              JSON files      PNG sprite sheets
                     \           /
                  [ZeldaDecoder.Core]
                   (shared models)
                          |
                   [ZeldaGame WASM]
                    /     |      \
              Renderer  Engine  Audio
                  |       |       |
              Canvas   Game     Web Audio
              (JS)    Loop(C#)  API (JS)
```

## Component Boundaries

### Decoder Components

| Component | Responsibility | Communicates With |
|-----------|---------------|-------------------|
| `Rom/RomParser` | Read iNES header, extract 8 PRG banks as byte arrays | RomParser -> all extractors |
| `Tiles/TileDecoder` | Decode 2bpp NES tiles (16 bytes -> 8x8 pixels), apply palettes | RomParser, PaletteTable |
| `Tiles/PaletteTable` | NES system palette (64 colors) + ROM-specific palette assignments | TileDecoder, SpriteSheetExporter |
| `Maps/OverworldExtractor` | Decode column-compressed overworld (128 screens, 150 columns) | RomParser, models |
| `Maps/DungeonExtractor` | Decode dungeon rooms (42 templates), both quest layouts | RomParser, models |
| `Enemies/EnemyExtractor` | Extract enemy type tables, placement data, stat tables | RomParser, models |
| `Items/ItemExtractor` | Extract item data, shop inventories, cave contents | RomParser, models |
| `Audio/MusicExtractor` | Extract music pointers and note data sequences | RomParser, models |
| `Output/JsonExporter` | Serialize all models to JSON using source generators | All extractors |
| `Output/SpriteSheetExporter` | Render tile data into organized PNG sprite sheets | TileDecoder, ImageSharp |

### Game Engine Components

| Component | Responsibility | Communicates With |
|-----------|---------------|-------------------|
| `Engine/GameLoop` | Fixed-timestep update loop (60fps), state management | All engine components |
| `Engine/GameState` | Current game state machine (title, overworld, dungeon, pause, game over) | GameLoop, all systems |
| `Engine/World` | Manages screen data, current screen, adjacent screen lookup | GameState, Renderer |
| `Rendering/FrameBuffer` | 256x240 RGBA byte array, pixel-level compositing operations | Renderer, JS interop |
| `Rendering/TileRenderer` | Draws background tiles from decoded tile data into frame buffer | FrameBuffer, World |
| `Rendering/SpriteRenderer` | Draws sprites (player, enemies, items, projectiles) with priority/flipping | FrameBuffer |
| `Rendering/HudRenderer` | Draws top status bar (hearts, items, minimap) | FrameBuffer, GameState |
| `Rendering/TransitionRenderer` | Screen scroll transitions (push-scroll effect) | FrameBuffer, TileRenderer |
| `Engine/Physics` | Movement, collision detection (tile-based + sprite-based) | World, Entities |
| `Engine/Entities/Player` | Player state, movement, sword, item usage, health | Physics, Input, GameState |
| `Engine/Entities/EnemyManager` | Spawns/despawns enemies per screen, runs AI per enemy type | World, Physics |
| `Engine/Entities/ProjectileManager` | Boomerang, arrows, sword beams, enemy projectiles | Physics, Player, EnemyManager |
| `Engine/Items/ItemSystem` | Item pickup, inventory management, item gating logic | Player, GameState |
| `Engine/Dungeons/DungeonManager` | Door states, key tracking, map/compass, triforce collection | World, GameState |
| `Input/InputManager` | Keyboard state polling (not event-driven) for game-appropriate input | JS interop, GameLoop |
| `Audio/AudioManager` | Coordinates music tracks and SFX, sends commands to JS audio layer | JS interop, GameState |

### JavaScript Modules (thin layer)

| Module | Responsibility | Communicates With |
|--------|---------------|-------------------|
| `renderer.js` | Owns canvas element, receives pixel buffer, calls putImageData | C# FrameBuffer via interop |
| `gameloop.js` | requestAnimationFrame loop, calls C# GameLoop.Tick() | C# GameLoop via [JSInvokable] |
| `audio.js` | Web Audio API: oscillators, gain nodes, AudioWorklet for synthesis | C# AudioManager via interop |
| `input.js` | Captures keyboard events, exposes state array to C# | C# InputManager via interop |

## Data Flow

### Decoder Pipeline (build-time, runs once)

```
1. Read zelda.nes file (128KB)
2. Parse iNES header (16 bytes) -> mapper=1, prg_banks=8, chr_banks=0
3. Extract 8 x 16KB PRG banks into byte arrays
4. For each bank, extract data by known offsets:
   - Bank 0-1: Tile pattern data -> TileDecoder -> PNG sheets
   - Bank 2: Sprite data (Link, items, text) -> TileDecoder -> PNG sheets
   - Bank 3: Dungeon graphics -> TileDecoder -> PNG sheets
   - Bank 5 ($14000-$17FFF): Overworld map columns/screens -> JSON
   - Bank 6 ($18000-$1BFFF): Enemy/item/dungeon data tables -> JSON
   - Bank 7 ($1C000-$1FFFF): Code + palette/music data -> JSON
5. Write output:
   - data/tiles/*.png (sprite sheets per bank/category)
   - data/overworld.json (128 screens with tile references)
   - data/dungeons.json (9 dungeons x 2 quests)
   - data/enemies.json (types, stats, placement)
   - data/items.json (items, shops, caves)
   - data/palettes.json (all palette tables)
   - data/audio.json (music sequences, SFX definitions)
```

### Game Frame Loop (runtime, every 16.67ms)

```
1. JS: requestAnimationFrame fires -> calls C# GameLoop.Tick(timestamp)
2. C#: InputManager.Poll() -> read keyboard state from JS shared buffer
3. C#: GameState.Update(input, deltaTime)
   - If overworld: update player, enemies, projectiles, check transitions
   - If dungeon: same + door/key/push-block logic
   - If transitioning: advance scroll animation
   - If paused: handle menu input
4. C#: FrameBuffer.Clear()
5. C#: TileRenderer.Draw(currentScreen) -> write background tiles to buffer
6. C#: SpriteRenderer.Draw(entities) -> composite sprites with priority
7. C#: HudRenderer.Draw(gameState) -> write status bar
8. C#: Push FrameBuffer.Pixels (byte[]) to JS via single interop call
9. JS: Create ImageData from buffer, putImageData to canvas
```

### Input Flow

```
JS: keydown/keyup -> update typed array in JS memory
C#: InputManager.Poll() reads shared memory (no interop call needed per key)
C#: Returns InputState { Up, Down, Left, Right, A, B, Start, Select }
```

## Patterns to Follow

### Pattern 1: Fixed-Timestep Game Loop

**What:** Separate update rate from render rate. Game logic always advances at 60fps regardless of actual frame rate.

**When:** Always. This is non-negotiable for NES-accurate timing.

**Example:**
```csharp
public class GameLoop
{
    private const double TargetFrameTime = 1000.0 / 60.0; // 16.67ms
    private double _accumulator;
    private double _lastTimestamp;

    [JSInvokable]
    public void Tick(double timestamp)
    {
        double delta = timestamp - _lastTimestamp;
        _lastTimestamp = timestamp;
        _accumulator += delta;

        while (_accumulator >= TargetFrameTime)
        {
            Update(); // Fixed-step game logic
            _accumulator -= TargetFrameTime;
        }

        Render(); // Render current state
    }
}
```

### Pattern 2: Pixel Buffer Push (One Interop Call Per Frame)

**What:** Build entire frame in C# byte array, push to JS in one call.

**When:** Every frame render. This is the critical performance pattern.

**Example:**
```csharp
public class FrameBuffer
{
    public const int Width = 256;
    public const int Height = 240;
    public byte[] Pixels = new byte[Width * Height * 4]; // RGBA

    public void SetPixel(int x, int y, byte r, byte g, byte b)
    {
        int offset = (y * Width + x) * 4;
        Pixels[offset] = r;
        Pixels[offset + 1] = g;
        Pixels[offset + 2] = b;
        Pixels[offset + 3] = 255;
    }
}
```

```javascript
// renderer.js
export function pushFrame(pixelBuffer) {
    const imageData = new ImageData(
        new Uint8ClampedArray(pixelBuffer), 256, 240
    );
    ctx.putImageData(imageData, 0, 0);
}
```

### Pattern 3: State Machine for Game Screens

**What:** Top-level state machine governs which systems are active.

**When:** Managing transitions between title, overworld, dungeon, pause, inventory, game over.

**Example:**
```csharp
public enum GameScreen { Title, FileSelect, Overworld, Dungeon,
                          Inventory, GameOver, DeathAnimation }

public class GameState
{
    public GameScreen CurrentScreen { get; private set; }

    public void Update(InputState input, double dt)
    {
        switch (CurrentScreen)
        {
            case GameScreen.Overworld:
                _overworldState.Update(input, dt);
                if (_overworldState.EnteredCave)
                    TransitionTo(GameScreen.Dungeon);
                break;
            // ...
        }
    }
}
```

### Pattern 4: Entity-Component for Game Objects

**What:** Entities (player, enemies, projectiles) composed of behavior components rather than deep inheritance.

**When:** Managing diverse enemy types that share some behaviors but differ in others.

**Example:**
```csharp
public class Enemy
{
    public Position Position { get; set; }
    public Sprite Sprite { get; set; }
    public Health Health { get; set; }
    public IMovementPattern Movement { get; set; } // Chase, Patrol, Random, etc.
    public IAttackPattern Attack { get; set; }     // Contact, Projectile, etc.
    public CollisionBox Hitbox { get; set; }
}
```

### Pattern 5: Lookup Tables Over Computation

**What:** Pre-computed lookup tables for NES-style data (palettes, collision maps, sine tables).

**When:** Any repeated computation that the NES would have done via ROM tables.

**Why:** The original game used ROM lookup tables extensively. Recreating this pattern is both faithful and performant.

## Anti-Patterns to Avoid

### Anti-Pattern 1: Per-Shape Canvas Interop

**What:** Calling canvas.fillRect(), canvas.drawImage(), etc. from C# for each tile/sprite.

**Why bad:** Each call crosses the JS interop boundary. A single NES frame has ~500+ tiles + sprites. 500 interop calls per frame at 60fps = 30,000 calls/second = guaranteed frame drops.

**Instead:** Build entire frame in C# byte array, push once via putImageData.

### Anti-Pattern 2: Blazor Component Re-renders for Game State

**What:** Using Blazor's component rendering (@bind, StateHasChanged) for game objects.

**Why bad:** Blazor's virtual DOM diffing is designed for UI, not 60fps game rendering. Each StateHasChanged triggers DOM reconciliation -- catastrophically slow for a game loop.

**Instead:** Bypass Blazor rendering entirely for the game canvas. Use a single `<canvas>` element. Only use Blazor components for non-game UI (settings menu, file upload).

### Anti-Pattern 3: Async Everything

**What:** Making game loop methods async, awaiting interop calls in the hot path.

**Why bad:** Async state machines add overhead. The game loop must complete in <16ms. Awaiting JS interop in the middle of an update creates unpredictable timing.

**Instead:** Use synchronous [JSImport]/[JSExport] where possible. Batch async operations (like audio commands) and flush once per frame.

### Anti-Pattern 4: Deep Inheritance for Enemies

**What:** Octorok extends WalkingEnemy extends Enemy extends Entity extends GameObject.

**Why bad:** NES enemies share some behaviors but combine them differently. Deep inheritance creates rigid hierarchies that don't model the actual variety well.

**Instead:** Composition with behavior interfaces (IMovementPattern, IAttackPattern). Each enemy type is configured with its specific combination.

## Scalability Considerations

| Concern | This Project | Future Platforms (TS/Godot/Unity) |
|---------|-------------|-----------------------------------|
| Data format | JSON + PNG from decoder | Same JSON + PNG consumed by all platforms |
| Game logic | C# in Blazor WASM | Must be reimplemented per platform (different languages) |
| Rendering | Custom pixel buffer | Each platform uses its native rendering |
| Audio | Web Audio API via JS | Platform-specific audio APIs |

The decoder is the shared investment. Game logic must be reimplemented per platform, but the data format ensures consistency. Consider documenting game logic rules (timing tables, AI behaviors) in the JSON output so other platforms can reference them.

## Sources

- [PacManBlazor Architecture](https://github.com/SteveDunn/PacManBlazor) - Proven Blazor game pattern: 3 canvases, requestAnimationFrame, JS-drives-C# loop
- [Blazor JS Interop Performance](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/javascript-interoperability?view=aspnetcore-10.0) - Official guidance on minimizing interop overhead
- [Computer Archaeology - Zelda Hardware](https://www.computerarcheology.com/NES/Zelda/Hardware.html) - Bank layout, VRAM organization
- [NESdev Wiki - MMC1](https://www.nesdev.org/wiki/MMC1) - Memory mapper architecture
- [Blazor Game Development (David Guida)](https://www.davidguida.net/blazor-and-2d-game-development-part-1-intro/) - Game loop patterns in Blazor
- [Draw Animated Graphics in Blazor](https://swharden.com/blog/2021-01-07-blazor-canvas-animated-graphics/) - Pixel buffer approach
