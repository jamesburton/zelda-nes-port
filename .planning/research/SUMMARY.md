# Project Research Summary

**Project:** Zelda NES Port (ROM Decoder + Blazor Game Engine)
**Domain:** NES ROM Decoder + Blazor WebAssembly Game Recreation
**Researched:** 2026-03-25
**Confidence:** HIGH

## Executive Summary

This project is a two-part system: a .NET 10 CLI decoder that extracts structured data from the Legend of Zelda NES ROM, and a Blazor WebAssembly game engine that consumes that data to recreate the game in the browser. The decoder is a one-time offline tool; the game is the permanent artifact. Experts build this type of project by treating the decoder and engine as separate concerns connected by a stable JSON + PNG data contract, so the engine is never tightly coupled to ROM binary format details. The Zelda ROM is among the most comprehensively documented in the retro computing community — Computer Archaeology and Data Crystal publish exact byte offsets for every data table, making the decoder phase largely mechanical once the documentation is understood.

The critical technical recommendation is the pixel buffer rendering pattern: the engine must compose every NES frame (256x240 pixels) as a C# byte array and push it to the JavaScript canvas in a single interop call per frame. Every alternative — Blazor canvas wrapper libraries, Blazor component re-rendering, per-shape draw calls — fails catastrophically at 60fps. This architecture is proven by PacManBlazor and is non-negotiable for the game to be playable. The rest of the stack is deliberately minimal: .NET 10 LTS for longevity, AOT compilation for consistent frame timing, System.Text.Json source generators for AOT-compatible serialization, and SixLabors.ImageSharp for PNG export. No significant third-party dependencies are needed outside of audio.

The primary risks are all known upfront and all avoidable. Zelda's tile graphics live in PRG-ROM banks (not CHR-ROM — the iNES header correctly reports chr_banks=0), the overworld uses column-based compression (not a flat tile grid), and the MMC1 mapper requires bank-offset arithmetic to read data at documented addresses. None of these are surprises — they are documented at Computer Archaeology. Audio is the only high-uncertainty area: Web Audio API synthesis is the only viable browser audio path, but NES APU emulation complexity justifies deferring audio to a later phase so it does not block a playable game.

## Key Findings

### Recommended Stack

The stack is deliberately minimal. .NET 10 (LTS, supported to Nov 2028) covers both the decoder CLI and the Blazor WASM game with a single toolchain. The decoder requires zero third-party dependencies beyond `SixLabors.ImageSharp` for PNG output — ROM parsing uses built-in `BinaryReader` + `Span<byte>`, JSON uses `System.Text.Json` with source generators for AOT compatibility. The game engine requires one thin JavaScript module (~100 lines) for canvas rendering and one optional audio module, with `KristofferStrube.Blazor.WebAudio` as the C# bridge to the Web Audio API. AOT compilation via the `wasm-tools` workload is required in the game project for consistent 60fps frame timing.

Every evaluated alternative was explicitly rejected with rationale: Blazor.Extensions.Canvas (unmaintained 2021, per-call interop) and Excubo.Blazor.Canvas (still wraps individual canvas ops) are fatal for 60fps; SkiaSharp adds 8MB download overhead for 256x240 rendering; NAudio is desktop-only and cannot run in WASM; .NET 9 expires Nov 2026 and is not suitable for a new project; Newtonsoft.Json is not AOT-friendly. The custom stack is the correct stack.

**Core technologies:**
- `.NET 10 (LTS)`: Runtime for decoder CLI and Blazor WASM — LTS until Nov 2028, best Blazor interop and AOT support
- `Blazor WebAssembly Standalone`: Browser game host — standalone template, offline-capable, no server dependency
- `Custom JS pixel buffer (renderer.js)`: Frame rendering — one `putImageData` per frame is the only pattern that achieves 60fps
- `[JSImport]`/`[JSExport]` attributes: C#-to-JS bridge — direct WASM-to-JS calls without marshalling overhead in .NET 10
- `AOT compilation (wasm-tools workload)`: Performance — eliminates JIT warmup, essential for consistent frame timing
- `SixLabors.ImageSharp 3.1.x`: PNG export — pure C#, no native dependencies, cross-platform
- `System.Text.Json (source-generated)`: JSON serialization — built-in, AOT-compatible, zero extra dependency
- `KristofferStrube.Blazor.WebAudio`: Audio — C# wrapper for Web Audio API, only viable browser audio path
- `xUnit + bUnit + Verify (VerifyTests)`: Testing — decoder snapshot tests against known-good ROM offsets, Blazor component tests

