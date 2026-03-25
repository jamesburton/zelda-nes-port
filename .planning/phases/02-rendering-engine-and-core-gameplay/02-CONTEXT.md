# Phase 2: Rendering Engine and Core Gameplay - Context

**Gathered:** 2026-03-25
**Status:** Ready for planning

<domain>
## Phase Boundary

A playable Blazor WebAssembly application where the player can navigate the full overworld and dungeons at 60fps with basic sword combat. Loads decoded JSON/PNG data from Phase 1's output. Delivers pixel-perfect NES-accurate rendering at 256x240, grid-aligned player movement, screen-scroll transitions, cave/dungeon entry, HUD, and basic sword attack. Advanced weapons, enemies with AI, boss fights, and progression systems are Phase 3.

</domain>

<decisions>
## Implementation Decisions

### Rendering Pipeline
- Load all decoder JSON files (screens.json, palettes.json, quest1/2.json, etc.) at startup via HttpClient + manifest.json discovery — zero file I/O at runtime, all data in memory (~2MB)
- Pre-render palette variants at load time: for each tile x palette combination, pre-compute RGBA pixel arrays stored in lookup[tileId][paletteId] — zero per-pixel palette math during rendering
- NES-faithful sprite priority layering: background tiles first, sprites in priority order (sprite 0 highest), behind-background sprites render between BG and priority mask
- HUD rendered as fixed tile region in top 56 pixels (rows 0-6 of tile grid), matching NES layout exactly — not HTML overlay. Game world renders in remaining 184 pixels below HUD
- PNG sprite sheets loaded as texture atlases in memory

### Screen Transitions
- Overworld screen-scroll: snappier than NES original — ~16 frames (~267ms at 60fps). Player freezes during scroll. Old screen scrolls out, new screen scrolls in from the edge
- Cave and dungeon entry: NES-faithful column-by-column cascade wipe effect — exact recreation of the hardware transition
- Dungeon room-to-room: same scroll mechanic as overworld (scroll in the direction of the door)
- Player position during transitions: freeze and reposition — after scroll completes, player appears at the opposite edge of the new screen

### Player Movement Feel
- NES grid-aligned movement: Link moves in 1-pixel increments, snaps to 8-pixel grid for alignment. Speed: 1.5 pixels/frame (~90px/sec). Direction changes only when grid-aligned
- Metatile collision map: each 16x16 metatile has a collision type (walkable, solid, water, stairs, etc.). Link's hitbox checked against metatile grid
- Two-frame NES walking animation: alternates between 2 sprite frames every 8 pixels of movement, one idle frame per direction
- NES-faithful sword attack: ~12 frame thrust, Link freezes during attack, sword hitbox extends one tile in facing direction. No combo/charge (Phase 3)

### Game Loop Architecture
- C# game loop via JS interop: Blazor registers JS requestAnimationFrame callback that calls into C# Tick() method. C# runs Update() + Render(), writes pixel buffer, JS does single putImageData
- Game state organization: Claude's discretion (state machine + game objects recommended)
- Keyboard mapping: Arrow keys = D-pad, Z = sword (B), X = item (A), Enter = Start, Shift = Select
- Include a settings toggle to switch between ArrowKeys+Z/X and WASD+J/K input schemes
- Blazor WASM project added to existing ZeldaDecoder.sln as ZeldaGame project alongside ZeldaDecoder CLI

### Claude's Discretion
- Game state architecture (state machine vs ECS vs hybrid — state machine + game objects recommended)
- Blazor project internal folder structure (Engine/, Game/, Components/, etc.)
- JS interop implementation details (marshalling pixel buffer, input capture mechanism)
- Enemy rendering and placeholder behavior for Phase 2 (enemies visible but AI/combat is Phase 3 except basic damage)
- Loading screen design during startup data fetch
- Canvas scaling approach for displaying 256x240 in modern browser viewports

</decisions>

<specifics>
## Specific Ideas

- Snappier scroll transitions (~16 frames vs NES ~32) is a deliberate deviation for better feel — first "faithful feel" adjustment
- The column-by-column cascade wipe for cave/dungeon entry is a signature NES Zelda visual that should be preserved exactly
- putImageData pattern is non-negotiable (from PROJECT.md) — the entire rendering pipeline builds around writing a 256x240 RGBA byte array each frame
- Decoder output in wwwroot/game-data/ means the Blazor app serves it as static assets — no API needed

</specifics>

<code_context>
## Existing Code Insights

### Reusable Assets
- ScreenLayout.cs (Overworld/): Screen data model with Row, Col, TileGrid — can inform game-side screen model
- RoomLayout.cs (Dungeons/): Dungeon room model with tile grids and door states
- PaletteSet.cs / NesPalette.cs (Palettes/): NES system palette and palette set models — could be shared or adapted for runtime palette lookup
- PatternTable.cs (Tiles/): 256-tile pattern table model with pixel data extraction
- Metatile.cs (Tiles/): 2x2 tile grouping model with collision properties

### Established Patterns
- .NET 10 with System.Text.Json for serialization
- SixLabors.ImageSharp for image operations (may not be needed in game — pixel buffer is raw RGBA)
- Domain-based folder organization (Rom/, Tiles/, Overworld/, etc.)
- TDD with xUnit test project alongside source

### Integration Points
- output/ directory with decoder JSON + PNGs → copied to wwwroot/game-data/ for Blazor static serving
- manifest.json → game engine discovers available data files
- screens.json → 128 overworld screens with row/col indexing and tile ID grids
- quest1.json / quest2.json → dungeon room layouts
- palettes.json → palette-to-tile mappings for runtime re-coloring
- Sprite sheet PNGs → texture atlas source for tile rendering

</code_context>

<deferred>
## Deferred Ideas

None — discussion stayed within phase scope

</deferred>

---

*Phase: 02-rendering-engine-and-core-gameplay*
*Context gathered: 2026-03-25*
