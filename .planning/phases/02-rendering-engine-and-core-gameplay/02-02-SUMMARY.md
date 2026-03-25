---
phase: 02-rendering-engine-and-core-gameplay
plan: 02
subsystem: data-loading-rendering
tags: [tile-lookup, screen-renderer, hud, collision-map, metatiles, json-deserialization, sprite-atlas]

# Dependency graph
requires:
  - phase: 01-rom-decoder
    provides: "Decoder JSON output (screens.json, quest1/2.json, palettes.json, sprite sheet PNGs)"
  - phase: 02-rendering-engine-and-core-gameplay
    plan: 01
    provides: "PixelBuffer, GameLoop, SpriteRenderer, GameState, JsInterop"
provides:
  - "TileLookup: pre-computed [tileId][paletteId] -> RGBA byte[256] with NES system palette"
  - "SpriteAtlas: tile pixel index storage with GetTilePixels extraction"
  - "ScreenRenderer: renders 16x11 metatile grid to pixel buffer below HUD"
  - "CollisionMapBuilder: builds collision grid from screen metatiles"
  - "HudRenderer: minimap, hearts, item display, counters in top 56px"
  - "OverworldMap: 16x8 screen grid with current position tracking"
  - "GameDataLoader: loads all JSON via HttpClient, orchestrates data pipeline"
  - "ScreenData, DungeonData, PaletteData: deserialization DTOs matching decoder output"
  - "MetatileData: default metatile table with tile mapping and collision types"
affects: [02-03, 02-04, 02-05]

# Tech tracking
tech-stack:
  added: []
  patterns: [pre-computed tile lookup, metatile resolution, column-major screen data, HUD overlay rendering]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Data/TileLookup.cs
    - ZeldaDecoder/src/ZeldaGame/Data/SpriteAtlas.cs
    - ZeldaDecoder/src/ZeldaGame/Data/ScreenData.cs
    - ZeldaDecoder/src/ZeldaGame/Data/DungeonData.cs
    - ZeldaDecoder/src/ZeldaGame/Data/PaletteData.cs
    - ZeldaDecoder/src/ZeldaGame/Data/MetatileData.cs
    - ZeldaDecoder/src/ZeldaGame/Data/GameDataLoader.cs
    - ZeldaDecoder/src/ZeldaGame/Game/World/ScreenRenderer.cs
    - ZeldaDecoder/src/ZeldaGame/Game/World/CollisionMapBuilder.cs
    - ZeldaDecoder/src/ZeldaGame/Game/World/OverworldMap.cs
    - ZeldaDecoder/src/ZeldaGame/Game/HUD/HudRenderer.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Data/TileLookupTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/World/ScreenRendererTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/World/CollisionMapTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/HUD/HudRendererTests.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs
    - ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js

key-decisions:
  - "Reused CollisionType enum from Game.World namespace (already created by Plan 02-03) instead of duplicating in Data namespace"
  - "MetatileData uses default tile mapping table since decoder does not export metatile definitions JSON"
  - "HudRenderer uses pixel-level drawing helpers instead of tile-based rendering (tile lookup not yet available at HUD render time)"
  - "Decoder output copied to wwwroot/game-data/ for Blazor static asset serving"

patterns-established:
  - "Data namespace: ZeldaGame.Data for all JSON deserialization and lookup tables"
  - "Column-major metatile grid: screen.Metatiles[col][row] matches decoder output format"
  - "HUD renders last in frame pipeline to overlay any screen content in top 56px"
  - "CollisionMapBuilder separate from CollisionMap for clean single-responsibility"

requirements-completed: [RENDER-04, RENDER-06]

# Metrics
duration: 19min
completed: 2026-03-25
---

# Phase 2 Plan 02: Data Loading and Overworld Rendering Summary

**Pre-computed tile lookup with NES palette, overworld screen renderer, HUD with hearts/minimap/counters, and collision map builder from decoded JSON data**

## Performance

- **Duration:** 19 min
- **Started:** 2026-03-25T23:08:08Z
- **Completed:** 2026-03-25T23:27:15Z
- **Tasks:** 2 (both TDD: RED + GREEN)
- **Files created:** 15
- **Files modified:** 2

## Accomplishments