### Expected Features

The decoder must produce complete, accurate output before the game can be built. Partial decoder output means the engine is built on incomplete foundations — this ordering is non-negotiable and is enforced by the feature dependency chain. The game's must-have features are table stakes for "NES game in a browser": correct rendering, 60fps, overworld navigation, combat, and dungeon access. Differentiators like complete enemy AI, audio, Second Quest, and save state transform it from a tech demo into the actual game.

**Must have (table stakes — Decoder):**
- iNES header parsing + PRG bank extraction — foundation for all other extraction
- Tile/sprite decoding with full NES palette application — visual assets, the most tangible decoder output
- PNG sprite sheet export — consumable visual output for the game engine
- Overworld map extraction (128 screens, column-compressed format) — defines the game world
- Dungeon room extraction (42 templates, both quests) — 9 dungeons with unique layouts
- Enemy data extraction (type tables, placement, stats) — required for any combat
- Item/shop data extraction — items, prices, cave contents
- JSON output for all structured data — machine-readable contract consumed by the engine

**Must have (table stakes — Game Engine):**
- 256x240 pixel-perfect rendering at 60fps — the core NES accuracy promise
- Player movement (4-directional, grid-aligned) + tile-based collision detection
- Screen-to-screen scroll transitions — iconic Zelda mechanic
- Sword attack (4-directional, basic combat)
- Overworld + dungeon rendering loaded from decoded JSON
- Keyboard input, HUD (hearts, rupees, items)

**Should have (differentiators):**
- All enemy types with faithful AI state machines — most ports approximate; fidelity is a differentiator
- All 9 boss encounters with unique attack patterns
- All items and weapons functional (boomerang, bow, bombs, candle, etc.)
- Audio playback (music + SFX) via Web Audio API APU synthesis
- Save/continue system via localStorage or IndexedDB
- Item gating and progression (raft, ladder, power bracelet, stepladder)
- Second Quest support (data already at known ROM offsets $18D00-$192FF)

**Defer (v2+):**
- Touch and gamepad controls — keyboard-first for MVP
- Widescreen/HD rendering — breaks pixel-perfect promise; CSS scaling is sufficient
- Speed running features, modding tools, ROM distribution
- Map editor or other authoring tools

### Architecture Approach

The system is two applications connected by a data contract (JSON + PNG files written to `wwwroot/data/`). The decoder runs once at build/setup time. The game engine loads those files at startup and never touches the ROM binary. This clean separation means the decoder can be developed and tested independently, and other future platforms (TypeScript, Godot, Unity) can consume the same data contract without rewriting decoder logic. The JavaScript layer is intentionally thin — four small modules (renderer, game loop driver, audio, input) — with all game logic in C#.

**Major components — Decoder:**
1. `Rom/RomParser` — reads 16-byte iNES header, extracts 8x16KB PRG banks as byte arrays; gateway for all extractors
2. `Tiles/TileDecoder` + `PaletteTable` — decodes 2bpp NES tiles (16 bytes → 8x8 pixels), applies NES 64-color system palette via ROM palette tables
3. `Maps/OverworldExtractor` + `DungeonExtractor` — decodes column-compressed overworld (150 column defs → 128 screens) and dungeon room templates (42 templates, both quests)
4. `Enemies/EnemyExtractor`, `Items/ItemExtractor`, `Audio/MusicExtractor` — table extraction at known ROM offsets
5. `Output/JsonExporter` + `SpriteSheetExporter` — all output; ImageSharp for PNG rendering

