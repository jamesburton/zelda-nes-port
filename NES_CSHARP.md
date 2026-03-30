# NES Emulation in C#: Architecture, Lessons, and Modern Engine Design

## Part 1: What We Built and What We Learned

### Architecture Overview

The emulator consists of four core components that mirror the NES hardware:

```
┌─────────────────────────────────────────────────┐
│                    Nes.cs                        │
│  (Top-level: loads ROM, wires components, runs)  │
├────────────┬──────────────┬─────────────────────┤
│  Cpu6502   │  Ppu2C02     │  MemoryBus          │
│  ────────  │  ──────────  │  ──────────         │
│  6502 CPU  │  PPU regs    │  Address routing     │
│  151 ops   │  VRAM 16KB   │  $0000-$07FF RAM    │
│  A,X,Y,SP  │  OAM 256B    │  $2000-$3FFF PPU    │
│  PC, flags │  Palette 32B │  $4000-$401F APU/IO │
│            │  Sprite0 hit │  $6000-$7FFF SRAM   │
│            │  NMI/VBlank  │  $8000-$FFFF Mapper │
├────────────┴──────────────┼─────────────────────┤
│      PpuRenderer          │  IMapper            │
│  Nametable → framebuffer  │  Bank switching     │
│  BG tiles + sprites       │  10 mappers (90%)   │
│  Attribute palettes       │  PRG/CHR routing    │
│  8x16 sprite mode         │                     │
└───────────────────────────┴─────────────────────┘
```

### Key Lessons Learned

#### 1. Never Trust Secondary Sources for ROM Data

We spent significant time using addresses from the zelda1-disassembly project. Every single address was wrong for our ROM revision:
- Tile data offsets were off by 16 bytes (subroutine code prefixed data labels)
- Room layout data needed an indirection table (LevelBlockAttrsD) that research didn't mention
- Metatile ordering (row-major vs column-major) was guessed incorrectly
- Pattern table assignments (which table is BG vs sprites) were backwards initially

**The only reliable approach**: run the actual ROM code and observe what happens.

#### 2. Sprite 0 Hit is Critical, Not Optional

Many NES games (including Zelda) use the sprite 0 hit flag to split the screen between a fixed HUD and a scrollable game area. Without it, the game enters an infinite busy loop. This is the single most common reason NES emulators appear to "freeze" — it's not a crash, it's the game waiting for hardware feedback that never comes.

#### 3. PPU Timing Doesn't Need to Be Cycle-Perfect for Most Games

Our PPU ticks 3 times per CPU step but doesn't do per-cycle rendering. It only tracks:
- VBlank at scanline 241 (triggers NMI)
- Sprite 0 hit at the sprite's Y position
- Pre-render scanline 261 (clears flags)

This is enough for ~95% of NES games. Only games that use mid-scanline effects (split scrolling, raster effects) need cycle-accurate PPU timing.

#### 4. The Emulator IS the Best Game Engine

We tried three approaches:
1. **Static data extraction** (hardcoded ROM offsets) — fundamentally unreliable
2. **Emulator snapshots** (capture PPU state, render in custom engine) — partial, fragile
3. **Live emulation** (run the ROM in real-time) — 100% accurate, simplest code

The live emulation approach won because it automatically handles everything the ROM does: screen transitions, animations, palette cycling, sprite multiplexing, bank switching, game logic. Zero reimplementation needed.

#### 5. Performance is Achievable in Managed Code

Native .NET: 5.1ms/frame = 195 FPS (3.2x headroom over 60fps target)
WASM with AOT: ~10-17ms/frame = 60-100 FPS (meets target)

Key optimizations that mattered:
- Cached mapper bank pointers (avoid per-read bank calculation)
- Pre-computed RGB palette per frame (avoid per-pixel NES→RGB lookup)
- Direct array access in renderer (avoid method call overhead)
- AggressiveInlining on hot-path methods (Read, Write, Tick, SetZN)
- Disabled diagnostic tools during live play (trace, breakpoints, watch)
- Reordered MemoryBus address checks by frequency (PRG ROM first)

### Component Responsibilities

| Component | Lines | Hot Path Calls/Frame | Responsibility |
|-----------|-------|---------------------|---------------|
| Cpu6502 | ~500 | ~15,000 Step() | Fetch-decode-execute 6502 instructions |
| Ppu2C02 | ~150 | ~89,000 Tick() | Track scanline/cycle, VBlank NMI, sprite 0 hit |
| PpuRenderer | ~250 | 1 RenderFrame() | Convert PPU state to 256x240 RGBA framebuffer |
| MemoryBus | ~80 | ~60,000 Read/Write | Route CPU addresses to RAM/PPU/mapper |
| IMapper | ~50-200 | ~30,000 ReadPrg | Bank switching, PRG/CHR routing |
| NesGameEngine | ~30 | 1 RunFrame() | Wire CPU+PPU+input, drive one frame |

