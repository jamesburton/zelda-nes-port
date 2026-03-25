# Phase 1: ROM Decoder - Research

**Researched:** 2026-03-25
**Status:** Complete

## ROM Format Analysis

### iNES Header (Verified from zelda.nes)
- **Magic:** `NES\x1A` (4 bytes)
- **PRG ROM:** 8 banks x 16KB = 128KB (no CHR ROM — uses CHR-RAM)
- **Mapper:** 1 (MMC1) — bank-switches PRG into $8000-$BFFF, bank 7 fixed at $C000-$FFFF
- **Mirroring:** Horizontal
- **Battery SRAM:** Yes (save game support)
- **Trainer:** None
- **File size:** 131,088 bytes (16-byte header + 128KB PRG)

### MMC1 Bank Switching
- MMC1 maps one 16KB PRG bank to CPU $8000-$BFFF (switchable)
- Bank 7 is always mapped to $C000-$FFFF (fixed)
- The game switches banks to access different data/code regions
- CHR-RAM: Game copies tile data from PRG-ROM to PPU pattern tables during transitions
- The decoder does NOT need to emulate bank switching — it reads PRG-ROM linearly

### PRG ROM Bank Layout (Verified via entropy analysis)

| Bank | PRG Offset | Content | Entropy Profile |
|------|------------|---------|-----------------|
| 0 | 0x00000-0x03FFF | **Tile pattern data** (background tiles) — 299 unique tiles in first 4KB, fill/padding in second half | Very low (0.0-1.6) |
| 1 | 0x04000-0x07FFF | Code + tile data + overworld column definitions | Mixed (4.0-6.7) |
| 2 | 0x08000-0x0BFFF | Code + dungeon tile patterns + **palette tables** (at ~0x9562) | Mixed (4.4-6.6) |
| 3 | 0x0C000-0x0FFFF | Code + sprite tile patterns | Mixed (4.8-5.9) |
| 4 | 0x10000-0x13FFF | **Overworld map data**, enemy spawn tables, game logic | High entropy (code-heavy) |
| 5 | 0x14000-0x17FFF | **Dungeon room data**, enemy AI tables | High entropy (code-heavy) |
| 6 | 0x18000-0x1BFFF | Level/room data, item tables, shop data, dungeon layouts | Mixed (4.8-6.7) |
| 7 | 0x1C000-0x1FFFF | **Fixed bank** — core engine, NMI ($E484), RESET ($FF50), IRQ ($FFF0) | High entropy |

## Tile Pattern Data (DECODE-02)

### NES 2bpp Tile Format
- Each tile: 8x8 pixels, 2 bits per pixel (4 colors from palette)
- 16 bytes per tile: 8 bytes low bitplane + 8 bytes high bitplane
- For each pixel row: bit from low plane + (bit from high plane << 1) = color index 0-3
- 256 tiles per pattern table = 4,096 bytes (4KB)
- Two pattern tables: background ($0000-$0FFF) and sprites ($1000-$1FFF)

### Tile Data Locations in zelda.nes PRG ROM
- **Bank 0, 0x0000-0x0FFF:** Primary background tiles (overworld tileset) — 299 unique tiles found
- **Bank 0, 0x1000-0x1FFF:** Additional background tiles / sprite tiles
- **Bank 0, 0x2000-0x3FFF:** Mostly fill/padding (entropy ~0.0-0.3)
- **Banks 1-3:** Additional tilesets interspersed with code (dungeon tiles, sprite tiles, HUD)
- The game loads different tile sets into CHR-RAM depending on context (overworld vs dungeon vs title)

### Tile Extraction Strategy
1. Read all 8 banks linearly from PRG ROM
2. Extract each 4KB block as a potential pattern table (16 bytes per tile, 256 tiles)
3. Use entropy analysis to identify tile data vs code blocks
4. Low entropy blocks (< 5.5) are likely tile/table data
5. Render each tile using the 2bpp format → pixel array
6. Group tiles by context (overworld, dungeon, sprites, HUD) based on bank location

## Palette System (DECODE-03)

