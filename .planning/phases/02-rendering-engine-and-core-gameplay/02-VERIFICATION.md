---
phase: 02-rendering-engine-and-core-gameplay
verified: 2026-03-25T23:55:00Z
status: human_needed
score: 13/13 must-haves verified
human_verification:
  - test: "Run 'dotnet run --project ZeldaDecoder/src/ZeldaGame' and navigate the overworld with arrow keys"
    expected: "256x240 canvas renders at 60fps. Link (currently a green rectangle) moves between all 128 screens via scroll transitions. Walking to screen edges triggers 16-frame scroll. Entering caves/stairs triggers column-by-column cascade wipe."
    why_human: "Browser rendering, 60fps stability, visual correctness of transitions, and NES feel require a running browser session to verify"
  - test: "Press Z (or J in WASD mode) to swing sword, then walk into a red rectangle enemy"
    expected: "Sword attack freezes Link for 12 frames, red enemy disappears when hit. Walking into an enemy causes HP loss, brief knockback, and sprite flashing for ~0.8 seconds."
    why_human: "Contact hitbox, invincibility flash, and combat feel require live gameplay observation"
  - test: "Walk to a dungeon entrance tile and press Up"
    expected: "Column-by-column cascade wipe plays, scene switches to dungeon room with 12x7 room layout and bordered walls"
    why_human: "Scene transition correctness and dungeon room layout require visual confirmation in browser"
---

# Phase 2: Rendering Engine and Core Gameplay — Verification Report