---

## Part 2: Modern Engine Architecture

### The Vision: Faithful Core + Configurable Enhancement Layers

```
┌─────────────────────────────────────────────────────────┐
│                    Game Runner                           │
│  Drives frame loop, handles platform I/O                │
├─────────────────────────────────────────────────────────┤
│                 Enhancement Layer (optional)              │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌────────────┐ │
│  │ HD Tiles │ │ Widescreen│ │ AI Upscale│ │ Mod System │ │
│  │ Override │ │ Rendering │ │ Filter   │ │ Lua/C# API │ │
│  └──────────┘ └──────────┘ └──────────┘ └────────────┘ │
├─────────────────────────────────────────────────────────┤
│              Semantic Extraction Layer                    │
│  Interprets PPU/CPU state into game-meaningful data     │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌────────────┐ │
│  │ Tile Map │ │ Sprite   │ │ Game     │ │ Audio      │ │
│  │ Decoder  │ │ Tracker  │ │ State    │ │ Decoder    │ │
│  └──────────┘ └──────────┘ └──────────┘ └────────────┘ │
├─────────────────────────────────────────────────────────┤
│                 NES Emulation Core                       │
│  Runs actual ROM code — the single source of truth      │
│  ┌────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────┐ │
│  │ 6502   │ │ PPU      │ │ APU      │ │ Mapper       │ │
│  │ CPU    │ │ 2C02     │ │ 2A03     │ │ (pluggable)  │ │
│  └────────┘ └──────────┘ └──────────┘ └──────────────┘ │
└─────────────────────────────────────────────────────────┘
```

### Layer 1: Emulation Core (Faithful Base)

The existing emulator serves as the ground truth. All game logic runs through the actual ROM code. This guarantees:
- Every game mechanic works exactly as the original
- No need to reverse-engineer game logic
- ROM updates/patches apply automatically
- Save states capture complete system state

**Optimizations for the core:**
- Replace the opcode switch with a function pointer table (256 function pointers indexed by opcode)
- Use `Span<byte>` for memory access to enable bounds-check elimination
- Consider source-generating the CPU dispatch from opcode metadata
- Pool frame buffers to eliminate GC pressure

### Layer 2: Semantic Extraction

This layer observes the emulator's state each frame and extracts game-meaningful information:

**Tile Map Decoder**: Reads the PPU nametable and identifies tiles, metatiles, and screen structure. Knows which tiles are "ground", "wall", "water" by their pattern table index and palette.

**Sprite Tracker**: Monitors OAM each frame to track sprite positions, identify which sprites belong to the player vs enemies vs projectiles. Uses heuristics like "sprite 0 is always the HUD split marker" and "sprites with palette 4 are usually the player."

**Game State Extractor**: Watches known RAM addresses to extract game state (health, inventory, score, level). This is game-specific but can be configured via a game database or auto-detected.

**Audio Decoder**: Reads APU register writes to extract the current music track and sound effects. Can map these to enhanced audio.

### Layer 3: Enhancement Options

With the semantic layer providing structured game data, enhancements become straightforward:

**HD Tile Replacement**: Map original 8x8 NES tiles to high-resolution replacements. A tile hash (the 16 bytes of CHR data) serves as a stable key. Artists can create HD tile packs that override rendering without affecting game logic.

**Widescreen Rendering**: The emulator knows the nametable layout and scroll position. By rendering more of the nametable than the NES's 256px viewport, we can show a wider view. Works well for side-scrollers; needs care for games that rely on off-screen being invisible.

**AI Upscaling**: Apply real-time neural upscaling (like xBRZ, HQx, or ML-based filters) to the framebuffer. The semantic layer can provide hints (this is a sprite edge, this is background) to improve quality.

