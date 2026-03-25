---
phase: 02-rendering-engine-and-core-gameplay
plan: 01
subsystem: engine
tags: [blazor-wasm, canvas, pixel-buffer, game-loop, js-interop, input, requestAnimationFrame]

# Dependency graph
requires:
  - phase: 01-rom-decoder
    provides: "Solution structure, .NET 10 project conventions"
provides:
  - "PixelBuffer: 256x240 RGBA pixel buffer with tile blitting"
  - "GameLoop: Fixed 16.67ms timestep with accumulator pattern"
  - "JsInterop: JSImport/JSExport with MemoryView for zero-copy canvas rendering"
  - "InputManager: Dual control scheme keyboard input with edge detection"
  - "SpriteRenderer: Tile blitting with alpha transparency and flip support"
  - "GameState: Mode state machine (Loading, Playing, ScrollTransition, CascadeWipe, Paused, Dead)"
  - "game-interop.js: requestAnimationFrame loop, canvas init, putImageData, keyboard capture"
affects: [02-02, 02-03, 02-04, 02-05]

# Tech tracking
tech-stack:
  added: [Microsoft.AspNetCore.Components.WebAssembly, FluentAssertions 8.9.0]
  patterns: [JSImport/JSExport interop, MemoryView pixel transfer, fixed-timestep game loop, dual control scheme input]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Engine/PixelBuffer.cs
    - ZeldaDecoder/src/ZeldaGame/Engine/GameLoop.cs
    - ZeldaDecoder/src/ZeldaGame/Engine/JsInterop.cs
    - ZeldaDecoder/src/ZeldaGame/Engine/InputManager.cs
    - ZeldaDecoder/src/ZeldaGame/Engine/SpriteRenderer.cs
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs
    - ZeldaDecoder/src/ZeldaGame/Components/GameCanvas.razor
    - ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js
    - ZeldaDecoder/src/ZeldaGame/wwwroot/css/app.css
    - ZeldaDecoder/src/ZeldaGame/wwwroot/index.html
    - ZeldaDecoder/src/ZeldaGame/Program.cs
    - ZeldaDecoder/src/ZeldaGame/ZeldaGame.csproj
    - ZeldaDecoder/tests/ZeldaGame.Tests/Engine/PixelBufferTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Engine/GameLoopTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Engine/InputManagerTests.cs
  modified:
    - ZeldaDecoder/ZeldaDecoder.slnx

key-decisions:
  - "JSImport/JSExport with MemoryView ArraySegment for zero-copy pixel buffer transfer (not IJSRuntime)"
  - "InputManager uses backing-field setter to re-evaluate button state on scheme switch"
  - "GameLoop exposes UpdateCount/RenderCount for testability without browser context"

patterns-established:
  - "Engine namespace: ZeldaGame.Engine for all rendering and input infrastructure"
  - "Game namespace: ZeldaGame.Game for state machine and gameplay logic"
  - "PixelBuffer.AsSegment() for JS interop MemoryView transfer pattern"
  - "Static Instance pattern for GameLoop and InputManager (singleton access from JSExport)"

requirements-completed: [RENDER-01, RENDER-02, RENDER-03, INPUT-01]

# Metrics
duration: 7min
completed: 2026-03-25
---

# Phase 2 Plan 01: Engine Foundation Summary

**Blazor WASM rendering engine with 256x240 pixel buffer, fixed-timestep game loop, JSImport/JSExport canvas interop, and dual-scheme keyboard input**

## Performance

- **Duration:** 7 min
- **Started:** 2026-03-25T22:54:30Z
- **Completed:** 2026-03-25T23:01:32Z
- **Tasks:** 1 (TDD: RED + GREEN)
- **Files modified:** 16

## Accomplishments
- Blazor WASM project scaffolded targeting net10.0 with AllowUnsafeBlocks, added to ZeldaDecoder.slnx
- Full engine core: PixelBuffer (256x240x4=245,760 bytes), GameLoop (16.67ms fixed timestep with accumulator), JsInterop (JSImport/JSExport with MemoryView), InputManager (ArrowsZX + WASDJK), SpriteRenderer (alpha-transparent tile blitting with flip)
- GameState state machine with all six modes (Loading, Playing, ScrollTransition, CascadeWipe, Paused, Dead)
- 32 unit tests passing: PixelBuffer sizing/clear/blit/clipping, GameLoop timestep/clamping/render counting, InputManager dual schemes/edge detection/scheme switching

## Task Commits

Each task was committed atomically (TDD flow):

1. **Task 1 RED: Failing tests** - `3114763` (test)
2. **Task 1 GREEN: Engine implementation** - `98a6fd7` (feat)