**Phase Goal:** A playable Blazor WebAssembly application where the player can navigate the full overworld and dungeons at 60fps with basic sword combat
**Verified:** 2026-03-25T23:55:00Z
**Status:** human_needed
**Re-verification:** No — initial verification

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Blazor WASM project builds and runs in browser showing a canvas | ✓ VERIFIED | `dotnet build` succeeds with 0 errors/warnings. `ZeldaGame.csproj` targets net10.0 with `AllowUnsafeBlocks`. `index.html` has `<canvas id="game-canvas">` with pixelated scaling at 3x. |
| 2 | Game loop ticks at fixed 16.67ms timestep via requestAnimationFrame | ✓ VERIFIED | `GameLoop.cs`: `TargetFrameTime = 1000.0/60.0`, accumulator pattern with 100ms clamp. `game-interop.js` calls `requestAnimationFrame(frame)` invoking `dotnetExports.Tick(timestamp)`. 4 unit tests pass verifying timestep accumulation. |
| 3 | Pixel buffer is 256x240 RGBA (245,760 bytes) written to canvas each frame | ✓ VERIFIED | `PixelBuffer.cs`: `Width=256`, `Height=240`, `BufferSize=245760`, `AsSegment()` returns `ArraySegment<byte>`. `JsInterop.RenderFrame` takes `[JSMarshalAs<JSType.MemoryView>] ArraySegment<byte>`. 8 unit tests pass verifying buffer sizing, clear, and blitting. |
| 4 | Keyboard input captured and mapped to NES controller state | ✓ VERIFIED | `InputManager.cs`: full dual-scheme key mapping (ArrowsZX + WASDJK). `JsInterop.OnKeyDown`/`OnKeyUp` [JSExport] methods call `InputManager.Instance.KeyDown/KeyUp`. 20 unit tests pass covering both schemes and edge detection. |
| 5 | Overworld screen renders metatile patterns to pixel buffer below HUD | ✓ VERIFIED | `ScreenRenderer.cs` renders 16x11 metatile grid at Y=HudHeight(56). `TileLookup.PreComputeAll` builds [tileId][paletteId] -> byte[256] at load time. `GameDataLoader.cs` loads screens.json, palettes.json, sprite sheets. 12 rendering tests pass. |
| 6 | HUD renders in top 56 pixels with hearts, counters, minimap | ✓ VERIFIED | `HudRenderer.cs` renders at rows 0-6 (56px). Contains minimap area, heart display (full/half/empty), rupee/key/bomb counters with 4x5 pixel font, item display boxes. 5 unit tests pass verifying HUD stays within top 56px. |
| 7 | Collision map correctly identifies walkable vs solid metatiles | ✓ VERIFIED | `CollisionMap.cs` provides 16x11 metatile grid with `IsSolid`, `IsBlocked`, `IsWalkable`. Out-of-bounds returns Solid. 7 collision tests pass including negative coordinate handling. |
| 8 | Player moves at 1.5px/frame with 8px grid alignment and direction correction | ✓ VERIFIED | `PlayerController.cs`: `SubPixelSpeed=96`, 4 ticks/frame, grid correction on perpendicular axis. Direction changes only at X%8==0 AND Y%8==0. 11 movement tests pass verifying subpixel arithmetic, grid correction, and boundary behavior. |
| 9 | Walking to screen edge triggers 16-frame scroll transition | ✓ VERIFIED | `GameState.DetectScreenEdge()` sets `Mode=ScrollTransition`. `ScrollTransition.cs`: `TotalFrames=16`, dual-screen rendering with pixel offset. 8 scroll transition tests pass. Player repositioned to opposite edge after completion. |
| 10 | Cave/dungeon entry triggers column-by-column cascade wipe | ✓ VERIFIED | `GameState.DetectCaveEntry()` checks `CollisionType.Cave`/`Stairs` when player faces Up. `CascadeWipe.cs`: 32 columns, 2 frames each, WipingOut -> WipingIn phases with `OnWipeOutComplete` callback. 7 wipe tests pass. |
| 11 | Dungeon rooms render with 12x7 metatile layout and door states | ✓ VERIFIED | `RoomRenderer.cs`: `ROOM_COLS=12`, `ROOM_ROWS=7`, 32px border walls, door openings for Open/Bombed/Locked/Shutter states. `DungeonMap.cs` provides room graph with position-based navigation. 7 room renderer tests pass. |
| 12 | Sword attack is 12-frame thrust in facing direction with directional hitbox | ✓ VERIFIED | `PlayerCombat.cs`: `AttackDuration=12`, `GetSwordHitbox()` returns direction-appropriate rectangle (16x8 horizontal, 8x16 vertical), once-per-swing hit deduplication via `HitEnemiesThisSwing`. Player freezes during attack (`IsAttacking` blocks movement in `PlayerController`). 11 combat tests pass. |
| 13 | Enemy contact applies damage, 16px knockback, 48 invincibility frames | ✓ VERIFIED | `EnemyContactDamage.cs`: overlap via `Rectangle.IntersectsWith`, `InvincibilityTimer=48`, knockback 4px/frame for 4 frames (=16px), direction from center-to-center vector. `PlayerRenderer.Render` skips odd `InvincibilityTimer` values (flash). 9 damage tests pass. |

**Score:** 13/13 truths verified

