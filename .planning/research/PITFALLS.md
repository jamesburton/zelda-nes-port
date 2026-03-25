# Domain Pitfalls

**Domain:** NES ROM Decoder + Blazor WebAssembly Game Recreation
**Researched:** 2026-03-25

## Critical Pitfalls

Mistakes that cause rewrites or major issues.

### Pitfall 1: Per-Call Canvas Interop (Performance Cliff)

**What goes wrong:** Using a Blazor canvas library (Blazor.Extensions.Canvas, Excubo) that makes one JS interop call per draw operation. Rendering a single NES frame requires ~500+ draw calls. At 60fps, this creates 30,000+ interop round-trips per second.

**Why it happens:** Canvas wrapper libraries look convenient and "the right way" for Blazor. Developers don't realize the interop cost until performance testing.

**Consequences:** Frame rate drops to 5-15fps. Game is unplayable. Requires complete rendering architecture rewrite.

**Prevention:** Use the pixel buffer pattern from day one. Build the entire 256x240 RGBA frame in a C# byte array, push to JS canvas via a single `putImageData` call per frame. PacManBlazor proves this works at 60fps.

**Detection:** If you're calling `FillRectAsync`, `DrawImageAsync`, or similar canvas methods in a loop during rendering, you've hit this pitfall.

### Pitfall 2: Zelda Uses CHR-RAM, Not CHR-ROM

**What goes wrong:** Attempting to extract tile graphics from a CHR-ROM section that doesn't exist. The iNES header reports 0 CHR-ROM banks. Developers expecting CHR data after PRG data find nothing.

**Why it happens:** Most NES games have CHR-ROM (tile data in a separate ROM chip). Zelda is different -- it stores tile patterns in PRG-ROM banks and copies them to CHR-RAM at runtime. The iNES header correctly reports chr_banks=0.

**Consequences:** Tile extraction code fails silently or produces garbage. Hours lost debugging "where are the graphics?"

**Prevention:** Read CHR bank count from iNES header byte 5. If 0, tiles are in PRG-ROM. For Zelda specifically: tile data is in Banks 0-3 of PRG-ROM. Bank 2 ($807F-$8F4F) contains Link sprites, items, text. Banks contain tile patterns that the game copies to PPU VRAM 0000-1FFF at runtime.

**Detection:** iNES header byte 5 == 0. This is the signal.

### Pitfall 3: Blazor Component Re-rendering for Game State

**What goes wrong:** Using Blazor's reactive rendering (`StateHasChanged()`, `@bind`, component parameters) to update game visuals. Every state change triggers Blazor's virtual DOM diffing engine.

**Why it happens:** It's the "Blazor way" for UI. Developers naturally reach for it.

**Consequences:** Blazor's reconciliation engine is designed for UI updates at human speed (clicks, form inputs), not 60fps game state changes. Frame budget destroyed by DOM diffing.

**Prevention:** The game canvas is a single `<canvas>` HTML element that Blazor never re-renders. All visual updates happen through direct JS interop to the canvas context. Only use Blazor components for non-game UI (settings, file upload dialog).

**Detection:** If `StateHasChanged()` appears anywhere in the game loop code path, this is the pitfall.

### Pitfall 4: Overworld Map Compression Misunderstanding

**What goes wrong:** Trying to decode overworld screens as flat 16x11 tile grids. The actual format uses column-based compression that references shared column definitions.

**Why it happens:** The compression scheme is non-obvious. Without reading the Computer Archaeology documentation carefully, developers assume a straightforward tile grid.

**Consequences:** Garbled overworld maps. Wasted time reverse-engineering a format that's already documented.

**Prevention:** Study the actual format: the overworld has 150 column definitions ($15BD8-$15F9B), each column is a vertical strip of tiles. Each screen references which columns make up its layout ($15418-$15BD7). Decode columns first, then assemble screens from column references.

**Detection:** If your overworld rendering shows repeating garbage or seemingly random tiles, you're likely reading raw bytes instead of dereferencing column pointers.

## Moderate Pitfalls

### Pitfall 5: Ignoring NES Palette Constraints

**What goes wrong:** Applying arbitrary RGB colors to decoded tiles. NES has a fixed 64-color system palette. Each sprite/background palette is 4 colors chosen from this system palette. Tiles reference palette indices, not RGB values.

**Prevention:** Implement the full palette pipeline: system palette (64 fixed RGB values) -> palette tables from ROM (4 colors per palette, multiple palettes) -> tiles reference palette index (0-3) -> lookup chain to final RGB. The palette tables are at known ROM offsets ($19300-$193FF for sprite palettes).

### Pitfall 6: Async Game Loop Timing Jitter

**What goes wrong:** Using `await` for JS interop calls within the game update loop. Each await yields the thread, and resumption timing is unpredictable in a browser environment.

**Prevention:** Use synchronous `[JSImport]`/`[JSExport]` attributes for frame-critical interop (input polling, frame buffer push). Batch async operations (audio commands, save state) and flush them outside the critical path. The game loop itself should be invoked synchronously from JS via `requestAnimationFrame`.

### Pitfall 7: MMC1 Bank-Switching Confusion

**What goes wrong:** Reading data from the wrong bank because the decoder doesn't account for how MMC1 maps banks to CPU address space. ROM offset $15418 doesn't directly map to that position in the raw file.

**Prevention:** Understand the mapping: iNES ROM file = 16-byte header + (bank0)(bank1)...(bank7), each 16KB. Bank N starts at file offset (16 + N * 16384). CPU address $8000-$BFFF maps to the swappable bank. CPU address $C000-$FFFF always maps to Bank 7. When documentation says "address $15418", convert: $15418 = file offset 0x15418 = 16 + 5*16384 + offset_within_bank. The 16-byte header offset matters.

