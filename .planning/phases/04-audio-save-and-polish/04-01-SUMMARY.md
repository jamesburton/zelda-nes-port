---
phase: 04-audio-save-and-polish
plan: 01
subsystem: audio
tags: [web-audio-api, nes-apu, oscillator, periodic-wave, music-engine, sfx-engine, channel-stealing]

# Dependency graph
requires:
  - phase: 02-rendering-engine
    provides: JsInterop pattern (JSImport/JSExport), game-interop.js, GameLoop tick
provides:
  - NesApu 4-channel state model
  - MusicEngine tick-driven sequencer with 6 tracks
  - SfxEngine with priority-based channel stealing
  - AudioManager facade coordinating music + SFX
  - JS Web Audio bridge with NES PeriodicWave duty cycles
  - 25 hardcoded SFX definitions
affects: [04-02, 04-03]

# Tech tracking
tech-stack:
  added: [Web Audio API (OscillatorNode, PeriodicWave, AudioBufferSourceNode, GainNode)]
  patterns: [tick-driven audio sequencer, channel-stealing SFX, injectable delegate for testability]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Audio/NesApu.cs
    - ZeldaDecoder/src/ZeldaGame/Audio/NesFrequencyTable.cs
    - ZeldaDecoder/src/ZeldaGame/Audio/MusicData.cs
    - ZeldaDecoder/src/ZeldaGame/Audio/MusicEngine.cs
    - ZeldaDecoder/src/ZeldaGame/Audio/SfxData.cs
    - ZeldaDecoder/src/ZeldaGame/Audio/SfxEngine.cs
    - ZeldaDecoder/src/ZeldaGame/Audio/AudioManager.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Audio/NesApuTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Audio/MusicEngineTests.cs
    - ZeldaDecoder/tests/ZeldaGame.Tests/Audio/SfxEngineTests.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Engine/JsInterop.cs
    - ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js
    - ZeldaDecoder/src/ZeldaGame/Game/GameState.cs

key-decisions:
  - "Injectable Action<int,double,double,int> delegate for JS bridge enables unit testing without browser"
  - "PeriodicWave Fourier coefficients for NES-accurate 12.5%/25%/50%/75% pulse duty cycles"
  - "LFSR-generated 2-second AudioBuffer for noise channel (loop=true)"
  - "SFX ticks before music in AudioManager.Tick() to prevent channel state conflicts"
  - "setTargetAtTime with 3ms smoothing constant to avoid audio clicks"

patterns-established:
  - "Tick-driven audio: MusicEngine.Tick() called each frame, decrements note counters, sends freq/vol/duty to JS"
  - "Channel stealing: SfxEngine.PlaySfx() calls MusicEngine.StealChannel(), releases on SFX completion"
  - "Priority system: higher priority SFX interrupts lower on same channel, lower rejected"

requirements-completed: [AUDIO-01, AUDIO-02, AUDIO-03]

# Metrics
duration: 10min
completed: 2026-03-26
---

# Phase 4 Plan 01: Audio Engine Summary

**NES APU synthesis engine with 4-channel model, 6 music tracks, 25 SFX definitions, Web Audio bridge with PeriodicWave duty cycles, and tick-driven sequencer with channel-stealing**

## Performance

- **Duration:** 10 min
- **Started:** 2026-03-26T09:34:38Z
- **Completed:** 2026-03-26T09:45:20Z
- **Tasks:** 2
- **Files modified:** 17

## Accomplishments
- NesApu 4-channel state model (Pulse1, Pulse2, Triangle, Noise) with NES-accurate frequency table
- MusicEngine tick-driven sequencer playing 6 tracks (Overworld, Dungeon, Title, GameOver, Triforce, Ending)
- SfxEngine with 25 effect definitions, priority-based channel stealing, and frame-by-frame playback
- JS Web Audio bridge with PeriodicWave Fourier coefficients for NES duty cycles and LFSR noise
- AudioManager facade with correct tick ordering (SFX before music)
- 25 unit tests passing across NesApu, MusicEngine, and SfxEngine

## Task Commits

Each task was committed atomically:

1. **Task 1: NES APU model, JS audio bridge, and MusicEngine** - `9729347` (feat)
2. **Task 2: SFX engine with channel stealing and full effect library** - `e9d76a4` (feat)
3. **Title screen stubs for compilation** - `5365731` (chore, Rule 3 auto-fix)

## Files Created/Modified
- `Audio/NesApu.cs` - 4-channel state model with ChannelType enum
- `Audio/NesFrequencyTable.cs` - 72-entry frequency table (A1-B6) with NES NTSC formula
- `Audio/MusicData.cs` - 6 hardcoded music tracks with per-channel NoteEvent arrays
- `Audio/MusicEngine.cs` - Tick-driven sequencer with channel stealing and loop points
- `Audio/SfxData.cs` - 25 SFX definitions with frames, priority, and preferred channel
- `Audio/SfxEngine.cs` - Priority-based SFX playback with channel steal/release
- `Audio/AudioManager.cs` - Facade coordinating MusicEngine + SfxEngine
- `Engine/JsInterop.cs` - Added initAudio, setChannel, setMasterVolume, setMuted
- `wwwroot/js/game-interop.js` - Web Audio bridge with PeriodicWave, LFSR noise, autoplay handling
- `Game/GameState.cs` - Added TitleScreen, FileSelect, NameEntry modes to GameMode enum

## Decisions Made
- Injectable Action delegate for JS bridge enables unit testing without browser context
- PeriodicWave Fourier coefficients (64 harmonics) for NES-accurate pulse duty cycles
- LFSR-generated 2-second AudioBuffer with looping for noise channel
- SFX engine ticks before music engine to prevent channel state conflicts
- 3ms setTargetAtTime smoothing constant to avoid audio clicks on frequency/volume changes
- AudioContext resume on keydown/click events for browser autoplay policy compliance

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Created stub Title screen classes for compilation**
- **Found during:** Task 1 (build step)
- **Issue:** Pre-existing test files (TitleScreenTests, FileSelectTests, NameEntryTests) referenced `ZeldaGame.Game.Title` namespace that didn't exist, blocking compilation
- **Fix:** Created TitleScreen, FileSelectScreen, NameEntryScreen, DemoPlayback stub classes with GameMode enum additions
- **Files modified:** GameState.cs, Game/Title/*.cs
- **Verification:** Full test suite compiles and 395/396 tests pass
- **Committed in:** 5365731

---

**Total deviations:** 1 auto-fixed (1 blocking)
**Impact on plan:** Stub creation was necessary for compilation. No scope creep -- stubs will be properly implemented in Plan 03.

**Out-of-scope issue noted:** TitleScreenTests.LoopsBackToLogoFadeIn_AfterDemoMode fails (pre-existing timing mismatch in linter-generated Title code, not caused by audio changes).

## Issues Encountered
- FluentAssertions 8.x uses `HaveCountGreaterThanOrEqualTo` instead of `HaveCountGreaterOrEqualTo` -- corrected in test code.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Audio engine complete and ready for wiring into gameplay (Plan 03)
- AudioManager.Tick() needs to be called from GameLoop.Tick()
- AudioManager.PlayTrack/PlaySfx ready for game event integration
- JS audio bridge initialized lazily on first user gesture (autoplay-safe)

---
*Phase: 04-audio-save-and-polish*
*Completed: 2026-03-26*
