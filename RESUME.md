# Resume: Fix Zelda NES ROM Decoder — Tile & Metatile Extraction

**Date:** 2026-03-27
**Last commit:** `86b26d3` (revert: restore original screen data and overworld decoder)
**Tests:** 416/416 passing
**State:** Game engine wiring is done but decoder produces wrong tile data — nothing renders correctly.

---

## The Problem

The game renders garbled noise instead of Zelda graphics. Root cause confirmed through extensive diagnostic imaging: **the ROM decoder extracts tile data from wrong PRG ROM locations and the metatile extractor found wrong tile ID mappings**.

### What's confirmed working
- Game engine rendering pipeline (TileLookup → SpriteAtlas → ScreenRenderer → PixelBuffer)
- Base64 tile JSON serialization/deserialization
- 2bpp planar-to-linear tile decode (`TileDecoder.DecodeTile`) — verified correct
- SpritePaletteOffset and SpriteTileOffset wiring (GameCanvas → GameState → renderers)
- Collision map builder with heuristic collision types
- Enemy placement data extraction (128 screens)
- Screen transition, cave/dungeon entry, enemy spawning pipeline
- All 416 unit tests pass

### What's broken
1. **Tile data source**: Decoder reads PRG banks 7,5,4,6 — bank 7 (primary "background" table) is program code, not tile graphics
2. **Metatile tile IDs**: MetatileExtractor found a ROM data structure but its tile IDs (36-253) map to text characters in the sprite table (tile 141 = letter "L"), not overworld terrain
3. **No standard pattern table alignment**: NES Zelda (mapper 1/MMC1, CHR-RAM) assembles its PPU pattern tables at runtime from scattered PRG ROM locations — there are no contiguous 4KB tile blocks at standard offsets

---

## ROM Layout — What We Know

**ROM:** `zelda.nes` — 131,088 bytes (128KB PRG + 16-byte iNES header)
**Mapper:** MMC1 (mapper 1), CHR-RAM (0 CHR ROM banks)
**PRG banks:** 8 × 16KB

### Bank contents (from diagnostic tile rendering — see `diagnostics/raw-bank*-*.png`)

| Bank | Offset | File Offset | Content |
|------|--------|-------------|---------|
| 0 lo | 0x0000 | 0x0010 | Mostly empty/white, some data at bottom |
| 0 hi | 0x1000 | 0x1010 | Code (noise when decoded as tiles) |
| 1 lo | 0x0000 | 0x4010 | Code/data mix, some structure |
| 1 hi | 0x1000 | 0x5010 | Has text fragments, data tables |
| **2 lo** | **0x0000** | **0x8010** | **✓ MAIN SPRITE TABLE — Link, enemies, alphabet, numbers, items, HUD, (C) text** |
| 2 hi | 0x1000 | 0x9010 | Code (noise) |
| 3 lo | 0x0000 | 0xC010 | Mixed, some recognizable structures |
| 3 hi | 0x1000 | 0xD010 | Some structure, terrain-like fragments |
| 4 lo | 0x0000 | 0x10010 | Code (noise) |
| 4 hi | 0x1000 | 0x11010 | Some text fragments |
| 5 lo | 0x0000 | 0x14010 | Some structures, white rectangles |
| 5 hi | 0x1000 | 0x15010 | Some text, white rectangles |
| 6 lo | 0x0000 | 0x18010 | Some recognizable tile patterns |
| 6 hi | 0x1000 | 0x19010 | Structured dungeon/item patterns (vertical bars, blocks) |
| 7 lo | 0x0000 | 0x1C010 | Horizontal stripe noise (code) — **currently used as "background" = WRONG** |
| 7 hi | 0x1000 | 0x1D010 | Horizontal stripe noise (code) |

### Key finding
Only **bank 2 offset 0x0000** (file offset 0x8010) has clearly recognizable NES Zelda tile graphics when decoded as 2bpp planar. This is the **sprite/character pattern table** — it contains Link's frames, enemy sprites, the alphabet, numbers, items, and HUD elements.

The **overworld background tiles** (trees, ground, rocks, water, caves) are NOT at any standard 4KB pattern table boundary. NES Zelda copies tile data from arbitrary PRG ROM locations to CHR-RAM at runtime. The background pattern table is assembled dynamically.

