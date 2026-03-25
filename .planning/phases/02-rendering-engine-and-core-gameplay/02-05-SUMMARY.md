---
phase: 02-rendering-engine-and-core-gameplay
plan: 05
subsystem: gameplay
tags: [sword-combat, contact-damage, knockback, invincibility, enemy-system, hitbox, tdd]

# Dependency graph
requires:
  - phase: 02-rendering-engine-and-core-gameplay
    plan: 02
    provides: "TileLookup, ScreenRenderer, MetatileData, CollisionMapBuilder"
  - phase: 02-rendering-engine-and-core-gameplay
    plan: 03
    provides: "PlayerState, PlayerController (movement/knockback), CollisionMap, PlayerRenderer"
provides:
  - "PlayerCombat: 12-frame sword attack with directional hitbox and damage dealing"
  - "EnemyInstance: enemy entity with HP, position, contact damage, alive state"
  - "EnemyManager: per-screen enemy lifecycle management"
  - "EnemyContactDamage: overlap detection, knockback calculation, 48-frame invincibility"
  - "EnemyRenderer: placeholder 16x16 enemy sprites with hit flash effect"
  - "GameState integration: full combat loop (sword + contact + death check) and enemy render layer"
affects: [03-01, 03-02, 03-03]

# Tech tracking
tech-stack:
  added: [System.Drawing.Rectangle]
  patterns: [static combat controller pattern, rectangle hitbox overlap, once-per-swing hit tracking, directional knockback calculation]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerCombat.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyPlaceholder.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyContactDamage.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyRenderer.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/PlayerCombatTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/DamageTests.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerState.cs
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs

key-decisions:
  - "System.Drawing.Rectangle for hitbox intersection (built-in, no dependency)"
  - "Auto-incrementing EnemyInstance.Id via static counter for once-per-swing tracking"
  - "EnemyManager.LoadForScreen is stub in Phase 2 -- actual enemy data loading in Phase 3"
  - "Contact damage uses center-to-center vector for knockback direction (larger axis wins)"

patterns-established:
  - "Game.Enemies namespace: ZeldaGame.Game.Enemies for all enemy-related classes"
  - "Static combat pattern: PlayerCombat and EnemyContactDamage as static classes"
  - "Hitbox overlap: System.Drawing.Rectangle.IntersectsWith for all collision detection"
  - "Enemy render layer: enemies render between background and player in GameState"

requirements-completed: [COMBAT-01, PLAYER-04]

# Metrics
duration: 16min
completed: 2026-03-25
---

# Phase 2 Plan 05: Sword Combat and Enemy Contact Damage Summary

**12-frame directional sword attack with enemy hit tracking, contact damage with 48-frame invincibility and directional knockback, placeholder enemy rendering with hit flash**

## Performance

- **Duration:** 16 min
- **Started:** 2026-03-25T23:31:38Z
- **Completed:** 2026-03-25T23:47:59Z
- **Tasks:** 2 (both TDD: RED + GREEN)
- **Files modified:** 8

## Accomplishments
- PlayerCombat with 12-frame sword attack: B button initiates, hitbox extends one tile in facing direction (16x8 horizontal, 8x16 vertical), enemies hit once per swing
- EnemyContactDamage: player-enemy overlap applies contact damage, sets 48-frame invincibility, calculates directional knockback (away from enemy center)
- EnemyRenderer: placeholder 16x16 red sprites with white hit flash effect (8-frame timer)
- EnemyManager: per-screen enemy lifecycle management with add/cleanup
- GameState integration: full combat update loop (sword hits + contact damage + death check) and enemy render layer between background and player
- 20 new combat/damage tests, 121 total tests all passing

## Task Commits

Each task was committed atomically (TDD flow):

1. **Task 1 RED: Failing sword combat tests** - `a07a9b9` (test)
2. **Task 1 GREEN: PlayerCombat implementation** - `1fa4ae5` (feat)
3. **Task 2 RED: Failing contact damage tests** - `e093c1c` (test)
4. **Task 2 GREEN: EnemyContactDamage + EnemyRenderer + GameState integration** - `c608915` (feat)

## Files Created/Modified
- `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerCombat.cs` - Sword attack: initiation, duration, hitbox, hit checking
- `ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyPlaceholder.cs` - EnemyInstance entity + EnemyManager lifecycle
- `ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyContactDamage.cs` - Contact damage, knockback, invincibility
- `ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyRenderer.cs` - Placeholder sprite rendering with hit flash
- `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerState.cs` - Added AttackFrame, HitEnemiesThisSwing
- `ZeldaDecoder/src/ZeldaGame/Game/GameState.cs` - Combat loop + enemy rendering in Playing mode
- `ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/PlayerCombatTests.cs` - 11 sword combat tests
- `ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/DamageTests.cs` - 9 contact damage tests

## Decisions Made
- Used System.Drawing.Rectangle.IntersectsWith for hitbox overlap detection (built-in, zero-allocation for struct)
- Auto-incrementing static ID counter on EnemyInstance for per-swing hit deduplication
- Knockback direction determined by largest absolute difference between player and enemy centers
- EnemyManager.LoadForScreen is a placeholder stub -- actual enemy placement data loading deferred to Phase 3
- Enemy render layer positioned between background tiles and player sprite for correct visual layering

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Test file created with .deferred extension**
- **Found during:** Task 1 RED (test discovery)
- **Issue:** Write tool created PlayerCombatTests.cs but filesystem had a .deferred extension from previous plan's rename, causing test runner to miss all combat tests
- **Fix:** Renamed file from .cs.deferred to .cs
- **Files modified:** ZeldaDecoder/tests/ZeldaGame.Tests/Game/Player/PlayerCombatTests.cs
- **Verification:** All 11 tests discovered and running (failing as expected for TDD RED)
- **Committed in:** a07a9b9 (Task 1 RED)

---

**Total deviations:** 1 auto-fixed (1 blocking)
**Impact on plan:** File naming issue from prior plan. No scope creep.

## Issues Encountered
None beyond the auto-fixed deviation above.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Combat system fully functional -- ready for enemy AI (Phase 3) to add movement patterns
- EnemyManager.LoadForScreen needs actual decoder enemy placement data (Phase 3)
- EnemyRenderer uses placeholder sprites -- needs actual sprite tile IDs mapped from sprite atlas
- Player death transitions to Dead mode but death animation not yet implemented (Phase 3)
- Sword damage is fixed at 1 (wooden sword) -- weapon progression is Phase 3

---
*Phase: 02-rendering-engine-and-core-gameplay*
*Completed: 2026-03-25*

## Self-Check: PASSED
- All 8 key files verified present on disk
- All 4 task commits verified in git log (a07a9b9, 1fa4ae5, e093c1c, c608915)