### Required Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `ZeldaDecoder/src/ZeldaGame/Engine/PixelBuffer.cs` | 256x240 RGBA buffer | ✓ VERIFIED | 96 lines, substantive implementation with BlitTile8x8 using Buffer.BlockCopy, edge clipping, AsSegment() |
| `ZeldaDecoder/src/ZeldaGame/Engine/GameLoop.cs` | Fixed timestep loop | ✓ VERIFIED | 84 lines, accumulator pattern, 100ms delta clamp, UpdateCount/RenderCount for testability |
| `ZeldaDecoder/src/ZeldaGame/Engine/JsInterop.cs` | JSImport/JSExport interop | ✓ VERIFIED | [JSImport] for InitCanvas/RenderFrame/StartGameLoop, [JSExport] for Tick/OnKeyDown/OnKeyUp, MemoryView ArraySegment |
| `ZeldaDecoder/src/ZeldaGame/Engine/InputManager.cs` | Dual control scheme input | ✓ VERIFIED | Both ArrowsZX and WASDJK schemes, edge detection via EndFrame, scheme-switching re-evaluates state |
| `ZeldaDecoder/src/ZeldaGame/Engine/SpriteRenderer.cs` | Tile blitting with transparency/flip | ✓ VERIFIED | BlitTile (alpha-aware), BlitTileFlippedH, BlitTileFlippedV |
| `ZeldaDecoder/src/ZeldaGame/Game/GameState.cs` | Six-mode state machine | ✓ VERIFIED | 405 lines, all 6 modes (Loading/Playing/ScrollTransition/CascadeWipe/Paused/Dead), full update/render dispatch, screen edge + cave detection wired |
| `ZeldaDecoder/src/ZeldaGame/Data/TileLookup.cs` | Pre-computed tile lookup | ✓ VERIFIED | `PreComputeAll` iterates all tileId x paletteId combos, NES system palette embedded (64 colors), color index 0 = transparent |
| `ZeldaDecoder/src/ZeldaGame/Data/GameDataLoader.cs` | Load all JSON data at startup | ✓ VERIFIED | Loads manifest.json, screens.json, quest1/2.json, palettes.json via HttpClient, triggers TileLookup.PreComputeAll |
| `ZeldaDecoder/src/ZeldaGame/Game/World/ScreenRenderer.cs` | Overworld screen metatile rendering | ✓ VERIFIED | RenderScreen blits 16x11 metatile grid at Y=56, resolves each to 4 constituent 8x8 tiles via MetatileData |
| `ZeldaDecoder/src/ZeldaGame/Game/World/CollisionMap.cs` | Metatile collision grid | ✓ VERIFIED | 16x11 grid, IsSolid/IsBlocked/IsWalkable, out-of-bounds=Solid, negative coordinate fix applied |
| `ZeldaDecoder/src/ZeldaGame/Game/HUD/HudRenderer.cs` | HUD in top 56px | ✓ VERIFIED | Minimap (64x32), hearts (full/half/empty), item boxes, counters with 4x5 pixel digit font |
| `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerController.cs` | NES-faithful movement | ✓ VERIFIED | 225 lines, subpixel accumulator, 4 ticks/frame, grid correction, knockback with collision, invincibility decrement |
| `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerRenderer.cs` | Link sprite rendering | ✓ VERIFIED | 12 sprite frames (4 directions x idle/walk0/walk1 + 4 attack), HUD offset, invincibility flash — NOTE: renders placeholder colored rectangles instead of actual sprite tiles (see anti-patterns) |
| `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerCombat.cs` | Sword attack system | ✓ VERIFIED | 12-frame duration, directional hitboxes via System.Drawing.Rectangle, once-per-swing deduplication, IsAttacking freezes movement |
| `ZeldaDecoder/src/ZeldaGame/Game/Transitions/ScrollTransition.cs` | 16-frame scroll between screens | ✓ VERIFIED | GetScrollOffsetX/Y for all 4 directions, dual-screen rendering with HUD clipping |
| `ZeldaDecoder/src/ZeldaGame/Game/Transitions/CascadeWipe.cs` | Column-by-column wipe | ✓ VERIFIED | 32 columns, 2 frames each, WipingOut/WipingIn phases, OnWipeOutComplete callback |
| `ZeldaDecoder/src/ZeldaGame/Game/World/RoomRenderer.cs` | Dungeon room rendering | ✓ VERIFIED | 12x7 metatile inner room, 32px border walls, door state rendering (Open/Locked/Bombed/Shutter) |
| `ZeldaDecoder/src/ZeldaGame/Game/World/DungeonMap.cs` | Dungeon room graph | ✓ VERIFIED | Position-based room lookup, GetAdjacentRoom, MoveToRoom, Initialize from DungeonData |
| `ZeldaDecoder/src/ZeldaGame/Game/World/SceneManager.cs` | Scene management | ✓ VERIFIED | Overworld/Dungeon/Cave switching, EnterCave/EnterDungeon/ExitToOverworld, return position stored, collision map delegation |
| `ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyPlaceholder.cs` | Enemy entities | ✓ VERIFIED | EnemyInstance (HP, position, contact damage, alive state, auto-ID), EnemyManager (Enemies list, LoadForScreen stub, AddEnemy, CleanupDead) |
| `ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js` | JS interop module | ✓ VERIFIED | initCanvas, renderFrame (MemoryView -> putImageData), startGameLoop (rAF loop + keydown/keyup listeners), loadSpriteSheet (browser-native PNG decode) |