**Mod System**: Expose the semantic layer via a scripting API (Lua, C#, or WASM plugins). Modders can:
- Override sprite graphics
- Modify game state (infinite health, speed changes)
- Add HUD overlays (speedrun timers, hitbox display)
- Inject custom game logic

**Audio Enhancement**: Replace chiptune audio with recorded orchestral arrangements or enhanced synthesized versions, triggered by the audio decoder detecting the original music commands.

---

## Part 3: ROM Decoding for Faithful Clones

### The Challenge

Creating a faithful clone or enhanced remake requires understanding not just WHAT the ROM does, but WHY and HOW. The emulator tells us the output; we need to reverse-engineer the internal structure.

### Automated ROM Analysis Pipeline

```
ROM File
    │
    ▼
┌─────────────────────────┐
│ 1. Static Analysis      │
│    - iNES header parse   │
│    - PRG/CHR separation  │
│    - Mapper detection    │
│    - Reset/NMI vectors   │
│    - String table scan   │
└────────────┬────────────┘
             │
             ▼
┌─────────────────────────┐
│ 2. Dynamic Tracing      │
│    - Run boot sequence   │
│    - Log all CPU ops     │
│    - Log all PPU writes  │
│    - Track bank switches │
│    - Record call graph   │
│    - Monitor RAM access  │
└────────────┬────────────┘
             │
             ▼
┌─────────────────────────┐
│ 3. Pattern Recognition  │
│    - Identify NMI handler│
│    - Find main game loop │
│    - Detect input read   │
│    - Map game states     │
│    - Find graphics data  │
│    - Locate level data   │
└────────────┬────────────┘
             │
             ▼
┌─────────────────────────┐
│ 4. Data Extraction      │
│    - Tile graphics       │
│    - Sprite animations   │
│    - Level layouts       │
│    - Collision maps      │
│    - Palette tables      │
│    - Music sequences     │
│    - Text/dialogue       │
└────────────┬────────────┘
             │
             ▼
┌─────────────────────────┐
│ 5. Logic Decompilation  │
│    - Game state machine  │
│    - Physics/movement    │
│    - AI routines         │
│    - Damage/combat       │
│    - Item/inventory      │
│    - Level progression   │
└─────────────────────────┘
```

### What Each Stage Produces

**Stage 1 (Static)**: ROM metadata, memory layout, entry points. Automated, no execution needed.

**Stage 2 (Dynamic)**: Execution traces, PPU write logs, call graphs, memory access patterns. Our GameAnalyzer already does this. Produces raw data files.

**Stage 3 (Pattern Recognition)**: Identifies the game's architectural patterns. For example:
- "The NMI handler at $E484 calls a PPU upload routine, then dispatches to a game mode handler indexed by zero-page $12"
- "Bank switching at $FFAC is called before every mode transition"
- "Input is read from $4016 at $FE98 and stored to zero-page $F8"

**Stage 4 (Data Extraction)**: Structured game data in portable formats. Tile sheets as PNG, level maps as JSON, palettes as hex arrays, music as MIDI-like sequences.

**Stage 5 (Logic Decompilation)**: The hardest stage. Translating 6502 assembly into human-readable game logic. This is where manual effort or AI assistance is most needed.

### Pitfalls and How to Avoid Them

#### Pitfall 1: ROM Version Differences
Different ROM revisions (PRG0 vs PRG1, regional variants) have different memory layouts. The same game can have data at completely different addresses.

**Solution**: Always derive addresses from dynamic tracing, never hardcode them. Use the emulator to find data by observing what the game actually reads, not by assuming addresses from documentation.

#### Pitfall 2: Bank-Switched Code
NES games swap code and data banks constantly. A subroutine at $8000 might be completely different code depending on which bank is active.

**Solution**: The execution trace must record the current bank alongside each instruction. Our MMC1 mapper already tracks the active bank. When decompiling, label each routine with its bank context.

#### Pitfall 3: Self-Modifying Code and Runtime Data Generation
Some games generate data at runtime (compute sprite patterns, build level layouts from compressed data, use lookup tables with computed indices).

**Solution**: The PPU write log captures the RESULT regardless of how it was generated. For a faithful clone, capture the output rather than trying to replicate the generation algorithm. For a deep remake, trace backwards from the PPU write to find the source data and decompression routine.

#### Pitfall 4: Undocumented Hardware Behavior
NES games sometimes rely on undocumented CPU behavior (unofficial opcodes), PPU quirks (open bus values, palette mirroring edge cases), or mapper-specific hardware features.

**Solution**: Test against a reference emulator (Mesen) with automated visual comparison. Our visual comparison tests already do this. Add a test for each game that compares frame output against a reference screenshot.

#### Pitfall 5: Audio is a Separate Challenge
The NES APU (Audio Processing Unit) is a complex synthesis engine with pulse waves, triangle wave, noise, and DPCM sample playback. Most NES emulators implement audio separately from video.

**Solution**: Implement APU register tracking first (log writes to $4000-$4017), then build audio synthesis. For enhanced remakes, the register log can drive a modern synthesizer that produces higher-quality audio with the same musical content.

#### Pitfall 6: State-Dependent Graphics
The same screen position can show different graphics depending on game state (items collected, doors opened, bosses defeated). Static extraction captures one state; a faithful clone needs all states.

**Solution**: Use the emulator to play through the entire game with automated input sequences, capturing state snapshots at each distinct screen configuration. Build a state machine that maps game variables to visual variants.

#### Pitfall 7: Timing-Sensitive Game Logic
Some games use frame-perfect timing for difficulty, animation speed, or physics. A clone that runs at a different frame rate or with different timing will feel wrong.

**Solution**: The emulator's fixed frame rate (60.0988 fps NTSC) ensures timing matches. For a modern engine remake, run game logic at the original frame rate and decouple rendering (which can run at any rate with interpolation).

---

## Part 4: Roadmap to a Modern NES Platform

### Phase 1: Solid Emulation Core (DONE — v0.3)
- Complete 6502 CPU ✓
- PPU with background + sprite rendering ✓
- 10 mappers (90% coverage) ✓
- Browser (AOT WASM) + Desktop runners ✓
- 140 tests ✓

### Phase 2: Enhanced Emulation
- APU audio synthesis (pulse, triangle, noise, DPCM)
- Save states (serialize full emulator state)
- Rewind (ring buffer of recent states)
- Cycle-accurate PPU for games that need it
- Controller 2 support
- Zapper (light gun) support
- Remaining mappers for 97%+ coverage

### Phase 3: Semantic Layer
- Per-game configuration database (RAM address meanings, sprite IDs)
- Auto-detection heuristics (player sprite, health, score)
- Game state extraction API
- Tile fingerprinting and classification

### Phase 4: Enhancement Engine
- HD tile override system (tile hash → HD texture)
- Shader-based upscaling (xBRZ, HQx, CRT simulation)
- Widescreen rendering for compatible games
- Enhanced audio (instrument replacement, reverb)
- Mod/plugin API (Lua or C# scripting)

### Phase 5: ROM Intelligence
- Automated ROM analysis pipeline
- 6502 decompiler with control flow analysis
- Data structure identification (level formats, sprite tables)
- Exportable game data packages (JSON/PNG/MIDI)
- Comparison tools (diff two ROM versions, find changes)

### Phase 6: Remake Toolkit
- Visual level editor backed by emulator verification
- Sprite editor with real-time preview in emulator
- Music tracker that writes NES APU format
- Gameplay parameter tuning (speed, damage, AI) with live preview
- Export to standalone game (no emulator required)

---

## Technical Specifications

### Emulator Performance Budget

| Operation | Per Frame | Target Time | Actual Time |
|-----------|-----------|-------------|-------------|
| CPU steps | ~15,000 | <3ms | ~2.5ms |
| PPU ticks | ~89,000 | <1ms | ~0.8ms |
| BG render | 61,440 px | <1ms | ~0.9ms |
| Sprite render | 64 sprites | <0.5ms | ~0.3ms |
| Canvas push | 245,760 B | <0.5ms | ~0.6ms |
| **Total** | | **<6ms** | **~5.1ms** |

### Supported Platforms

| Platform | Technology | Performance | Status |
|----------|-----------|-------------|--------|
| Browser | Blazor WASM + AOT | 60-100 FPS | ✓ Working |
| Windows Desktop | WinForms | ~195 FPS | ✓ Working |
| Cross-platform | .NET MAUI | ~150+ FPS | Planned |
| Mobile | .NET MAUI iOS/Android | ~60+ FPS | Planned |

### File Format: Game Enhancement Pack

```json
{
  "game": {
    "title": "The Legend of Zelda",
    "romHash": "sha256:...",
    "mapper": 1,
    "region": "NTSC"
  },
  "tiles": {
    "overrides": {
      "a1b2c3d4...": "hd-tiles/grass-01.png",
      "e5f6a7b8...": "hd-tiles/tree-01.png"
    }
  },
  "audio": {
    "overrides": {
      "overworld": "audio/overworld-orchestral.ogg",
      "dungeon": "audio/dungeon-ambient.ogg"
    }
  },
  "gameplay": {
    "speedMultiplier": 1.0,
    "startingHearts": 3,
    "damageMultiplier": 1.0
  },
  "display": {
    "upscaleFilter": "xBRZ",
    "upscaleScale": 4,
    "crtEffect": false,
    "widescreen": false
  }
}
```
