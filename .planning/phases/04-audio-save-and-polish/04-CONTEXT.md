# Phase 4: Audio, Save, and Polish - Context

**Gathered:** 2026-03-26
**Status:** Ready for planning

<domain>
## Phase Boundary

Music, sound effects, persistent save state, title screen, and file select — finishing the game into a complete product. NES APU synthesis via Web Audio API, tick-driven music engine, full SFX set with channel-stealing, NES-faithful title screen with demo mode, 3-slot file select with name entry, and localStorage persistence. This is the final phase.

</domain>

<decisions>
## Implementation Decisions

### Audio Synthesis
- Web Audio API oscillators emulating NES APU: 2 OscillatorNodes (square/pulse), 1 OscillatorNode (triangle), 1 AudioBufferSource (noise). DMC channel skipped for v1
- C# drives note sequences via JSInterop, JS manages AudioContext and nodes
- Tick-driven from game loop: music engine ticks each frame (60fps), reads sequence data (note, duration, volume per channel), sends frequency/volume changes to JS audio nodes. Music stays perfectly synced with gameplay
- Audio fidelity: Claude's discretion — goal is recognizable NES sound (square waves with duty cycle variation, triangle, noise, volume envelopes) rather than exact APU emulation
- Mute toggle (M key) + volume slider in minimal settings overlay. Music and SFX volumes independent

### Title Screen and File Select
- NES-faithful title screen sequence: black → logo appears → waterfall animation loops → story text scrolls → demo mode (AI-controlled Link walks pre-scripted overworld path) → loops back to logo. Press Start at any point → file select
- Title screen music plays during the sequence
- Demo mode included: AI walks a short pre-scripted overworld segment as attract mode
- NES 3-slot file select: shows player name, heart count, death count per slot. Cursor to select. Options: Register (new game) or Eliminate (delete save)
- Name entry screen with letter grid. Entering "ZELDA" starts Second Quest (from Phase 3)

### Save/Continue Persistence
- localStorage with JSON: 3 slots keyed as zelda_save_1/2/3. Synchronous reads, ~1KB per slot
- NES-faithful save data: player name, heart containers (max HP), inventory (all collected items), triforce pieces, dungeon completion flags, death count, current quest (1 or 2)
- Does NOT persist: current position, rupees, keys, bombs (NES resets these on continue — matches original battery SRAM behavior)
- Save timing: Claude's discretion (NES saves on continue/game over + save & quit from pause)

### Sound Effect Design
- NES-faithful channel sharing: SFX temporarily steal a music channel (usually pulse 2 or noise). When SFX ends, music resumes on that channel. Gives the distinctive NES sound where music drops notes during combat
- Full NES SFX set (~25+ effects): sword swing, sword beam, shield deflect, enemy hit, enemy death, Link damage, item pickup (small/big/heart), bomb place/explode, arrow fire, boomerang throw, candle fire, key use, door open, stairs, secret found, recorder, low health beep, menu cursor, text display, game over, triforce get, fairy, rupee clink
- Low-health warning: NES-faithful continuous repeating beep on pulse channel when Link has 1 heart or less. Stops when health restored

### Claude's Discretion
- Exact NES APU fidelity level (recognizable NES character is the bar, not exact emulation)
- Save timing details (NES-faithful on continue/quit recommended)
- Demo mode scripted path (simple pre-defined input sequence)
- Volume slider UI design (minimal overlay)
- SFX priority when multiple effects trigger simultaneously
- Which decoder audio sequence data is usable vs needs hardcoded note sequences

</decisions>

<specifics>
## Specific Ideas

- The low-health beep is intentionally annoying and iconic — preserve it exactly
- Channel-stealing for SFX is a core part of the NES audio character, not a limitation to work around
- Demo mode doubles as a visual test that the game engine works end-to-end with AI input
- "ZELDA" name entry triggering Second Quest connects title screen to the Phase 3 quest system

</specifics>

<code_context>
## Existing Code Insights

### Reusable Assets
- JsInterop.cs (Engine/): JSImport/JSExport pattern — extend with audio interop methods
- game-interop.js: JS-side interop — extend with Web Audio API management
- GameState.cs: State machine — add TitleScreen and FileSelect modes
- GameLoop.cs: Tick-driven 60fps loop — music engine hooks into this
- InputManager.cs: Keyboard capture — already handles Start/Select keys for menu navigation
- Decoder output: audio/sequences.json with extracted music sequence data
- AudioDecoder.cs / AudioData.cs: Decoder models for music sequences — game engine loads these

### Established Patterns
- C# game logic → JSInterop → JS for hardware interaction (pixel buffer pattern = audio pattern)
- GameState mode transitions with dedicated renderers per mode
- HUD tile-based rendering (reuse for title screen and file select rendering)
- TDD with xUnit (346 tests passing)

### Integration Points
- GameState needs TitleScreen, FileSelect modes before Playing mode
- Music engine needs to be called from GameLoop.Tick() alongside Update/Render
- SFX triggers scattered across combat, items, transitions — need event-based SFX API
- Save system reads/writes via JSInterop to localStorage
- File select populates from localStorage save data on boot
- Second Quest flag from save data feeds into SecondQuest.cs from Phase 3

</code_context>

<deferred>
## Deferred Ideas

None — this is the final phase

</deferred>

---

*Phase: 04-audio-save-and-polish*
*Context gathered: 2026-03-26*