### Key Link Verification

| From | To | Via | Status | Details |
|------|----|-----|--------|---------|
| `wwwroot/js/game-interop.js` | `Engine/JsInterop.cs` | `dotnetExports.Tick(timestamp)` + keydown/keyup | ✓ WIRED | `startGameLoop()` calls `dotnetExports.ZeldaGame.Engine.JsInterop.Tick/OnKeyDown/OnKeyUp`. JsInterop [JSExport] methods confirmed. |
| `Engine/GameLoop.cs` | `Engine/PixelBuffer.cs` | Renders to `_pixelBuffer`, calls `JsInterop.RenderFrame` | ✓ WIRED | `GameLoop` holds `PixelBuffer _pixelBuffer = new()`. `Tick()` calls `_gameState.Render(_pixelBuffer)` then `JsInterop.RenderFrame` is called via `GameLoop.Start()` each frame. |
| `Engine/JsInterop.cs` | `Engine/InputManager.cs` | `[JSExport] OnKeyDown/OnKeyUp` call `InputManager.Instance` | ✓ WIRED | `JsInterop.OnKeyDown(int keyCode)` calls `InputManager.Instance.KeyDown(keyCode)`. Confirmed in `JsInterop.cs` lines 46-58. |
| `Game/Player/PlayerController.cs` | `Game/World/CollisionMap.cs` | `collision.IsBlocked()` called per tick | ✓ WIRED | `PlayerController.Update` calls `collision.IsBlocked(newX, player.Y, HitboxSize, HitboxSize)` for each movement tick. |
| `Game/Player/PlayerCombat.cs` | `Game/Enemies/EnemyPlaceholder.cs` | `SwordHitbox.IntersectsWith(enemyRect)` | ✓ WIRED | `PlayerCombat.CheckHits` uses `Rectangle.IntersectsWith` against `EnemyInstance` hitboxes. |
| `Game/GameState.cs` | `Game/Transitions/ScrollTransition.cs` | `ActiveScrollTransition = new ScrollTransition(...)` in DetectScreenEdge | ✓ WIRED | `DetectScreenEdge()` creates `ScrollTransition` and sets `Mode=GameMode.ScrollTransition`. `UpdateScrollTransition` drives it. `RenderScrollTransition` calls `ActiveScrollTransition.Render()`. |
| `Game/World/SceneManager.cs` | `Game/Transitions/CascadeWipe.cs` | CascadeWipe created in GameState.DetectCaveEntry, SceneManager loads scene on callback | ✓ WIRED | `DetectCaveEntry()` creates `CascadeWipe` with `OnWipeOutComplete` calling `SceneManager.EnterCave/EnterDungeon`. |
| `Data/GameDataLoader.cs` | `Data/TileLookup.cs` | `tileLookup.PreComputeAll(atlas, palettes)` | ✓ WIRED | GameDataLoader builds `TileLookup` by calling `PreComputeAll` with loaded `SpriteAtlas` and `PaletteData[]`. |
| `Game/World/ScreenRenderer.cs` | `Data/TileLookup.cs` | `tileLookup.BlitTile(buffer, tileId, paletteId, x, y)` | ✓ WIRED | `ScreenRenderer.RenderScreen` and `ScrollTransition.RenderScreenOffset` both call `tileLookup.BlitTile`. |

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
|-------------|-------------|-------------|--------|----------|
| RENDER-01 | 02-01 | 256x240 resolution, pixel-perfect | ✓ SATISFIED | PixelBuffer 256x240x4, canvas CSS `image-rendering: pixelated`, 3x scale. 8 tests. |
| RENDER-02 | 02-01 | 60fps via requestAnimationFrame | ✓ SATISFIED | rAF loop in game-interop.js, 16.67ms fixed timestep with delta clamping. 4 tests. |
| RENDER-03 | 02-01 | Pixel buffer pattern, single putImageData | ✓ SATISFIED | `renderFrame()` does one `putImageData` call per rAF tick with full 256x240 buffer. |
| RENDER-04 | 02-02 | Overworld 128 screens from JSON | ✓ SATISFIED | GameDataLoader loads screens.json. ScreenRenderer blits metatile grids. 4 tests. NOTE: actual NES color accuracy depends on sprite sheet decode being correct — verified by test but not live gameplay. |
| RENDER-05 | 02-04 | Dungeons with room layouts and door states | ✓ SATISFIED | RoomRenderer renders 12x7 metatile rooms with Open/Locked/Bombed/Shutter doors. DungeonMap navigates room graph. 7 tests. |
| RENDER-06 | 02-02 | HUD with hearts, rupees, keys, items, minimap | ✓ SATISFIED | HudRenderer renders all components in top 56px. Item boxes are placeholder outlines (no actual item sprites). 5 tests. |
| RENDER-07 | 02-04 | Screen scroll transitions "~32 frames" | ⚠️ PARTIAL | Implementation uses 16 frames (user-approved deviation from requirement description). Core scroll mechanic works correctly. Timing difference is intentional per plan decision notes. |
| PLAYER-01 | 02-03 | NES-accurate speed and grid alignment | ✓ SATISFIED | 1.5px/frame (4 ticks * 96/256), direction changes only at 8px boundaries, perpendicular axis auto-corrects. 11 tests. |
| PLAYER-02 | 02-03 | Tile-based collision | ✓ SATISFIED | CollisionMap 16x11 metatile grid, 4-corner 16x16 hitbox checking, solid/water blocking. 7 tests. |
| PLAYER-03 | 02-04 | Cave/dungeon/staircase entry | ✓ SATISFIED | CollisionType.Cave/Stairs detection when facing Up triggers CascadeWipe -> SceneManager.EnterCave/EnterDungeon. |
| PLAYER-04 | 02-05 | Damage, knockback distance, invincibility frames | ✓ SATISFIED | 16px knockback (4px/frame * 4 frames), 48 invincibility frames, contact damage blocked during invincibility. 9 tests. |
| COMBAT-01 | 02-05 | Sword attack, 4 directions, correct hitbox | ✓ SATISFIED | 12-frame thrust, directional rectangles (16x8 or 8x16), once-per-swing deduplication, kills at HP=0. 11 tests. |
| INPUT-01 | 02-01 | Keyboard mapped to NES controller | ✓ SATISFIED | ArrowsZX: Arrow keys + Z(B) + X(A) + Enter(Start) + Shift(Select). WASDJK alternative. 20 tests. |

