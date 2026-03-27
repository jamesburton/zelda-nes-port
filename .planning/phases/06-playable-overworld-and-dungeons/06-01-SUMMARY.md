---
phase: 06-playable-overworld-and-dungeons
plan: 01
subsystem: game-engine
tags: [collision, hitbox, cave-entry, metatile, nes-faithful]

requires:
  - phase: 02-rendering-engine
    provides: CollisionMap, CollisionMapBuilder, PlayerController, MetatileData
  - phase: 01-rom-decoder
    provides: caves.json decoded cave/dungeon entrance data
provides:
  - NES-accurate 8x8 collision hitbox at bottom-center of player sprite
  - Metatile collision type mapping (solid, water, cave, stairs, walkable, ladder)
  - Data-driven cave/dungeon entry from decoded caves.json
  - Screen-to-cave lookup dictionary on GameState
affects: [06-02-enemy-spawn, 06-03-dungeon-rooms, gameplay-testing]

tech-stack:
  added: []
  patterns: [data-driven-cave-lookup, collision-offset-hitbox]

key-files:
  created:
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/CaveEntryTests.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Data/MetatileData.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerController.cs
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs
    - ZeldaDecoder/src/ZeldaGame/Data/CaveDataModels.cs
    - ZeldaDecoder/src/ZeldaGame/Data/GameDataLoader.cs
    - ZeldaDecoder/src/ZeldaGame/Components/GameCanvas.razor
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/World/CollisionMapTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/CollisionTests.cs

key-decisions:
  - "8x8 hitbox at offset (X+4, Y+8) for NES-accurate bottom-center collision"
  - "CaveFileEntry schema updated to match actual caves.json fields (caveType, contents, romOffset)"
  - "Dungeon number extracted from contents string ('Dungeon N entrance') via GetDungeonNumber()"
  - "First cave entry per screen wins in lookup dictionary (TryAdd for dedup)"

patterns-established:
  - "Collision offset pattern: all IsBlocked calls use player.X + CollisionOffsetX, player.Y + CollisionOffsetY"
  - "Data-driven cave routing: SetCaveData builds lookup, DetectCaveEntry queries by screenId"

requirements-completed: [PLAYER-02, PLAYER-03]

duration: 16min
completed: 2026-03-27
---

# Phase 06 Plan 01: Fix Collision and Cave Entry Summary

**NES-accurate 8x8 collision hitbox with metatile type mapping and data-driven cave/dungeon entry from decoded cave data**

## Performance

- **Duration:** 16 min
- **Started:** 2026-03-27T01:27:45Z
- **Completed:** 2026-03-27T01:43:16Z
- **Tasks:** 2
- **Files modified:** 10

## Accomplishments
- MetatileData.GetDefaultCollision now returns correct collision types for all NES Zelda metatile ranges (solid, water, cave, stairs, ladder, walkable)
- PlayerController uses 8x8 hitbox at bottom-center offset instead of 16x16, matching NES behavior and enabling passage through 1-tile gaps
- Cave/dungeon entry is fully data-driven from decoded caves.json -- no more hardcoded dungeon 1 / cave 0
- GameDataLoader loads caves.json in parallel and wires data into GameState at startup

## Task Commits

Each task was committed atomically:

1. **Task 1: Fix collision system -- MetatileData collision mapping and 8x8 hitbox** - `28c9cc9` (feat)
2. **Task 2: Wire cave/dungeon entry to decoded data instead of hardcoded IDs** - `f89903e` (feat)

## Files Created/Modified
- `ZeldaDecoder/src/ZeldaGame/Data/MetatileData.cs` - GetDefaultCollision returns correct types per metatile ID range
- `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerController.cs` - 8x8 hitbox with CollisionOffsetX/Y constants
- `ZeldaDecoder/src/ZeldaGame/Game/GameState.cs` - SetCaveData/LookupCaveForScreen, data-driven DetectCaveEntry
- `ZeldaDecoder/src/ZeldaGame/Data/CaveDataModels.cs` - Updated to match actual caves.json schema
- `ZeldaDecoder/src/ZeldaGame/Data/GameDataLoader.cs` - Loads caves.json during initialization
- `ZeldaDecoder/src/ZeldaGame/Components/GameCanvas.razor` - Wires cave data into GameState
- `ZeldaDecoder/tests/ZeldaGame.Tests/Game/World/CollisionMapTests.cs` - 6 new tests for metatile types and hitbox
- `ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/CollisionTests.cs` - Updated for 8x8 hitbox assertions
- `ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/CaveEntryTests.cs` - 6 new tests for cave entry routing

## Decisions Made
- 8x8 hitbox at offset (X+4, Y+8) for NES-accurate bottom-center collision
- CaveFileEntry schema updated to match actual caves.json decoder output (caveType, contents, romOffset) rather than the incorrect model fields
- Dungeon number extracted from contents string ("Dungeon N entrance") since caves.json does not have a separate dungeonNumber field
- First cave entry per screen wins in lookup dictionary to handle duplicate screenId entries

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] CaveDataModels schema mismatch with actual caves.json**
- **Found during:** Task 2 (Cave entry wiring)
- **Issue:** CaveFileEntry used `Type`/`NpcText` property names but actual caves.json uses `caveType`/`contents`
- **Fix:** Updated CaveFileEntry to use correct JSON property names matching decoder output
- **Files modified:** ZeldaDecoder/src/ZeldaGame/Data/CaveDataModels.cs
- **Verification:** Tests pass with correct deserialization
- **Committed in:** f89903e

---

**Total deviations:** 1 auto-fixed (1 bug)
**Impact on plan:** Schema fix was essential for correct JSON deserialization. No scope creep.

## Issues Encountered
- Previous commit 28c9cc9 from another executor already included Task 1 changes mixed with unrelated 06-02 work. Task 1 was already implemented; verified all 20 collision tests pass.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Collision system is functional with NES-accurate hitbox
- Cave/dungeon entry is data-driven, ready for gameplay testing
- All 37 collision/cave/movement tests pass (0 failures)
- Pre-existing 6 EnemySpawnIntegration test failures are unrelated (06-02 scope)

---
*Phase: 06-playable-overworld-and-dungeons*
*Completed: 2026-03-27*