**Major components — Game Engine:**
1. `Engine/GameLoop` — fixed-timestep 60fps update driven by JS `requestAnimationFrame`; `[JSInvokable] Tick(timestamp)` entry point
2. `Rendering/FrameBuffer` — 256x240 RGBA `byte[]`; all tile, sprite, and HUD compositing happens here; pushed to JS in one call per frame
3. `Rendering/TileRenderer` + `SpriteRenderer` + `HudRenderer` + `TransitionRenderer` — compositing layers into the frame buffer in correct NES priority order
4. `Engine/GameState` — top-level state machine (Title, FileSelect, Overworld, Dungeon, Inventory, GameOver, DeathAnimation)
5. `Engine/Physics` + `Entities/Player` + `Entities/EnemyManager` + `Entities/ProjectileManager` — movement, tile collision, combat
6. `Engine/Items/ItemSystem` + `Engine/Dungeons/DungeonManager` — inventory, item gating, door states, key tracking, triforce
7. `Input/InputManager` + `Audio/AudioManager` — keyboard state polling via JS typed array, audio command dispatch

**JavaScript modules (thin layer):**
1. `renderer.js` — owns canvas element, receives pixel buffer, calls `putImageData`
2. `gameloop.js` — `requestAnimationFrame` → calls C# `GameLoop.Tick(timestamp)`
3. `input.js` — `keydown`/`keyup` events → typed array state map polled by C#
4. `audio.js` — Web Audio API oscillators, gain nodes, AudioWorklet for NES channel synthesis

### Critical Pitfalls

1. **Per-call canvas interop (guaranteed performance failure)** — Do not use Blazor.Extensions.Canvas or Excubo. A single NES frame requires 500+ draw calls; at 60fps that is 30,000 interop round-trips per second. Frame rate drops to 5-15fps and the game is unplayable. Use the pixel buffer pattern from day one — it cannot be retrofitted once game logic is layered on top.

2. **CHR-RAM vs CHR-ROM confusion (silent failure)** — Zelda has 0 CHR-ROM banks (iNES header byte 5 = 0). Tile graphics are in PRG-ROM banks 0-3. Attempting to read a CHR section that does not exist produces silent failure or garbage. Check header byte 5 first; read Computer Archaeology documentation before touching tile extraction.

3. **Blazor component re-rendering for game state (fatal for 60fps)** — `StateHasChanged()` in the game loop path triggers Blazor's virtual DOM diffing engine at 60fps. The `<canvas>` element must be outside Blazor's rendering lifecycle entirely. Blazor components are for non-game UI only (settings, file upload).

4. **Overworld column-compression misunderstanding (garbled maps)** — Screens are not flat 16x11 tile grids. Each screen references column definitions (150 columns at $15BD8-$15F9B). Decode column definitions first, then assemble screens by column pointer lookup. Flat-reading raw bytes produces garbage tile output.

5. **Async in the game loop hot path (timing jitter)** — `await` inside the update/render cycle yields the thread; resumption timing is unpredictable in a browser environment. Use synchronous `[JSImport]`/`[JSExport]` for frame-critical calls (input poll, frame buffer push). Batch audio and save commands and flush them outside the 16ms budget.

## Implications for Roadmap

Based on the feature dependency chain (decoder must precede engine; rendering must precede game logic; movement must precede combat; overworld validates core systems before dungeons add complexity), the research points to a 4-phase structure. Phases are ordered by hard technical dependency, not by feature appeal.

### Phase 1: ROM Decoder

**Rationale:** Everything in the engine depends on decoder output. The decoder produces visually verifiable artifacts (PNG sprite sheets) and inspectable JSON that validate ROM understanding before the engine commits to rendering. This phase has no Blazor dependencies — it is a pure .NET CLI tool with clean, testable output.

**Delivers:** Working CLI that reads `zelda.nes` and writes `overworld.json`, `dungeons.json`, `enemies.json`, `items.json`, `audio.json`, `palettes.json`, and PNG sprite sheets to `wwwroot/data/`.

**Addresses:** All table-stakes decoder features: iNES parsing, PRG bank extraction, tile decoding with full NES palette pipeline, PNG export, overworld column-compressed map extraction, dungeon room templates, enemy data tables, item/shop data, JSON serialization.