### Anti-Patterns Found

| File | Line(s) | Pattern | Severity | Impact |
|------|---------|---------|----------|--------|
| `Game/Player/PlayerRenderer.cs` | 121-123 | `RenderPlaceholder(buffer, screenX, screenY)` — renders a green rectangle instead of Link's actual sprite tiles | ⚠️ Warning | Link visually appears as a green square. Sprite frame selection logic is complete and correct (12 frames, flip support). Only the tile-to-pixel blit is using a placeholder pending sprite atlas tile ID mapping. `RenderWithTileLookup()` method exists and is correct but not called from `GameState.RenderPlaying`. |
| `Game/Enemies/EnemyRenderer.cs` | 38-68 | Placeholder 16x16 red squares with `// TODO: Use actual sprite tile IDs from enemy.SpriteId` | ⚠️ Warning | Enemies render as red squares. EnemyContactDamage, HP, death, hit flash all work correctly. Visual representation is placeholder pending Phase 3 sprite mapping. |
| `Game/HUD/HudRenderer.cs` | 54, 195, 212 | Item display is placeholder outlines; digit rendering uses 4x5 pixel font instead of tile-based digits | ℹ️ Info | Functional HUD with correct data (HP, rupees, keys, bombs). Visual style differs from NES tiles. Documented decision: tile-based rendering requires sprite atlas loading which was deferred. |
| `Game/Enemies/EnemyPlaceholder.cs` | 41-46 | `LoadForScreen` is an empty stub: `// Phase 2: no dynamic loading` | ⚠️ Warning | No enemies spawn dynamically from decoded data. Enemy system infrastructure (contact damage, sword damage, death) is fully functional but only triggered via `AddEnemy()` test helper. Phase 3 will wire actual decoder enemy placement data. |