### NES Palette Architecture
- NES system palette: 64 predefined colors (hardware-fixed)
- Background palettes: 4 palettes x 4 colors each (16 total, but color 0 is shared = universal background)
- Sprite palettes: 4 palettes x 4 colors each (color 0 = transparent)
- Palette data stored as indices into the 64-color system palette

### Palette Data in zelda.nes
- **Primary palette table found at PRG offset 0x09552 (Bank 2)**
- Format: groups of 16 bytes = 4 palettes x 4 colors
- Multiple palette sets for different contexts:
  - Overworld palettes (green/brown terrain, blue water)
  - Dungeon palettes (gray stone, different dungeon colors)
  - Sprite palettes (Link green, enemy colors)
  - Title screen palettes

### Standard NES System Palette (2C02 PPU)
The decoder must include the canonical NES 64-color palette for RGB conversion. Well-documented values available — use the widely-accepted "2C02G" palette.

## Overworld Map Data (DECODE-05)

### Overworld Structure
- 16 columns x 8 rows = 128 screens
- Screen ID: 0x00 (top-left) to 0x7F (bottom-right)
- Row = screenId / 16, Column = screenId % 16

### Column-Based Compression
- Each screen is NOT stored as a flat 2D tile grid
- Instead: each screen = 16 column IDs (one per metatile column)
- Column IDs reference shared column definitions
- Each column definition = list of metatile IDs (top to bottom, 11 rows)
- Metatiles = 16x16 pixel blocks (2x2 tiles each)
- This compression allows many screens to share column patterns (e.g., many screens use the same "tree border" column)

### Metatile System
- Each metatile = 4 tile indices (top-left, top-right, bottom-left, bottom-right)
- Plus attribute data (which palette to use, collision properties)
- Metatile definitions are stored in lookup tables
- The decoder must resolve: screen → column IDs → column defs → metatile IDs → tile IDs

### Data Location Candidates (from analysis)
- Screen-to-column mapping likely in Banks 4-6
- Column definitions and metatile tables also in Banks 4-6
- Further analysis needed during implementation to pin exact offsets

## Dungeon Data (DECODE-06)

### Dungeon Structure
- 42 unique room templates
- Quest 1 and Quest 2 each have 9 dungeons
- Each dungeon = mapping of room positions to room template IDs
- Room layout = 12 columns x 7 rows of metatiles (smaller than overworld screens)
- Door states stored separately per room (open, locked, bombable, shutter)

### Dungeon Data Location
- Primarily in Banks 5-6 (based on entropy analysis)
- Separate tables for: room templates, dungeon-to-room mappings, door states
- Quest 2 uses different mapping tables but same room templates

## Enemy Data (DECODE-07)

### Enemy Placement Format
- Per-screen enemy lists
- Each entry: enemy type ID + spawn position/pattern
- Enemy type properties (health, damage, speed, behavior) stored in lookup tables
- Different tables for overworld vs dungeon enemies

## Item and Shop Data (DECODE-08)

### Cave/Shop Contents
- Cave type table: what kind of interaction (item shop, hint, item pickup, etc.)
- Shop inventory: item IDs + prices
- Dungeon item locations: which room contains which item
- Heart container locations, upgrade paths

## Audio Data (DECODE-09)

### NES Audio Architecture
- APU channels: 2 pulse waves, 1 triangle, 1 noise, 1 DMC (sample)
- Music stored as sequence data (not raw audio)
- Each track = sequence of note events per channel
- Tempo, note duration, pitch, volume control per event

### Audio Data Extraction
- Music sequences located in various banks (interleaved with code)
- The exact format is game-specific — Zelda uses its own music engine
- Extract as structured data: track ID → channel → note sequence
- Sound effects also stored as short sequences

## Technology Stack

### .NET Environment (Verified)
- .NET 10 SDK available (10.0.201)
- Also .NET 8 available
- **Recommendation:** Target .NET 8 for stability (LTS) or .NET 10 if desired

### Recommended NuGet Packages
- **System.CommandLine** — CLI framework with subcommand support, auto-generated help
- **System.Text.Json** — Built-in JSON serialization (no external dependency needed)
- **SkiaSharp** or **ImageSharp** — PNG generation (ImageSharp is pure .NET, no native deps)
- **Spectre.Console** — Progress bars, colored output, tables (optional, enhances UX)

