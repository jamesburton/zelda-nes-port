# Modern NES Engine — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a layered modern NES engine that runs any ROM faithfully via emulation, extracts game semantics automatically, and supports configurable enhancements (HD tiles, upscaling, audio replacement, gameplay tuning) — all while keeping the emulated ROM as the single source of truth.

**Architecture:** Three layers: (1) Emulation Core (existing, to be optimized), (2) Semantic Extraction Layer (new — observes emulator state and produces structured game data per frame), (3) Enhancement Engine (new — intercepts rendering pipeline to apply HD tiles, shaders, widescreen, audio replacement). The emulator always runs the real ROM code; enhancements only modify how the output is presented.

**Tech Stack:** C# (.NET 10), Blazor WASM (browser), WinForms (desktop), xUnit, ImageSharp, SkiaSharp (for enhanced rendering)

---

## Phase 1: APU Audio (get sound working)

### Task 1.1: APU Register Tracking

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Apu/Apu2A03.cs`
- Modify: `ZeldaDecoder/src/NesEmulator/Memory/MemoryBus.cs`

Track writes to APU registers ($4000-$4017). Don't synthesize audio yet — just capture the register state so we know what sounds the game is requesting.

The NES APU has 5 channels:
- Pulse 1 ($4000-$4003): square wave with duty cycle, envelope, sweep
- Pulse 2 ($4004-$4007): same as pulse 1
- Triangle ($4008-$400B): triangle wave with linear counter
- Noise ($400C-$400F): pseudo-random noise with envelope
- DMC ($4010-$4013): delta modulation channel (sample playback)
- Status ($4015): channel enable/disable
- Frame counter ($4017): frame counter mode

- [ ] Step 1: Create Apu2A03 with register storage and Read/Write methods
- [ ] Step 2: Wire into MemoryBus ($4000-$4017 routing)
- [ ] Step 3: Test that Zelda ROM writes to APU registers during gameplay
- [ ] Step 4: Commit

### Task 1.2: Audio Synthesis

**Files:**
- Modify: `ZeldaDecoder/src/NesEmulator/Apu/Apu2A03.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Apu/ApuMixer.cs`

Generate audio samples from APU state. Output as PCM float samples at 44100Hz.
Each frame (1/60s) produces ~735 samples.

- [ ] Step 1: Implement pulse channel synthesis (frequency, duty cycle, volume envelope)
- [ ] Step 2: Implement triangle channel synthesis
- [ ] Step 3: Implement noise channel synthesis
- [ ] Step 4: Implement mixer (combine channels, apply relative volumes)
- [ ] Step 5: Add GetAudioSamples(float[] buffer, int count) to NesGameEngine
- [ ] Step 6: Test with Zelda — verify non-silent audio output
- [ ] Step 7: Commit

### Task 1.3: Browser Audio Output

**Files:**
- Modify: `ZeldaDecoder/src/ZeldaGame/wwwroot/js/game-interop.js`
- Modify: `ZeldaDecoder/src/ZeldaGame/Components/GameCanvas.razor`

Push audio samples to Web Audio API via AudioWorklet or ScriptProcessorNode.

- [ ] Step 1: Create JS audio context and buffer queue
- [ ] Step 2: Each frame, pass PCM samples from C# to JS
- [ ] Step 3: JS queues samples into AudioBuffer and plays
- [ ] Step 4: Handle latency (small buffer = low latency, large = stable)
- [ ] Step 5: Test with Zelda — verify audible music and sound effects
- [ ] Step 6: Commit

---

## Phase 2: Save States and Rewind

### Task 2.1: State Serialization

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/SaveState.cs`
- Modify: `ZeldaDecoder/src/NesEmulator/Nes.cs`

Serialize complete emulator state (CPU registers, RAM, VRAM, OAM, mapper state, PPU state) to a byte array. Deserialize to restore.

- [ ] Step 1: Implement SaveState.Capture(Nes) → byte[]
- [ ] Step 2: Implement SaveState.Restore(Nes, byte[])
- [ ] Step 3: Test round-trip: save → run 100 frames → restore → verify state matches
- [ ] Step 4: Commit