---

## What Needs to Happen

### Phase A: Research exact ROM addresses from Zelda 1 disassembly

The `aldonunez/zelda1-disassembly` project (https://github.com/aldonunez/zelda1-disassembly) has the complete reverse-engineered source. Key things to extract:

1. **CHR-RAM loading routine** — Where does the game copy tile data FROM (PRG ROM addresses) TO (CHR-RAM PPU addresses)?
   - Look for writes to PPU address register ($2006) followed by PPU data writes ($2007)
   - Or bulk DMA transfers
   - The source PRG addresses tell us where the actual tile graphics live

2. **Overworld background pattern table source** — The 256 tiles (4KB) that populate PPU $0000-$0FFF during overworld gameplay
   - May be in one contiguous block or assembled from multiple fragments
   - The bank switching state at load time determines which PRG pages are visible

3. **Sprite pattern table source** — The 256 tiles (4KB) at PPU $1000-$1FFF
   - Bank 2 offset 0x0000 (file 0x8010) is almost certainly this

4. **Metatile definition table** — The correct ROM address for the 256 metatile-to-tile-ID mappings
   - Each metatile = 4 tile IDs (TL, TR, BL, BR) + palette index
   - The tile IDs must reference the BACKGROUND pattern table (PPU $0000 tiles)
   - Current MetatileExtractor found wrong data

5. **Palette tables** — The exact ROM addresses for overworld/dungeon/sprite palettes
   - Current palette extraction may also be from wrong offsets

6. **Overworld column definitions** — The correct addresses for the compressed column data
   - Current OverworldDecoder uses heuristic scanning with mixed results

### Phase B: Fix the decoder with exact addresses

Using the researched addresses:

1. **TileDecoder.cs** — Read background tiles from correct PRG location(s)
   - May need to simulate the CHR-RAM assembly process
   - Or read from the known source address in the correct bank

2. **MetatileExtractor.cs** — Read metatile definitions from correct ROM address
   - Use the known table offset instead of heuristic scanning

3. **Palette extraction** — Use known palette table offsets

4. **OverworldDecoder.cs** — Use known screen table and column definition addresses

5. Re-run decoder, regenerate all JSON data files

### Phase C: Verify rendering

After fixing the decoder:
- Run `node diagnose-rom-data.js` and check diagnostic PNGs
- Run `node verify-rendering.js` for data validation
- Build and run the Blazor game
- Visual checkpoint: overworld should show recognizable Zelda terrain

---

## Key Files

### Decoder (to fix)
- `ZeldaDecoder/src/ZeldaDecoder/Tiles/TileDecoder.cs` — Tile extraction from PRG ROM
- `ZeldaDecoder/src/ZeldaDecoder/Tiles/MetatileExtractor.cs` — Metatile table extraction
- `ZeldaDecoder/src/ZeldaDecoder/Overworld/OverworldDecoder.cs` — Screen/column data extraction
- `ZeldaDecoder/src/ZeldaDecoder/Program.cs` — Decoder CLI, export orchestration (lines 218-260)
- `ZeldaDecoder/src/ZeldaDecoder/Export/JsonExporter.cs` — JSON serialization (uses System.Text.Json, byte[] → base64)
- `ZeldaDecoder/src/ZeldaDecoder/Rom/RomReader.cs` — iNES ROM parsing, PRG bank loading

### Game engine (wiring done, should work once decoder is fixed)
- `ZeldaDecoder/src/ZeldaGame/Data/GameDataLoader.cs` — Loads JSON, builds TileLookup. Key: `TileTableEntry.Tiles` is `string[]` (base64), decoded via `Convert.FromBase64String`. Picks first table with `tableIndex==0` for BG, `tableIndex==1` for sprites.
- `ZeldaDecoder/src/ZeldaGame/Data/TileLookup.cs` — Pre-computes RGBA pixels per tile+palette combo
- `ZeldaDecoder/src/ZeldaGame/Data/SpriteAtlas.cs` — Stores raw tile indices (64 bytes/tile, values 0-3)
- `ZeldaDecoder/src/ZeldaGame/Data/PaletteData.cs` — Palette model. Root JSON key is `"palettes"` not `"paletteSets"`
- `ZeldaDecoder/src/ZeldaGame/Components/GameCanvas.razor` — Wires loader → GameState
- `ZeldaDecoder/src/ZeldaGame/Game/GameState.cs` — Has SpritePaletteOffset, SpriteTileOffset properties
- `ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerRenderer.cs` — Uses SpriteTileOffset for tile IDs
- `ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyRenderer.cs` — Uses SpriteTileOffset for tile IDs
- `ZeldaDecoder/src/ZeldaGame/Game/World/ScreenRenderer.cs` — Renders overworld screens from metatile data

### Diagnostic tools
- `verify-rendering.js` — Data validation (JSON structure, tile diversity, screen format)
- `diagnose-rom-data.js` — Visual PNG output (tile sheets, palettes, screens, sprites)
- `diagnostics/` — Output directory with all diagnostic PNGs

### Reference
- `diagnostics/raw-bank*-*.png` — Raw 2bpp decoded tiles from every PRG bank half (16 images)
- `diagnostics/screen-start-bank2.png` — Starting screen rendered with bank 2 tiles (shows text characters = wrong metatile mapping)
- `diagnostics/metatile0-bank*-*.png` — Metatile 0 rendered from each bank (tile IDs 141-144)

---

## Technical Notes

### NES 2bpp tile format
- 16 bytes per tile: 8 bytes low bitplane + 8 bytes high bitplane
- Each row: bit 7 = leftmost pixel, bit 0 = rightmost
- Pixel value = low_bit | (high_bit << 1) → values 0-3
- `TileDecoder.DecodeTile()` handles this correctly

### tiles.json format
- `tables[]` array, each with `bankIndex`, `tableIndex`, `tileCount`, `tiles[]`
- Each tile is a base64-encoded string → decodes to 64 bytes (8×8 pixels, values 0-3, row-major)
- GameDataLoader picks tables by `tableIndex` (0=BG, 1=sprites), concatenates: BG tiles at index 0-255, sprite tiles at 256-511

### palettes.json format
- Root key: `"palettes"` (NOT `"paletteSets"`) → array of `PaletteData`
- Each `PaletteData`: `context` (string), `romOffset` (int), `palettes` (string[][])
- Sub-palettes: 4 colors each, hex strings like `"0x20"` → NES system palette index (& 0x3F)
- Color index 0 in each sub-palette = transparent in rendering

### Metatile → tile → pixel rendering chain
```
Screen.metatiles[col][row] → metatileId
MetatileData.definitions[metatileId] → {tl, tr, bl, br, paletteIndex}
TileLookup.GetTilePixels(tileId, paletteId) → byte[256] RGBA
SpriteRenderer.BlitTile(buffer, pixels, x, y)
```

### MMC1 bank switching (Zelda 1)
- Register $8000-$9FFF: Control (mirroring, PRG mode, CHR mode)
- Register $A000-$BFFF: CHR bank 0 select (not used for CHR-RAM games)
- Register $C000-$DFFF: CHR bank 1 select (not used for CHR-RAM games)
- Register $E000-$FFFF: PRG bank select
- Bank 7 is FIXED (always mapped to $C000-$FFFF)
- Banks 0-6 are switchable (mapped to $8000-$BFFF)
- For CHR-RAM: game manually copies tile data from PRG to VRAM via PPU registers

---

## Quick Start for Next Session

```bash
# 1. Research Zelda 1 disassembly for exact ROM addresses
#    Focus on: CHR loading routine, metatile table, palette tables

# 2. Fix decoder with correct addresses
#    Key files: TileDecoder.cs, MetatileExtractor.cs, Program.cs

# 3. Re-run decoder (careful: save metatiles.json first if not fixed)
dotnet run --project ZeldaDecoder/src/ZeldaDecoder -- decode zelda.nes --output ZeldaDecoder/src/ZeldaGame/wwwroot/game-data --strict

# 4. Verify with diagnostics
node diagnose-rom-data.js
node verify-rendering.js

# 5. Build and test
dotnet build ZeldaDecoder/src/ZeldaGame/ZeldaGame.csproj
dotnet test ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj

# 6. Run game
dotnet run --project ZeldaDecoder/src/ZeldaGame
```

---

*Written: 2026-03-27 after deep diagnostic session identifying decoder extraction issues*