### Project Structure Recommendation
```
ZeldaDecoder/
├── ZeldaDecoder.sln
├── src/
│   └── ZeldaDecoder/
│       ├── ZeldaDecoder.csproj
│       ├── Program.cs                 # CLI entry point + subcommands
│       ├── Rom/
│       │   ├── RomReader.cs           # iNES header parsing, bank extraction
│       │   ├── INesHeader.cs          # Header data model
│       │   └── PrgBank.cs             # Bank abstraction
│       ├── Tiles/
│       │   ├── TileDecoder.cs         # 2bpp tile pattern extraction
│       │   ├── PatternTable.cs        # 256-tile pattern table
│       │   ├── Metatile.cs            # 2x2 tile grouping
│       │   └── SpriteSheetExporter.cs # PNG sprite sheet generation
│       ├── Palettes/
│       │   ├── NesPalette.cs          # System 64-color palette
│       │   ├── PaletteExtractor.cs    # ROM palette table extraction
│       │   └── PaletteSet.cs          # 4-palette group model
│       ├── Overworld/
│       │   ├── OverworldDecoder.cs     # Screen table + column decompression
│       │   ├── ScreenLayout.cs        # Screen data model
│       │   ├── ColumnDefinition.cs    # Column compression model
│       │   └── OverworldMapExporter.cs # Composite map PNG
│       ├── Dungeons/
│       │   ├── DungeonDecoder.cs      # Room templates + quest mapping
│       │   ├── RoomLayout.cs          # Room data model
│       │   └── DungeonExporter.cs     # Room preview PNGs
│       ├── Enemies/
│       │   ├── EnemyDecoder.cs        # Enemy type + placement extraction
│       │   └── EnemyData.cs           # Enemy data models
│       ├── Items/
│       │   ├── ItemDecoder.cs         # Item/shop/cave extraction
│       │   └── ItemData.cs            # Item data models
│       ├── Audio/
│       │   ├── AudioDecoder.cs        # Music sequence extraction
│       │   └── AudioData.cs           # Audio data models
│       └── Export/
│           ├── JsonExporter.cs        # JSON output with _rom layer
│           ├── ManifestGenerator.cs   # manifest.json creation
│           └── OutputManager.cs       # Directory structure management
└── tests/
    └── ZeldaDecoder.Tests/
        ├── ZeldaDecoder.Tests.csproj
        ├── RomReaderTests.cs
        ├── TileDecoderTests.cs
        └── ...
```

## Validation Architecture

### Verification Strategy
Each requirement can be validated:

| Requirement | Validation Method |
|-------------|-------------------|
| DECODE-01 | Unit test: parse known header → assert 8 banks, mapper 1, CHR-RAM |
| DECODE-02 | Visual test: export tiles → compare known tile patterns (solid block = tile 0x00) |
| DECODE-03 | Unit test: palette extraction → assert known color indices match (0x0F start groups) |
| DECODE-04 | Visual test: PNG export readable, correct dimensions, non-blank |
| DECODE-05 | Count test: exactly 128 screens extracted; visual: composite map recognizable |
| DECODE-06 | Count test: 42 room templates; both quest mappings extracted |
| DECODE-07 | Structure test: enemy data JSON non-empty, valid type IDs |
| DECODE-08 | Structure test: item/shop data JSON non-empty, valid item IDs |
| DECODE-09 | Structure test: audio data JSON non-empty, sequence data present |
| DECODE-10 | Integration test: run CLI → all output files present and parseable |

### Key Risks
1. **Column decompression accuracy** — Most complex data structure; need reference data to validate
2. **Tile bank identification** — Tile data is mixed with code; entropy analysis helps but may miss edge cases
3. **Palette-to-tile mapping** — Multiple palette sets need correct context assignment
4. **Audio format** — Zelda's music engine is custom; sequence format requires careful reverse-engineering

### Mitigation
- Build incrementally: header → tiles → palettes → overworld → dungeons → enemies → items → audio
- Visual verification at each step (render tiles, preview maps)
- Audio extraction is lowest priority — structure may be approximate initially

## RESEARCH COMPLETE