### Task 2.2: Rewind Buffer

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/RewindBuffer.cs`

Ring buffer of save states captured every N frames. Press rewind key to step backwards.

- [ ] Step 1: Implement ring buffer with configurable capacity (e.g., 300 states = 5 seconds at 60fps)
- [ ] Step 2: Capture state every frame (or every Nth frame for memory savings)
- [ ] Step 3: Add Rewind() method that restores previous state
- [ ] Step 4: Wire into game loop (hold rewind key = step backwards)
- [ ] Step 5: Commit

---

## Phase 3: Semantic Extraction Layer

### Task 3.1: Tile Fingerprinting

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Semantic/TileFingerprint.cs`

Hash each 8x8 tile's 16-byte CHR pattern data to create a stable identifier. This allows mapping original tiles to HD replacements regardless of where they appear in memory.

- [ ] Step 1: Implement TileFingerprint.Hash(byte[] chrData, int offset) → ulong
- [ ] Step 2: Build per-frame tile catalog from PPU pattern tables
- [ ] Step 3: Test that the same tile always produces the same hash
- [ ] Step 4: Commit

### Task 3.2: Sprite Tracker

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Semantic/SpriteTracker.cs`

Monitor OAM each frame to identify and track sprites across frames.

- [ ] Step 1: Parse OAM into SpriteInfo structs (Y, tile, attributes, X)
- [ ] Step 2: Track sprite continuity between frames (same tile+approximate position = same entity)
- [ ] Step 3: Classify sprites (player = usually sprite 1-2, projectiles = fast-moving, enemies = everything else)
- [ ] Step 4: Expose per-frame sprite list with classifications
- [ ] Step 5: Commit

### Task 3.3: Game State Extractor

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Semantic/GameStateExtractor.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Semantic/GameProfile.cs`

Read known RAM addresses to extract game-specific state. Uses a GameProfile that maps addresses to meanings.

- [ ] Step 1: Create GameProfile format (JSON): address → name/type mappings
- [ ] Step 2: Create Zelda profile: health at $066F, rupees at $066D, room at $EB, etc.
- [ ] Step 3: GameStateExtractor reads profile + RAM → structured state dictionary
- [ ] Step 4: Auto-detect game by ROM hash → load matching profile
- [ ] Step 5: Commit

---

## Phase 4: Enhancement Engine

### Task 4.1: HD Tile Override System

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Enhancement/HdTileOverride.cs`
- Create: `ZeldaDecoder/src/NesEmulator/Enhancement/TilePack.cs`
- Modify: `ZeldaDecoder/src/NesEmulator/Ppu/PpuRenderer.cs`

Replace NES tiles with HD versions during rendering. The tile fingerprint serves as the lookup key.

- [ ] Step 1: Define TilePack format (directory of PNG files named by tile hash)
- [ ] Step 2: HdTileOverride loads a tile pack and builds hash → HD image lookup
- [ ] Step 3: PpuRenderer checks override before drawing each tile
- [ ] Step 4: If HD tile exists, render it at higher resolution instead of NES tile
- [ ] Step 5: Create sample HD tile pack for Zelda (just a few key tiles: ground, tree, cave)
- [ ] Step 6: Commit

### Task 4.2: Upscale Filters

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Enhancement/UpscaleFilter.cs`

Post-process the framebuffer with pixel art upscaling algorithms.

- [ ] Step 1: Implement nearest-neighbor (integer scale, sharp pixels)
- [ ] Step 2: Implement bilinear (smooth but blurry)
- [ ] Step 3: Implement xBRZ (edge-aware pixel art upscaling)
- [ ] Step 4: Make filter selectable at runtime
- [ ] Step 5: Commit

### Task 4.3: CRT Shader Effect

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Enhancement/CrtEffect.cs`

Simulate CRT display characteristics: scanlines, slight blur, color bleed, curvature.

- [ ] Step 1: Implement scanline overlay (darken every other row)
- [ ] Step 2: Implement RGB color separation (slight offset per channel)
- [ ] Step 3: Implement vignette (darken edges)
- [ ] Step 4: Make effects toggleable
- [ ] Step 5: Commit

### Task 4.4: Audio Enhancement

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Enhancement/AudioOverride.cs`