- Complete data loading pipeline: GameDataLoader loads manifest.json, screens.json, quest1/2.json, palettes.json via HttpClient with parallel fetching
- Deserialization DTOs exactly match Phase 1 decoder JSON output (screens with column-major metatile grids, dungeons with room positions and door states, palette sets with hex NES color indices)
- TileLookup pre-computes RGBA byte[256] for every tile x palette combination at load time -- zero per-pixel palette math during rendering
- SpriteAtlas stores tile pixel indices with GetTilePixels extraction for individual 8x8 tiles
- ScreenRenderer blits 16x11 metatile grid below HUD (Y=56), resolving each metatile to 4 constituent tiles via MetatileData
- HudRenderer renders complete NES-style HUD: minimap (64x32 with position marker), hearts with full/half/empty states, item display boxes, rupee/key/bomb counters with 4x5 pixel digit font
- CollisionMapBuilder creates 16x11 collision grid from metatile definitions
- OverworldMap manages the 16x8 screen grid with current position tracking and adjacency queries
- GameState.RenderPlaying wires ScreenRenderer -> PlayerRenderer -> HudRenderer pipeline
- JS interop extended with loadSpriteSheet (browser-native PNG decode) and extractColorIndices
- 26 new tests (8 TileLookup + 4 ScreenRenderer + 7 CollisionMap + 5 HudRenderer + 2 SpriteAtlas), 79 total tests green

## Task Commits

1. **Task 1 RED: Failing TileLookup tests** - `ccbfc5c` (test)
2. **Task 1 GREEN: Data loading + tile lookup** - `9d710ef` (feat)
3. **Task 2 RED: Failing renderer tests** - `1b194c8` (test)
4. **Task 2 GREEN: Renderers + GameState wiring** - `8267ac2` (feat)

## Decisions Made

- Reused `CollisionType` enum from `Game.World` namespace (already existed from Plan 02-03 parallel execution) instead of creating duplicate in `Data` namespace
- MetatileData uses a programmatically generated default tile mapping table since the decoder does not export a separate metatile definitions JSON file
- HudRenderer uses direct pixel drawing helpers (FillRect, DrawHLine, etc.) rather than tile-based rendering, since the sprite atlas tile lookup requires browser-side PNG decode that isn't available during initial HUD rendering
- Decoder output copied to `wwwroot/game-data/` as Blazor static assets -- no API endpoint needed

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] HudRenderer heart test checking transparent pixel of heart glyph**
- **Found during:** Task 2 GREEN phase (HudRendererTests)
- **Issue:** Test checked pixel at (HeartsStartX, HeartsRow*8) but the heart glyph has col 0 empty in row 0
- **Fix:** Adjusted test to check (HeartsStartX + 1, ...) where the heart shape has a filled pixel
- **Files modified:** ZeldaDecoder/tests/ZeldaGame.Tests/Game/HUD/HudRendererTests.cs
- **Verification:** All HudRenderer tests pass
- **Committed in:** 8267ac2

**2. [Rule 3 - Blocking] Concurrent Plan 02-03 execution created CollisionType enum conflict**
- **Found during:** Task 1 GREEN phase (MetatileData.cs compilation)
- **Issue:** Plan 02-03 had already executed and created `CollisionType` in `Game.World` namespace; creating another in `Data` would conflict
- **Fix:** Removed duplicate enum from MetatileData.cs, imported `Game.World.CollisionType` instead
- **Files modified:** ZeldaDecoder/src/ZeldaGame/Data/MetatileData.cs
- **Verification:** Clean build, no ambiguous reference errors
- **Committed in:** 9d710ef

**3. [Rule 3 - Blocking] TileLookupTests.cs deleted by concurrent commit**
- **Found during:** Task 1 GREEN phase (test discovery)
- **Issue:** Plan 02-03 commits added after our RED commit, and the TileLookupTests.cs was not carried forward
- **Fix:** Restored file from our RED commit hash (ccbfc5c) using `git show`
- **Files modified:** ZeldaDecoder/tests/ZeldaGame.Tests/Data/TileLookupTests.cs
- **Verification:** All 8 TileLookup tests discovered and passing
- **Committed in:** 9d710ef

---

**Total deviations:** 3 auto-fixed (1 bug, 2 blocking)
**Impact on plan:** All fixes necessary for correctness in the presence of concurrent plan execution. No scope creep.

## Issues Encountered

- Plans 02-02 and 02-03 executed concurrently, causing git history interleaving and file conflicts. Resolved by adapting to existing code rather than duplicating.

## User Setup Required

None -- decoder output copied to wwwroot/game-data/ automatically.

## Next Phase Readiness

- Screen rendering pipeline complete: Plan 02-04 (scroll transitions) can use OverworldMap and ScreenRenderer
- CollisionMapBuilder ready for Plan 02-05 (dungeon rendering) to build collision data per room
- TileLookup infrastructure ready for sprite-based rendering once JS interop sprite sheet loading completes
- HudRenderer can be enhanced with tile-based digit/icon rendering when TileLookup is fully populated

---
*Phase: 02-rendering-engine-and-core-gameplay*
*Completed: 2026-03-25*

## Self-Check: PASSED
- All 15 key files verified present on disk
- All 4 task commits verified in git log (ccbfc5c, 9d710ef, 1b194c8, 8267ac2)