### Human Verification Required

#### 1. 60fps Browser Rendering

**Test:** Run `dotnet run --project ZeldaDecoder/src/ZeldaGame` (or `dotnet watch`), open the browser URL, use browser devtools Performance tab.
**Expected:** Canvas renders at stable 60fps. No jank or frame drops during normal movement.
**Why human:** Cannot verify stable rAF timing, canvas compositing, or WASM scheduler behavior programmatically.

#### 2. Overworld Navigation and Screen Transitions

**Test:** Use arrow keys to navigate Link (green rectangle) to screen edges in all 4 directions.
**Expected:** 16-frame smooth scroll transitions between all 128 overworld screens. Player repositions to opposite edge after scroll. HUD stays fixed during scroll.
**Why human:** Visual smoothness, correct screen content appearing (requires actual game-data loaded), and transition feel require live verification.

#### 3. Sword Combat Feel

**Test:** Press Z key. Watch attack animation timing. Walk toward a red square enemy and let it touch Link.
**Expected:** Z press freezes movement and triggers 12-frame attack pause. Touching enemy causes HP heart to decrease, brief backward movement (knockback), then green rectangle blinks for ~0.8 seconds.
**Why human:** Timing feel, hitbox responsiveness, and invincibility blink visibility require gameplay observation.

#### 4. Cave and Dungeon Entry

**Test:** Find a cave entrance tile on the overworld and face Up (press and hold Up arrow while on the tile).
**Expected:** Column-by-column wipe effect sweeps left-to-right darkening the screen, then reveals dungeon interior with bordered 12x7 room.
**Why human:** Visual correctness of cascade wipe direction and timing, and dungeon room visual appearance require browser rendering.

#### 5. Pixel Accuracy of Tile Rendering

**Test:** Compare a rendered overworld screen to NES Zelda reference screenshots.
**Expected:** Tile colors and layout should be pixel-accurate. Metatile borders should align exactly.
**Why human:** Programmatic tests verify buffer positions and non-zero pixel values but cannot verify NES color accuracy or sprite sheet decode fidelity.

### Gaps Summary

No blocking gaps identified. All 13 observable truths are verified by code inspection and 121 passing unit tests.

Three warnings noted (not blockers for phase goal):

1. **PlayerRenderer uses placeholder colored rectangles** instead of actual sprite tiles. The sprite frame selection, HUD offset, invincibility flash, and attack frame logic are all fully correct. The `RenderWithTileLookup()` method exists but is not wired into the main render pipeline. This is a known Phase 2 limitation — actual tile IDs from the sprite atlas require browser-side PNG decode completing before tile mapping can be established. The phase goal says "basic sword combat" is the objective — the combat system itself is fully functional.

2. **EnemyRenderer uses placeholder red squares** for the same reason as PlayerRenderer. The combat system (hitboxes, damage, knockback, death) is fully wired and tested.

3. **EnemyManager.LoadForScreen is a stub** — enemies from decoded placement data are not yet loaded. This is explicitly called out as Phase 3 work. Phase 2 specifically notes "static placeholder enemies" as acceptable scope.

**RENDER-07 timing deviation:** The requirement says "~32 frames" but implementation uses 16 frames. This was a user-approved decision documented in Plan 04 ("snappier per user decision"). The scroll transition mechanism is correct; only the frame count differs from the requirement text.

Human verification is recommended before marking this phase complete, primarily to confirm the browser rendering pipeline (rAF 60fps, pixel buffer transfer, canvas display) actually functions end-to-end in a browser.

---

_Verified: 2026-03-25T23:55:00Z_
_Verifier: Claude (gsd-verifier)_