**Avoids:**
- CHR-RAM confusion (Pitfall 2): check iNES byte 5, expect 0 CHR banks, tile data is in PRG banks 0-3
- Overworld compression misunderstanding (Pitfall 4): decode 150 column definitions before assembling screens
- MMC1 bank offset math (Pitfall 7): build a `BankToFileOffset(bank, address)` utility function, test against known values from Data Crystal
- JSON binary bloat (Pitfall 13): PNGs for tile graphics, JSON only for structural/metadata

**Research flag:** None needed. ROM format, data offsets, and extraction patterns are thoroughly documented at Computer Archaeology and Data Crystal. Standard patterns apply — this is mechanical work once documentation is read.

### Phase 2: Blazor Canvas Foundation + Minimal Playable Game

**Rationale:** The rendering pipeline is the highest-risk component of the entire project. It must be proven at 60fps before any game logic is layered on top. Discovering a rendering architecture mistake after building combat, AI, and dungeon systems would require a complete rewrite. Establish and validate the pixel buffer pattern first, then build game logic on top of a confirmed foundation.

**Delivers:** Overworld rendering at 60fps, player movement, collision detection, screen transitions, and sword attack. A player can load the game, navigate the overworld, enter screens, and swing a sword.

**Addresses:** All table-stakes game engine features: pixel-perfect 256x240 rendering, fixed-timestep 60fps game loop, player movement, tile-based collision, screen-to-screen scroll transitions, basic sword combat, keyboard input, HUD.

**Uses:** Custom JS `renderer.js` (pixel buffer + `putImageData`), `gameloop.js` (`requestAnimationFrame` → `[JSInvokable]`), synchronous `[JSImport]`/`[JSExport]`, AOT compilation, `input.js` typed array state map.

**Avoids:**
- Per-call canvas interop (Pitfall 1): pixel buffer pattern established on day one; no canvas wrapper libraries
- Blazor component re-rendering (Pitfall 3): `<canvas>` element never touched by Blazor rendering lifecycle
- Async game loop (Pitfall 6): synchronous interop for input polling and frame buffer push
- Sprite priority/transparency (Pitfall 9): compositing order is BG tiles → behind-background sprites → foreground sprites; color index 0 = transparent in every palette

**Research flag:** Needs phase research. The exact `[JSImport]`/`[JSExport]` API surface in .NET 10 for synchronous WASM interop and the `requestAnimationFrame` → `[JSInvokable]` integration pattern benefit from concrete code-level research before implementation. PacManBlazor is the reference implementation but targets an older .NET version. Verify the .NET 10 interop API before starting.

### Phase 3: Complete Game Content

**Rationale:** With a proven rendering and movement foundation, game content can be added systematically. Enemy AI, dungeon systems, items, and boss encounters all build on the same rendering and physics primitives established in Phase 2. Serial addition of content is safer than parallel development with unproven core systems.

**Delivers:** All enemy types with faithful AI (state machines, not random walk), all 9 dungeons for both quests, all boss encounters, all items and weapons functional, full progression system (item gating, triforce collection), dungeon mechanics (doors, keys, map/compass), game over and continue, full HUD and inventory.

**Addresses:** All differentiator features that make this a real game rather than a tech demo. Second Quest reuses the same engine with different dungeon data already decoded — it is low incremental effort within this phase.

**Avoids:**
- Random enemy AI assumption (Pitfall 10): each enemy type is a specific documented state machine; reference Computer Archaeology disassembly — Octoroks change direction on wall collision, Moblins patrol paths, Wizzrobes teleport on timer, Darknuts only take damage from behind
- NES palette constraints (Pitfall 5): the full palette pipeline (system palette → ROM palette tables → tile index → RGB lookup) must be complete and correct from Phase 1; shortcuts produce visually wrong output

**Research flag:** Enemy AI patterns for 20+ enemy types warrant focused research into the Computer Archaeology Zelda disassembly before implementing `EnemyManager`. Boss AI especially — each boss has unique attack patterns, vulnerabilities, and phases that are not guessable from the original gameplay alone.

### Phase 4: Polish — Audio, Save State, Title Screen

