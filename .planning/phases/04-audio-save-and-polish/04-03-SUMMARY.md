---
phase: 04-audio-save-and-polish
plan: 03
subsystem: audio-integration, save-flow
tags: [audio-manager, sfx-triggers, music-switching, save-continue, mute-toggle, low-health-beep]

# Dependency graph
requires:
  - phase: 04-audio-save-and-polish
    provides: AudioManager with PlayTrack/PlaySfx/Tick API, SaveManager with slot persistence
provides:
  - Full audio integration across all gameplay systems (music + SFX)
  - Save triggers on continue, save-quit, and game over
  - Mute toggle (M key) and volume controls (+/- keys)
  - Low-health beep at 1 heart
  - NES-faithful continue flow with consumable reset
  - Active save slot tracking for persistent saves
affects: []

# Tech tracking
tech-stack:
  added: []
  patterns: [non-NES key edge detection via InputManager.ConsumeKeyPress, mode-based music switching with last-mode dedup]

key-files:
  modified:
    - ZeldaDecoder/src/ZeldaGame/Engine/GameLoop.cs
    - ZeldaDecoder/src/ZeldaGame/Engine/InputManager.cs
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerCombat.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyContactDamage.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Items/ItemPickup.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Items/Inventory.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/WeaponSystem.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/Bomb.cs
    - ZeldaDecoder/src/ZeldaGame/Game/World/SceneManager.cs
    - ZeldaDecoder/src/ZeldaGame/Game/HUD/GameOverScreen.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Title/FileSelectScreen.cs

key-decisions:
  - "Non-NES key edge detection via InputManager.ConsumeKeyPress for M/+/- without modifying NES button enum"
  - "Mode-based music dedup: _lastMusicMode prevents redundant PlayTrack calls on same mode"
  - "NES-faithful consumable reset on continue: rupees=0, keys cleared, bombs=8"
  - "Volume overlay via TitleScreen.GetGlyph shared font system (60-frame display)"
  - "Save-quit from inventory via Select button (NES pause menu pattern)"

patterns-established:
  - "AudioManager.Instance?.PlaySfx() null-safe call pattern for SFX triggers throughout game code"
  - "SceneManager music switching: dungeon/overworld/cave on scene transitions"
  - "SaveCurrentProgress() centralized save method used by continue, save-quit, and game over"

requirements-completed: [AUDIO-01, AUDIO-02, AUDIO-03, INPUT-03, INPUT-04]

# Metrics
duration: 10min
completed: 2026-03-26
---

# Phase 04 Plan 03: Audio and Save Integration Summary

**Full audio wiring with music track switching per scene, 25+ SFX triggers across combat/items/transitions, low-health beep, mute/volume controls, and NES-faithful save-continue-load flow**

## Performance

- **Duration:** 10 min
- **Started:** 2026-03-26T09:51:11Z
- **Completed:** 2026-03-26T10:01:00Z
- **Tasks:** 2
- **Files modified:** 14

## Accomplishments
- AudioManager.Tick() called every frame from GameLoop for music sync
- Music switches automatically between Overworld/Dungeon/Title/GameOver/Cave(silent) on mode and scene transitions
- SFX triggers at all gameplay events: sword swing/beam, enemy hit/death, Link damage, item pickups (small/big/rupee/heart/fairy/triforce), weapon fires (bomb/arrow/boomerang/candle), stairs, menu cursor
- Low-health beep repeats at 1 heart via SfxEngine.IsPlaying check
- Mute toggle (M key) and volume +/- (10% increments) with 60-frame text overlay
- Save on continue with death count increment, NES-faithful consumable reset (rupees/keys/bombs)
- Save-quit from inventory via Select button, game over Save option returns to title
- Active save slot tracking from file select and name entry
- File select load with NES-faithful position/consumable reset

## Task Commits

Each task was committed atomically:

1. **Task 1: Audio integration -- music track switching and SFX triggers** - `397d0c5` (feat)
2. **Task 2: Save triggers, continue flow, and save-quit from pause** - `942ccd5` (feat)

## Files Created/Modified
- `Engine/GameLoop.cs` - Added AudioManager.Tick() after Update, before Render
- `Engine/InputManager.cs` - Added ConsumeKeyPress for non-NES key edge detection (M/+/-)
- `Game/GameState.cs` - Music switching, low-health beep, mute/volume, save triggers, continue flow
- `Game/Player/PlayerCombat.cs` - Sword swing/beam SFX, enemy hit/death SFX
- `Game/Enemies/EnemyContactDamage.cs` - LinkDamage SFX on contact
- `Game/Items/ItemPickup.cs` - SFX for all item types (small/big/rupee/heart/fairy/triforce)
- `Game/Items/Inventory.cs` - Added ResetKeys() for NES continue behavior
- `Game/Weapons/WeaponSystem.cs` - SFX for boomerang/arrow/bomb/candle fire
- `Game/Weapons/Bomb.cs` - BombExplode SFX on fuse expiry
- `Game/World/SceneManager.cs` - Music switching on scene transitions (dungeon/overworld/cave)
- `Game/HUD/GameOverScreen.cs` - MenuCursor SFX on navigation
- `Game/Title/FileSelectScreen.cs` - MenuCursor SFX on cursor movement

## Decisions Made
- Non-NES key handling via InputManager.ConsumeKeyPress (one-shot, cleared on EndFrame) avoids polluting NES button enum
- Mode-based music dedup: track _lastMusicMode to prevent redundant PlayTrack calls on every Update
- NES-faithful consumable reset on continue/load: rupees=0, keys cleared, bombs=8, HP=6 (not MaxHP)
- Volume overlay rendered via shared TitleScreen.GetGlyph pixel font system
- Save-quit uses Select button in inventory mode (matching NES pause menu pattern)

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Updated test for NES-faithful consumable reset**
- **Found during:** Task 2 (test verification)
- **Issue:** Existing Continue_PreservesAllInventoryItems test expected rupees/keys/bombs to be preserved, but NES-faithful behavior resets them
- **Fix:** Updated test to verify permanent items preserved AND consumables reset
- **Files modified:** GameOverTests.cs
- **Verification:** All 396 tests pass
- **Committed in:** 942ccd5

---

**Total deviations:** 1 auto-fixed (1 bug)
**Impact on plan:** Test correction aligns with NES-faithful behavior specified in plan. No scope creep.

## Issues Encountered
None

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- This is the final plan of the final phase
- Game is now a complete product with audio, save, and all gameplay systems integrated
- Complete flow works: Title -> FileSelect -> Play -> Save -> Title -> FileSelect -> Resume
- All 396 tests passing, zero build errors

---
*Phase: 04-audio-save-and-polish*
*Completed: 2026-03-26*
