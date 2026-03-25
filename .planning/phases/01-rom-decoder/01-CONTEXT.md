# Phase 1: ROM Decoder - Context

**Gathered:** 2026-03-25
**Status:** Ready for planning

<domain>
## Phase Boundary

A C# .NET CLI tool (ZeldaDecoder) that reads zelda.nes and outputs complete, accurate game data as structured JSON and organized PNG sprite sheets. Covers tile/sprite extraction, palette handling, overworld/dungeon map layouts, enemy placements, item/shop/cave data, and audio sequence data. The Blazor game engine and all other platform targets are separate phases.

</domain>

<decisions>
## Implementation Decisions

### Output Organization
- Nested directory structure organized by domain: graphics/, overworld/, dungeons/, enemies/, items/, audio/
- Each domain folder contains its related JSON and PNG files together
- Output directory defaults to ./output/ but is configurable via -o/--output flag
- A top-level manifest.json lists all exported files with types and metadata (tile counts, screen counts, etc.)
- Visual preview images generated: full overworld map composite + individual dungeon room previews

### CLI Design
- Project name: ZeldaDecoder, executable: zelda-decoder
- Subcommand architecture: `zelda-decoder tiles zelda.nes`, `zelda-decoder overworld zelda.nes`, `zelda-decoder dungeons zelda.nes`, `zelda-decoder all zelda.nes` — each subcommand runs independently
- Progress bar shown by default during extraction
- -v/--verbose flag for detailed step-by-step output
- -q/--quiet flag for silent operation (errors only)
- Default behavior: warn-and-continue on corrupt/unexpected ROM data (log warning, skip section, continue)
- --strict flag available to fail fast on first error
- Exit codes reflect success/partial-success/failure

### Sprite Sheet Layout
- Per-tileset PNG sprite sheets: overworld-tiles.png, dungeon-tiles.png, sprites.png, hud.png, title-screen.png
- Tiles laid out in grid format within each sheet (e.g., 16x16 grid of 8x8 tiles)
- Default palette applied to tiles for visual correctness; palettes.json provides full palette mapping for runtime re-coloring
- Transparent PNGs by default (palette index 0 = alpha transparency)
- --alpha-color flag to specify alternative background color (e.g., --alpha-color #FF00FF for magenta)
- Configurable export scale via --scale flag (default 1x, supports 2x, 4x for easier visual inspection)

### JSON Data Structure
- Separate JSON files per domain matching the directory structure: screens.json, quest1.json, quest2.json, enemies.json, placements.json, items.json, caves.json, sequences.json, palettes.json
- Human-readable field names as primary (tileId, screenX, enemyType, health)
- Each object includes a "_rom" nested object with original ROM addresses and raw byte values for traceability
- Overworld screens indexed by grid coordinates (row, col) matching the 16x8 overworld grid, with screenId as secondary identifier
- Screen tile data uses tile ID references with a separate tile-definitions lookup (maps IDs to properties: walkable, type, sprite sheet coordinates)

### Claude's Discretion
- Internal ROM parsing strategy and bank-switching logic
- Exact progress bar implementation library
- JSON serialization approach (System.Text.Json vs Newtonsoft)
- Tile definition schema details beyond the agreed-upon fields
- Audio sequence data format (depends on what's extractable from ROM)
- Error message formatting and logging framework choice

</decisions>

<specifics>
## Specific Ideas

- Subcommand design inspired by tools like pg_dump and ffmpeg — each command does one domain well
- Manifest.json should make it trivial for the Blazor app to discover and load all assets without hardcoded paths
- Preview images serve as visual regression tests for decoder correctness
- The "_rom" layer in JSON enables debugging by cross-referencing with hex editors or NES documentation

</specifics>

<code_context>
## Existing Code Insights

### Reusable Assets
- None — greenfield project, no existing code

### Established Patterns
- None yet — this phase establishes the foundational patterns for the project

### Integration Points
- Output files (JSON + PNGs) will be consumed by the Blazor WebAssembly game engine in Phase 2
- manifest.json serves as the contract between decoder output and game engine input
- Palette JSON enables runtime re-coloring without re-decoding

</code_context>

<deferred>
## Deferred Ideas

None — discussion stayed within phase scope

</deferred>

---

*Phase: 01-rom-decoder*
*Context gathered: 2026-03-25*