**Rationale:** Audio is deferred deliberately. NES APU synthesis (2 pulse + 1 triangle + 1 noise + DPCM channels) is complex enough to constitute its own milestone. The game is fully playable without audio. Save state (localStorage/IndexedDB) and title/file-select screens are low-complexity polish that round out the experience without blocking the critical path.

**Delivers:** Music and SFX via Web Audio API (oscillators, gain nodes, AudioWorklet synthesis or pre-recorded fallback), save/continue via browser storage, title screen, file-select screen, ROM drag-and-drop loading, WASM download size optimization.

**Uses:** `KristofferStrube.Blazor.WebAudio`, custom `audio.js` AudioWorklet, Brotli compression, `PublishTrimmed`, .NET 10 framework asset preloading.

**Avoids:**
- WASM download size bloat (Pitfall 8): enable Brotli, `<PublishTrimmed>true</PublishTrimmed>`, exclude SkiaSharp entirely, lazy-load JSON/PNG data after initial app load; target 5-8MB compressed with AOT
- Audio latency: start with pre-recorded audio files if APU synthesis latency through `Blazor.WebAudio` interop is unacceptable; upgrade to real-time AudioWorklet synthesis in a follow-on iteration

**Research flag:** Audio synthesis needs dedicated research before committing architecture. Web Audio API AudioWorklet for NES APU emulation is niche territory — the timing model between C# APU state updates and JS audio buffer generation needs concrete validation. Prototype `Blazor.WebAudio` with OscillatorNode early in Phase 4 to measure latency before deciding between interop-based synthesis and a pure-JS AudioWorklet fallback.

### Phase Ordering Rationale

- **Decoder before engine:** Hard data dependency — the engine loads decoder output at startup; nothing renders without verified JSON and PNG files
- **Rendering before game logic:** The pixel buffer architecture is the project's highest-risk decision; proving it at 60fps before adding game complexity prevents a rewrite that would require undoing significant work
- **Content before polish:** Audio deferred because APU synthesis is orthogonal to gameplay correctness and complex enough to derail a phase if introduced earlier; the game is 100% playable without sound
- **Overworld and dungeons together in Phase 3 (not split):** Both reuse the same rendering and physics foundation from Phase 2; splitting them into separate phases adds phases without reducing risk, since the dungeon renderer is not meaningfully more complex than the overworld renderer

### Research Flags

Phases likely needing deeper research during planning:
- **Phase 2 (Blazor Canvas Foundation):** `[JSImport]`/`[JSExport]` .NET 10 synchronous interop API, `requestAnimationFrame` → `[JSInvokable]` integration — verify against current .NET 10 Blazor WASM docs and PacManBlazor before coding
- **Phase 3 (Complete Game Content):** Enemy AI routines for 20+ enemy types — Computer Archaeology Zelda disassembly is the source of truth; structured research before `EnemyManager` implementation is time well spent
- **Phase 4 (Audio):** NES APU synthesis via AudioWorklet, `Blazor.WebAudio` latency validation — prototype required before architecture commitment

Phases with standard patterns (skip research-phase):
- **Phase 1 (ROM Decoder):** iNES format and all Zelda ROM offsets are comprehensively documented; implementation is mechanical
- **Phase 2 (game logic within the phase):** Fixed-timestep loop, tile-based collision, and state machine patterns are well-established game development fundamentals

## Confidence Assessment

| Area | Confidence | Notes |
|------|------------|-------|
| Stack | HIGH | All choices validated against official docs and proven implementations (PacManBlazor). Alternatives explicitly evaluated and rejected with documented rationale. |
| Features | HIGH | ROM data offsets documented to the byte at Computer Archaeology and Data Crystal. Feature set bounded by the original game — no speculation required. |
| Architecture | HIGH | Pixel buffer pattern proven by PacManBlazor at 60fps. Component boundaries are clean, derived from the two-application system structure. Anti-patterns documented with specific failure modes and detection criteria. |
| Pitfalls | HIGH | Most pitfalls derived from documented failure modes (interop cost, CHR-RAM architecture, map compression format) with specific prevention steps. Not speculative — based on community knowledge and official Microsoft interop guidance. |