## Files Created/Modified
- `ZeldaDecoder/src/ZeldaGame/ZeldaGame.csproj` - Blazor WASM project with AllowUnsafeBlocks
- `ZeldaDecoder/src/ZeldaGame/Program.cs` - Host builder with JSHost.ImportAsync for game-interop module
- `ZeldaDecoder/src/ZeldaGame/Engine/PixelBuffer.cs` - 256x240 RGBA buffer with Clear, SetPixel, BlitTile8x8
- `ZeldaDecoder/src/ZeldaGame/Engine/GameLoop.cs` - Fixed timestep loop with accumulator, 100ms delta clamp
- `ZeldaDecoder/src/ZeldaGame/Engine/JsInterop.cs` - JSImport/JSExport partial class with MemoryView
- `ZeldaDecoder/src/ZeldaGame/Engine/InputManager.cs` - Dual control scheme input with edge detection
- `ZeldaDecoder/src/ZeldaGame/Engine/SpriteRenderer.cs` - Tile blitting with transparency and flip
- `ZeldaDecoder/src/ZeldaGame/Game/GameState.cs` - Six-mode state machine with Update/Render dispatch
- `ZeldaDecoder/src/ZeldaGame/Components/GameCanvas.razor` - Minimal Blazor component triggering game loop
- `ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js` - requestAnimationFrame, putImageData, keyboard events
- `ZeldaDecoder/src/ZeldaGame/wwwroot/index.html` - Canvas element with 256x240 native dimensions
- `ZeldaDecoder/src/ZeldaGame/wwwroot/css/app.css` - 3x pixelated scaling (768x720), centered, black background
- `ZeldaDecoder/ZeldaDecoder.slnx` - Updated with ZeldaGame + ZeldaGame.Tests projects
- `ZeldaDecoder/tests/ZeldaGame.Tests/Engine/PixelBufferTests.cs` - 8 tests for pixel buffer operations
- `ZeldaDecoder/tests/ZeldaGame.Tests/Engine/GameLoopTests.cs` - 4 tests for timestep accumulation
- `ZeldaDecoder/tests/ZeldaGame.Tests/Engine/InputManagerTests.cs` - 20 tests for input mapping and edge detection

## Decisions Made
- Used JSImport/JSExport with MemoryView ArraySegment for zero-copy pixel buffer transfer (plan-specified, not IJSRuntime)
- InputManager uses backing-field property setter to re-evaluate button state when scheme changes (auto-fixed: scheme switch was not triggering state recalculation)
- GameLoop exposes UpdateCount/RenderCount counters for unit testability without needing a browser context
- Static Instance pattern for GameLoop and InputManager enables JSExport callbacks to reach managed state

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] InputManager scheme switch not re-evaluating button state**
- **Found during:** Task 1 GREEN phase (InputManagerTests.SwitchScheme_ChangesMapping)
- **Issue:** Switching ActiveScheme via auto-property did not trigger UpdateButtonState(), so keys pressed under the old scheme remained mapped
- **Fix:** Changed ActiveScheme from auto-property to backing field with setter that calls UpdateButtonState()
- **Files modified:** ZeldaDecoder/src/ZeldaGame/Engine/InputManager.cs
- **Verification:** SwitchScheme_ChangesMapping test passes
- **Committed in:** 98a6fd7 (Task 1 GREEN commit)

**2. [Rule 3 - Blocking] FluentAssertions 8.x API change**
- **Found during:** Task 1 GREEN phase (test compilation)
- **Issue:** FluentAssertions 8.9.0 removed BeLessOrEqualTo/BeGreaterOrEqualTo, replaced with BeInRange
- **Fix:** Changed assertion to use BeInRange(5, 6)
- **Files modified:** ZeldaDecoder/tests/ZeldaGame.Tests/Engine/GameLoopTests.cs
- **Verification:** All 32 tests compile and pass
- **Committed in:** 98a6fd7 (Task 1 GREEN commit)

---

**Total deviations:** 2 auto-fixed (1 bug, 1 blocking)
**Impact on plan:** Both fixes necessary for correctness. No scope creep.

## Issues Encountered
None beyond the auto-fixed deviations above.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Engine foundation complete: all subsequent plans (02-02 through 02-05) can build on PixelBuffer, GameLoop, JsInterop, and InputManager
- Data loading pipeline (02-02) can use PixelBuffer for rendering and HttpClient for fetching game data
- Player movement (02-03) can use InputManager for controls and GameLoop for frame updates

---
*Phase: 02-rendering-engine-and-core-gameplay*
*Completed: 2026-03-25*

## Self-Check: PASSED
- All 11 key files verified present on disk
- Both task commits verified in git log (3114763, 98a6fd7)
