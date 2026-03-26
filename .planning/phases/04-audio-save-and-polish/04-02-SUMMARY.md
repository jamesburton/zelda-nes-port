---
phase: 04-audio-save-and-polish
plan: 02
subsystem: save-system, title-flow
tags: [localStorage, JSON serialization, title-screen, file-select, name-entry, pixel-font]

# Dependency graph
requires:
  - phase: 03-complete-game-content
    provides: Inventory, PlayerState, SecondQuest, GameOverScreen patterns
provides:
  - SaveData model with NES-faithful persistent fields
  - SaveManager with localStorage persistence via JsInterop
  - Title screen sequence with waterfall and story scroll
  - File select with 3-slot display and eliminate mode
  - Name entry with letter grid and ZELDA Second Quest trigger
  - GameState boot-to-title-screen flow
affects: [04-audio-save-and-polish]

# Tech tracking
tech-stack:
  added: [System.Text.Json for save serialization]
  patterns: [injectable storage delegates for testability, shared pixel font glyph system]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Game/Save/SaveData.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Save/SaveManager.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Title/TitleScreen.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Title/FileSelectScreen.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Title/NameEntryScreen.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Title/DemoPlayback.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Save/SaveManagerTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Title/TitleScreenTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Title/FileSelectTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Game/Title/NameEntryTests.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs
    - ZeldaDecoder/src/ZeldaGame/Engine/JsInterop.cs
    - ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js

key-decisions:
  - "Injectable storage delegates (Func/Action) for SaveManager testability without browser context"
  - "Shared pixel font glyph system (TitleScreen.GetGlyph) reused across all title screens"
  - "DemoPlayback uses pre-scripted InputState sequence for attract mode"
  - "GameMode enum extended with TitleScreen/FileSelect/NameEntry before Loading"
  - "Game boots to TitleScreen mode (not Loading) for proper NES-faithful boot flow"

patterns-established:
  - "SaveManager injectable storage: constructor takes Func<int,string?>/Action<int,string>/Action<int> for testability"
  - "Pixel font glyph system: 5x7 bitmask arrays for A-Z/0-9/punctuation"
  - "Title screen state machine: enum-driven phase transitions with frame counting"

requirements-completed: [INPUT-03, INPUT-04]

# Metrics
duration: 11min
completed: 2026-03-26
---

# Phase 04 Plan 02: Save System and Title Screen Flow Summary

**NES-faithful save persistence via localStorage with complete title-to-gameplay boot flow including file select and name entry screens**

## Performance

- **Duration:** 11 min
- **Started:** 2026-03-26T09:35:10Z
- **Completed:** 2026-03-26T09:46:55Z
- **Tasks:** 2
- **Files modified:** 13

## Accomplishments
- SaveData model with all NES-faithful persistent fields (no position/rupees/keys/bombs per NES behavior)
- SaveManager with JSON roundtrip including HashSet<int> for triforce/dungeon tracking
- Title screen cycling through Black/LogoFadeIn/WaterfallLoop/StoryScroll/DemoMode phases
- File select showing 3 save slots with cursor navigation, select and eliminate modes
- Name entry with 4x10 letter grid, ZELDA Second Quest trigger, 8-char max
- GameState extended to dispatch Update/Render to all title screens, boots to TitleScreen
- 25 new tests (9 SaveManager + 16 title screens), full suite green (396 total)

## Task Commits

Each task was committed atomically:

1. **Task 1: SaveData model and SaveManager with localStorage persistence** - `69f4f8c` (feat)
2. **Task 2: Title screen, file select, name entry, and GameMode integration** - `5365731` (feat, captured by parallel executor)

## Files Created/Modified
- `Game/Save/SaveData.cs` - Serializable save slot model with NES-faithful persistent fields
- `Game/Save/SaveManager.cs` - Load/save/delete via injectable storage delegates
- `Game/Title/TitleScreen.cs` - Title sequence state machine with pixel font rendering
- `Game/Title/FileSelectScreen.cs` - 3-slot file select with select/eliminate modes
- `Game/Title/NameEntryScreen.cs` - Letter grid name input with ZELDA trigger
- `Game/Title/DemoPlayback.cs` - Pre-scripted attract mode input sequence
- `Game/GameState.cs` - Extended with title screen dispatch and boot-to-TitleScreen
- `Engine/JsInterop.cs` - Added localStorage JSImport methods
- `wwwroot/js/game-interop.js` - Added localStorage methods
- Test files for SaveManager, TitleScreen, FileSelect, NameEntry

## Decisions Made
- Injectable storage delegates for SaveManager testability (Func/Action parameters instead of direct JsInterop)
- Shared pixel font glyph system in TitleScreen.GetGlyph, reused by FileSelect and NameEntry
- DemoPlayback completion triggers phase loop (270 frames < 300 frame max)
- GameMode default changed from Loading to TitleScreen for proper boot flow
- Save data version field (int=1) for future migration support

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Fixed loop test frame count for DemoPlayback timing**
- **Found during:** Task 2 (TDD test verification)
- **Issue:** Test assumed DemoMode runs full 300 frames, but DemoPlayback completes at 270 frames (60+30+90+30+60)
- **Fix:** Adjusted test to use 631 frames (30+30+120+180+270+1) for loop detection
- **Files modified:** TitleScreenTests.cs
- **Verification:** All 16 title screen tests pass

---

**Total deviations:** 1 auto-fixed (1 bug)
**Impact on plan:** Minor test timing correction. No scope creep.

## Issues Encountered
- Task 2 code changes were captured by a parallel 04-01 executor commit (5365731) due to concurrent disk writes. All changes verified correct in HEAD.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Save system ready for integration with game over Continue flow
- Title screen flow complete, ready for audio integration in Plan 03
- All 396 tests passing

---
*Phase: 04-audio-save-and-polish*
*Completed: 2026-03-26*