**Overall confidence:** HIGH

### Gaps to Address

- **Audio synthesis latency:** Whether `Blazor.WebAudio` interop adds unacceptable latency for real-time NES APU synthesis is unknown until prototyped. Mitigation: build audio prototype early in Phase 4 before committing to the synthesis architecture. Fallback plan: pre-recorded samples for music tracks, Web Audio API tones for SFX, upgrade to full synthesis post-launch.

- **WASM download size with AOT:** AOT compilation approximately doubles the uncompressed download size. Target with Brotli is 5-8MB. Whether this is acceptable depends on deployment context. Validate with a published test build early in Phase 2 before adding game content that further increases bundle size.

- **Enemy AI completeness:** Computer Archaeology documents many enemy AI routines but some edge cases may require empirical comparison with the original game during Phase 3. This is a known unknown — plan for iterative refinement against gameplay reference videos or the original ROM in an emulator.

- **NES timing precision:** Frame-perfect accuracy for knockback distances, invincibility frame counts, and damage values requires extraction from ROM data tables or disassembly analysis. Initial implementation will approximate; refinement will need testing against original hardware behavior. Flagged as LOW confidence for perfect accuracy, HIGH confidence for functionally correct behavior.

- **Second Quest data validation:** Second Quest dungeon tables ($18D00-$192FF) are documented but need decoder verification to confirm correct extraction before Phase 3 commits to implementing them.

## Sources

### Primary (HIGH confidence)
- [Computer Archaeology - Zelda](https://www.computerarcheology.com/NES/Zelda/) — ROM structure, data organization, enemy AI routines, map compression format
- [Computer Archaeology - Zelda Hardware](https://www.computerarcheology.com/NES/Zelda/Hardware.html) — CHR-RAM architecture, bank layout, VRAM organization
- [Data Crystal - Zelda ROM Map](https://datacrystal.tcrf.net/wiki/The_Legend_of_Zelda/ROM_map) — exact byte offsets for all data tables
- [NESdev Wiki - iNES](https://www.nesdev.org/wiki/INES) — ROM format specification, CHR-ROM vs CHR-RAM detection
- [NESdev Wiki - MMC1](https://www.nesdev.org/wiki/MMC1) — mapper documentation, bank-switching mechanics
- [PacManBlazor (Steve Dunn)](https://github.com/SteveDunn/PacManBlazor) — proven Blazor 60fps game architecture, pixel buffer pattern reference implementation
- [.NET 10 Announcement](https://devblogs.microsoft.com/dotnet/announcing-dotnet-10/) — LTS status, Blazor improvements, byte array interop performance
- [Blazor JS Interop Performance](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/javascript-interoperability?view=aspnetcore-10.0) — official Microsoft interop guidance
- [SixLabors.ImageSharp NuGet](https://www.nuget.org/packages/sixlabors.imagesharp/) — pure C# PNG library

### Secondary (MEDIUM confidence)
- [Blazor .NET 10 Changes (Telerik)](https://www.telerik.com/blogs/net-10-has-arrived-heres-whats-changed-blazor) — Blazor-specific improvements summary
- [Blazor.WebAudio (Kristoffer Strube)](https://github.com/KristofferStrube/Blazor.WebAudio) — Web Audio API C# wrapper; MEDIUM because library maturity less established than core .NET
- [Invent with Python - Zelda Map Data](https://inventwithpython.com/blog/2012/12/10/8-bit-nes-legend-of-zelda-map-data/) — map data analysis and format validation
- [Blazor Game Development (David Guida)](https://www.davidguida.net/blazor-and-2d-game-development-part-1-intro/) — game loop patterns in Blazor
- [Draw Animated Graphics in Blazor (Scott Harden)](https://swharden.com/blog/2021-01-07-blazor-canvas-animated-graphics/) — pixel buffer approach validation

### Tertiary (LOW confidence)
- [NES APU Wiki](https://www.nesdev.org/wiki/APU) — audio hardware documentation; synthesis implementation details require empirical validation

---
*Research completed: 2026-03-25*
*Ready for roadmap: yes*