### Pitfall 8: WebAssembly Download Size Bloat

**What goes wrong:** The published Blazor WASM app is 20-40MB, causing unacceptable load times. Users abandon before the game loads.

**Prevention:**
- Enable AOT compilation (better runtime perf but increases download ~2x)
- Enable Brotli compression (reduces transfer by ~70%)
- Use .NET 10's framework asset preloading
- Do NOT include SkiaSharp (adds ~8MB compressed)
- Trim unused assemblies: `<PublishTrimmed>true</PublishTrimmed>`
- Target realistic size: ~5-8MB compressed with AOT, ~2-3MB without AOT
- Consider lazy-loading game data (JSON/PNG) after initial app load

### Pitfall 9: Sprite Priority and Transparency

**What goes wrong:** Sprites render on top of everything, or transparent pixels show as black/white instead of the background.

**Prevention:** NES has specific sprite priority rules: sprites can be behind or in front of background tiles (per-sprite flag). Color index 0 in any palette is always transparent. Implement compositing in the correct order: background tiles -> behind-background sprites -> foreground sprites. The pixel buffer approach makes this straightforward -- just skip writing pixels for transparent indices.

### Pitfall 10: Enemy AI is State Machine, Not Random

**What goes wrong:** Implementing enemy movement as random walk. Enemies look wrong because the original uses specific state machines (chase toward player, patrol pattern, flee when hit).

**Prevention:** Each enemy type has documented behavior patterns. Reference Computer Archaeology disassembly for the actual AI routines. Key patterns: Octoroks walk in cardinal directions and change direction on wall collision. Moblins patrol paths. Wizzrobes teleport on a timer. Darknuts only take damage from behind. These are deterministic state machines, not random movement.

## Minor Pitfalls

### Pitfall 11: NES Aspect Ratio

**What goes wrong:** Rendering 256x240 pixels at 1:1 pixel aspect ratio. The NES PPU output was displayed on CRT TVs with non-square pixels (roughly 8:7 pixel aspect ratio).

**Prevention:** For pixel-perfect milestone, render at 256x240 with square pixels and CSS scaling. This is how emulators typically display. The "faithful feel" milestone can optionally apply 8:7 PAR correction for CRT-accurate proportions.

### Pitfall 12: Keyboard Input Ghosting

**What goes wrong:** Diagonal movement doesn't work because browser keyboard events have ghosting limitations (certain key combinations don't register).

**Prevention:** Use `keydown`/`keyup` to maintain a pressed-keys state map. Poll this map from C# rather than reacting to individual key events. Most modern keyboards handle arrow key combinations fine. Test common key combos early.

### Pitfall 13: JSON Serialization of byte[]

**What goes wrong:** Tile data and pixel arrays serialized as JSON arrays of numbers, creating enormous files (a 16KB bank becomes ~80KB of JSON text).

**Prevention:** Use Base64 encoding for binary data within JSON. Or better: keep tile data as PNG files (already compressed) and only serialize structural data (map layouts, enemy tables) as JSON. The decoder should output PNGs for graphics and JSON for metadata.

## Phase-Specific Warnings

| Phase Topic | Likely Pitfall | Mitigation |
|-------------|---------------|------------|
| ROM Parsing | CHR-RAM confusion (#2) | Check iNES byte 5 first. Read ComputerArcheology docs. |
| Tile Decoding | Palette pipeline (#5) | Implement full NES palette chain, don't shortcut to arbitrary colors |
| Overworld Maps | Column compression (#4) | Decode column definitions before screen assembly |
| Blazor Canvas Setup | Per-call interop (#1) | Pixel buffer pattern from day one. No canvas wrapper libraries. |
| Game Loop | Component re-rendering (#3), Async jitter (#6) | Canvas bypasses Blazor rendering. Sync interop in hot path. |
| Combat / Enemies | Random AI assumption (#10) | Study disassembly. Each enemy type is a specific state machine. |
| Sprite Rendering | Priority/transparency (#9) | Implement NES sprite priority rules. Color 0 = transparent. |
| Deployment | WASM size bloat (#8) | Trim, compress, no SkiaSharp, lazy-load data |
| Dungeon System | Bank offset math (#7) | Build a bank-to-file-offset utility function. Test against known values. |
| Audio | Latency and synthesis complexity | Start with pre-recorded audio files. Upgrade to synthesis later if needed. |

## Sources

- [PacManBlazor - Canvas Performance](https://github.com/SteveDunn/PacManBlazor) - Demonstrates working 60fps pattern
- [Blazor JS Interop Performance](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/javascript-interoperability?view=aspnetcore-10.0) - Official Microsoft interop guidance
- [Computer Archaeology - Zelda](https://www.computerarcheology.com/NES/Zelda/) - ROM structure, tile storage, map compression
- [Computer Archaeology - Zelda Hardware](https://www.computerarcheology.com/NES/Zelda/Hardware.html) - CHR-RAM, VRAM layout
- [Data Crystal - Zelda ROM Map](https://datacrystal.tcrf.net/wiki/The_Legend_of_Zelda/ROM_map) - Exact offsets for all data tables
- [NESdev Wiki - MMC1](https://www.nesdev.org/wiki/MMC1) - Bank switching mechanics
- [NESdev Wiki - iNES](https://www.nesdev.org/wiki/INES) - Header format, CHR-ROM vs CHR-RAM detection
- [Blazor.Extensions.Canvas Issue #66](https://github.com/BlazorExtensions/Canvas/issues/66) - putImageData support gaps
- [dotnet/aspnetcore Issue #14698](https://github.com/dotnet/aspnetcore/issues/14698) - WASM JS interop array performance
- [NES APU Wiki](https://www.nesdev.org/wiki/APU) - Audio hardware documentation