Replace chiptune audio with enhanced versions when available.

- [ ] Step 1: Detect current music track from APU state (frequency/pattern matching)
- [ ] Step 2: AudioOverride format: map track fingerprint → audio file (OGG/WAV)
- [ ] Step 3: When a known track is detected, crossfade to the enhanced version
- [ ] Step 4: Fall back to emulated audio for unknown tracks
- [ ] Step 5: Commit

---

## Phase 5: ROM Intelligence

### Task 5.1: Automated ROM Analyzer

**Files:**
- Modify: `ZeldaDecoder/src/NesEmulator/GameAnalyzer.cs`

Extend the existing GameAnalyzer to automatically identify game structure without game-specific knowledge.

- [ ] Step 1: Auto-detect NMI handler structure (PPU upload, game mode dispatch)
- [ ] Step 2: Auto-detect input reading routine (reads from $4016)
- [ ] Step 3: Auto-detect game mode variable (most-read zero-page byte)
- [ ] Step 4: Auto-detect player sprite (sprite that moves in response to input)
- [ ] Step 5: Generate game profile from analysis
- [ ] Step 6: Commit

### Task 5.2: Visual ROM Map

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Analysis/RomMap.cs`

Produce a visual map of ROM contents: which bytes are code, which are graphics, which are data, which are unused.

- [ ] Step 1: Color-code ROM by access type (executed as code, read as data, PPU source, never accessed)
- [ ] Step 2: Export as PNG (one pixel per byte, color = type)
- [ ] Step 3: Export as JSON (address ranges with type labels)
- [ ] Step 4: Commit

### Task 5.3: Game Data Export

**Files:**
- Create: `ZeldaDecoder/src/NesEmulator/Analysis/GameDataExporter.cs`

Export all game data in portable formats by running the emulator through the entire game.

- [ ] Step 1: Export all unique tile graphics as PNG sprite sheets
- [ ] Step 2: Export all unique screen/level layouts as JSON
- [ ] Step 3: Export palette tables as JSON
- [ ] Step 4: Export music sequence data
- [ ] Step 5: Package as a "game data bundle" (ZIP with manifest)
- [ ] Step 6: Commit

---

## Pitfalls Checklist

| # | Pitfall | Risk | Mitigation | Status |
|---|---------|------|-----------|--------|
| 1 | ROM version differences | HIGH | Dynamic tracing, never hardcode addresses | ✅ Solved |
| 2 | Bank-switched code | HIGH | Record active bank with every trace entry | ✅ Solved |
| 3 | Self-modifying code | MED | Capture PPU output, not generation method | ✅ Solved |
| 4 | Undocumented CPU behavior | MED | Visual comparison tests against Mesen | ✅ Solved |
| 5 | Missing sprite 0 hit | HIGH | Implemented in PPU Tick() | ✅ Solved |
| 6 | Audio not implemented | HIGH | APU planned (Phase 1) | Planned |
| 7 | State-dependent graphics | MED | Automated playthrough capture (Phase 5) | Planned |
| 8 | Timing-sensitive logic | LOW | Fixed 60fps frame rate, decouple rendering | ✅ Solved |
| 9 | Mapper edge cases | MED | Per-mapper test suites | Partial |
| 10 | WASM performance | MED | AOT compilation, hot-path optimization | ✅ Solved |
| 11 | CHR ROM vs CHR RAM | MED | Mapper interface handles both | ✅ Solved |
| 12 | Nametable mirroring | MED | Per-mapper mirroring configuration | Partial |
| 13 | Mid-frame scroll changes | LOW | Basic scroll support, full needs scanline PPU | Partial |
| 14 | IRQ timing (MMC3) | MED | Scanline counter implemented | ✅ Done |
| 15 | Unofficial opcodes | LOW | Add as encountered, test against reference | Planned |
