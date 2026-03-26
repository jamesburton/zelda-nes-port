# Phase 5: Graphics and Rendering Fix-up - Research

**Researched:** 2026-03-26
**Domain:** Blazor WASM pixel-buffer rendering, NES Zelda tile/sprite system
**Confidence:** HIGH

## Summary

Phase 5 fixes all visual rendering issues in the existing codebase. The code structure is already in place -- this phase is about wiring up correct rendering paths, fixing data flow bugs, and verifying visual accuracy against the NES original.

The three critical bugs are: (1) PlayerRenderer.Render() calls RenderPlaceholder() instead of RenderWithTileLookup(), (2) RoomRenderer.RenderRoomInterior() uses `room.TemplateId % metatiles.Count` for ALL cells instead of looking up per-cell metatile data, (3) the dungeon quest JSON does not include per-cell room layout data (only templateId and rawBytes). The HUD and scroll transitions are structurally complete but need verification and minor wiring fixes (HUD doesn't receive actual inventory/position data, GameState.RenderPlaying doesn't use SceneManager for scene-aware rendering).

**Primary recommendation:** Fix the three critical bugs first (player sprite, dungeon room layouts, GameState render dispatch), then verify overworld/HUD/transitions against NES screenshots.

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|-----------------|
| RENDER-01 | Game renders at NES-native 256x240 resolution with pixel-perfect tile accuracy | PixelBuffer already 256x240. Verify metatile-to-tile mapping accuracy with decoder's metatiles.json data |
| RENDER-04 | Overworld renders all 128 screens from decoded JSON data with correct tilesets | ScreenRenderer works but uses MetatileData which may be default fallback. Ensure GameDataLoader loads metatiles.json and passes MetatilesFromJson |
| RENDER-05 | Dungeons render with correct room layouts, tilesets, and door states | Critical bug: RoomRenderer uses single metatileId for all cells. Need per-cell layout data from decoder or rawBytes parsing |
| RENDER-06 | HUD renders correctly with hearts, rupees, keys, current item, minimap | HudRenderer exists with pixel drawing. Needs wiring to actual PlayerState inventory and current screen position |
| RENDER-07 | Screen scroll transitions match timing (16 frames per user decision) | ScrollTransition already 16-frame. Verify GameState dispatches correctly and no visual glitches |
| PLAYER-01 | Player moves in 4 directions with NES-accurate speed and grid alignment | PlayerController has correct subpixel math. Fix: GameState.RenderPlaying must call RenderWithTileLookup instead of Render |
| INPUT-01 | Keyboard controls mapped to NES controller | InputManager already maps ArrowsZX and WASDJK schemes. Verify it works end-to-end |
</phase_requirements>

## Standard Stack

### Core (already in project)
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Blazor WASM | .NET 10 | Browser runtime | Project foundation |
| PixelBuffer | custom | 256x240 RGBA frame buffer | Established rendering pattern |
| SpriteRenderer | custom | 8x8 tile blitting with flip/transparency | Already working |
| TileLookup | custom | Pre-computed tile+palette -> RGBA cache | Zero per-pixel math at render time |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| xunit | 2.9.3 | Unit testing | All rendering verification |
| FluentAssertions | 8.9.0 | Test assertions | Readable test assertions |

## Architecture Patterns

### Existing Rendering Pipeline
```
GameDataLoader (JSON+PNG) -> SpriteAtlas + PaletteData -> TileLookup.PreComputeAll()
                                                              |
MetatileData (metatiles.json) -> MetatileDefinition (TL,TR,BL,BR + palette)
                                                              |
ScreenRenderer/RoomRenderer -> TileLookup.BlitTile() -> SpriteRenderer -> PixelBuffer
```

### Pattern: Scene-Aware Rendering
**What:** GameState should delegate rendering to SceneManager which picks overworld vs dungeon vs cave.
**Current bug:** `GameState.RenderPlaying()` always calls `ScreenRenderer.RenderScreen()` regardless of scene type.
**Fix:** Call `SceneManager.RenderCurrentScene()` instead, which already dispatches to ScreenRenderer or RoomRenderer.

### Pattern: TileLookup-Based Sprite Rendering
**What:** PlayerRenderer.RenderWithTileLookup() already exists and uses TileLookup to render Link's 2x2 tile sprite with proper NES palette colors.
**Current bug:** GameState.RenderPlaying() calls `PlayerRenderer.Render()` which falls through to `RenderPlaceholder()` (green rectangle) because `_testTile` is null in production.
**Fix:** Change call to `PlayerRenderer.RenderWithTileLookup(buffer, Player, TileLookup, spritePaletteId)`.

### Anti-Patterns to Avoid
- **Using TemplateId as metatile ID for all cells:** The current RoomRenderer bug. TemplateId identifies the room template, not the tile content.
- **Hardcoded palette indices:** Sprite palette IDs should come from the palette data, not magic numbers.
- **Rendering without null checks on TileLookup:** TileLookup can be null before data loads. All render paths must guard.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Metatile resolution | Custom tile math | MetatileData from metatiles.json | Decoder already extracted 256 metatile definitions with correct tile IDs |
| Tile pixel caching | Per-frame palette lookup | TileLookup.PreComputeAll() | Already pre-computed, zero-cost at render time |
| Sprite flipping | Manual pixel swaps | SpriteRenderer.BlitTileFlippedH() | Already handles horizontal flip for Link's left/right |
| Room layout parsing | Custom ROM byte parser | Extend DungeonExporter to include per-cell metatile grid in JSON | Decoder already has RoomLayout.Metatiles[12,7] internally |

## Common Pitfalls

### Pitfall 1: Dungeon Room Data Gap
**What goes wrong:** RoomRenderer needs a 12x7 grid of metatile IDs per room, but quest1.json only exports `templateId` and `rawBytes` (hex string of ROM data). The decoder's internal `RoomLayout.Metatiles[12,7]` is NOT serialized to JSON.
**Why it happens:** DungeonExporter.ExportQuestFile() only writes `position`, `templateId`, `doorStates`, and `_rom` -- it skips the metatile grid.
**How to avoid:** Either (a) modify DungeonExporter to include the metatile grid in JSON output, re-run decoder, and update GameDataLoader to parse it, OR (b) parse the `_rom.rawBytes` hex string back into a 12x7 grid at load time in the game. Option (a) is cleaner. Option (b) is faster but the rawBytes may not be reliable for all rooms (some rooms without _rom data have no rawBytes).
**Warning signs:** Rooms rendering as solid single-color blocks.

### Pitfall 2: Sprite Tile IDs vs Background Tile IDs
**What goes wrong:** Link's sprite tile IDs (0-35 in PlayerRenderer.Frames) index into the sprite pattern table, not the background pattern table. TileLookup may only have background tiles loaded (Bank 0 Table 0).
**Why it happens:** GameDataLoader.LoadAllAsync() loads `tiles.json` Bank 0 Table 0 (background). Link's sprites are in a different bank/table (sprite pattern table).
**How to avoid:** Ensure TileLookup includes sprite tiles too. Check tiles.json for bankIndex/tableIndex entries that contain sprite data (typically Bank 0 Table 1 or Bank 1).
**Warning signs:** Link renders but with wrong/garbled tile graphics.

### Pitfall 3: Palette ID Mismatch
**What goes wrong:** MetatileDefinition.PaletteIndex and the paletteId passed to PlayerRenderer may not correspond to the correct sub-palette in TileLookup's flattened palette array.
**Why it happens:** TileLookup flattens all PaletteData sub-palettes into a single list. If there are multiple PaletteData entries (Overworld, Dungeon, Sprite contexts), indices depend on load order.
**How to avoid:** Track palette context offsets. Overworld background uses palettes from context "Overworld", sprites use palettes from context "Sprite" or similar.
**Warning signs:** Colors look wrong -- Link is dark/invisible, overworld tiles have wrong colors.

### Pitfall 4: HUD Not Receiving Live Data
**What goes wrong:** HudRenderer.Render() is called with PlayerState but internally hardcodes minimap position to (7,7), rupees/keys/bombs to 0, and doesn't show equipped items.
**Why it happens:** Phase 2 placeholder implementation.
**How to avoid:** Pass actual screen position and inventory data through the render call.

### Pitfall 5: GameState.RenderPlaying Not Scene-Aware
**What goes wrong:** Always renders as overworld even when in a dungeon.
**Why it happens:** RenderPlaying() calls ScreenRenderer.RenderScreen() unconditionally instead of SceneManager.RenderCurrentScene().
**How to avoid:** Replace the overworld-only render call with SceneManager.RenderCurrentScene() which already handles dispatch.

## Code Examples

### Fix 1: PlayerRenderer - Switch to TileLookup Rendering
```csharp
// In GameState.RenderPlaying(), change:
// PlayerRenderer.Render(buffer, Player);
// To:
if (TileLookup != null)
    PlayerRenderer.RenderWithTileLookup(buffer, Player, TileLookup, spritePaletteOffset);
else
    PlayerRenderer.Render(buffer, Player); // fallback placeholder
```

### Fix 2: RoomRenderer - Use Per-Cell Metatile Data
```csharp
// Current broken code in RenderRoomInterior:
int metatileId = room.TemplateId % metatiles.Count;  // SAME for all cells!

// Fixed code - requires room to carry a metatile grid:
int metatileId = room.GetMetatile(col, row);  // per-cell lookup
```

### Fix 3: DungeonExporter - Export Metatile Grid
```csharp
// Add metatiles array to room JSON output:
roomList.Add(new
{
    position,
    templateId,
    metatiles = room != null ? FlattenMetatiles(room.Metatiles) : null,
    doorStates = room?.DoorStates,
});

// Where FlattenMetatiles converts int[12,7] to int[][] (column-major, matching overworld format)
```

### Fix 4: Scene-Aware Rendering in GameState
```csharp
private void RenderPlaying(PixelBuffer buffer)
{
    buffer.Clear(0x00, 0x00, 0x00, 0xFF);

    if (SceneManager != null && Metatiles != null && TileLookup != null)
        SceneManager.RenderCurrentScene(buffer, Metatiles, TileLookup);
    else if (CurrentScreen != null && Metatiles != null && TileLookup != null)
        ScreenRenderer.RenderScreen(buffer, CurrentScreen, Metatiles, TileLookup);

    EnemyRenderer.Render(buffer, EnemyManager.Enemies);

    if (TileLookup != null)
        PlayerRenderer.RenderWithTileLookup(buffer, Player, TileLookup, spritePaletteOffset);
    else
        PlayerRenderer.Render(buffer, Player);

    HudRenderer.Render(buffer, Player);
}
```

### Fix 5: HUD with Live Data
```csharp
// HudRenderer.Render signature needs current screen position and inventory:
public void Render(PixelBuffer buffer, PlayerState player, int screenRow, int screenCol)
{
    // ...
    RenderMinimap(buffer, screenRow, screenCol);
    RenderCounters(buffer, player.Inventory.RupeeCount,
                   player.Inventory.GetKeyCount(currentDungeon),
                   player.Inventory.BombCount);
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| RenderPlaceholder (green rect) | RenderWithTileLookup (proper sprites) | Phase 5 | Link visible with correct graphics |
| Single metatile per room | Per-cell 12x7 metatile grid | Phase 5 | Dungeon rooms look correct |
| Default MetatileData.CreateDefault() | MetatilesFromJson (decoder data) | Phase 5 | Overworld uses real metatile definitions |
| Hardcoded HUD values | Live PlayerState/inventory data | Phase 5 | HUD shows actual game state |

## Critical Data Flow Analysis

### What the decoder exports (wwwroot/game-data/):
- `graphics/tiles.json` -- raw 2bpp tile pixel indices per bank/table (base64 encoded byte arrays)
- `graphics/metatiles.json` -- 256 metatile definitions with tl/tr/bl/br tile IDs + palette + collision
- `graphics/palettes.json` -- palette sets with context (Overworld/Dungeon/etc.) and 4x4 NES color indices
- `graphics/sprites.png` -- sprite sheet PNG (rendered with palette 0 colors)
- `overworld/screens.json` -- 128 screens with 16x11 metatile grids (column-major)
- `dungeons/quest1.json` -- dungeon rooms with position, templateId, doorStates, _rom.rawBytes (NO metatile grid)

### What the game loads (GameDataLoader):
- tiles.json -> RawTileIndices (Bank 0 Table 0 only -- may miss sprite tiles)
- metatiles.json -> MetatilesFromJson (if file has data; falls back to CreateDefault())
- palettes.json -> PaletteData array
- SpriteAtlas + PaletteData -> TileLookup.PreComputeAll()

### Key gaps to fill:
1. **Sprite tile data not loaded** -- tiles.json has multiple banks/tables but only Bank 0 Table 0 is loaded
2. **Dungeon room metatile grids not in JSON** -- need decoder modification or rawBytes parsing
3. **RoomEntry has no metatile grid property** -- needs `int[][] Metatiles` or `GetMetatile(col, row)` method
4. **Palette context not tracked** -- can't distinguish sprite palette offset from background palette offset

## Open Questions

1. **Sprite tile bank/table identification**
   - What we know: tiles.json has multiple banks/tables. Background tiles are Bank 0 Table 0.
   - What's unclear: Which bank/table contains Link's sprite tiles? Likely Bank 0 Table 1 (NES pattern table 1 for sprites).
   - Recommendation: Check tiles.json for all available banks/tables. Load sprite table alongside background table.

2. **Palette offset mapping**
   - What we know: palettes.json has entries with "context" field (Overworld, Dungeon, etc.). TileLookup flattens all sub-palettes sequentially.
   - What's unclear: Exact palette ID to pass for Link sprites vs overworld backgrounds vs dungeon tiles.
   - Recommendation: Log palette contexts and their flattened indices at load time. Sprite palettes typically follow background palettes (indices 4-7 if background is 0-3).

3. **RawBytes reliability for dungeon rooms**
   - What we know: Some rooms in quest1.json have `_rom.rawBytes` with 84 hex-encoded bytes (12x7 metatile IDs). Others have no _rom field.
   - What's unclear: Are the rawBytes reliably the metatile grid for all rooms? Rooms without _rom may have templateId-only references.
   - Recommendation: Preferred approach is modifying DungeonExporter to serialize the metatile grid. Fallback: parse rawBytes at game load time for rooms that have them.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit 2.9.3 + FluentAssertions 8.9.0 |
| Config file | ZeldaGame.Tests.csproj |
| Quick run command | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Render" --no-build -q` |
| Full suite command | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --no-build -q` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| RENDER-01 | PixelBuffer is 256x240, tiles blit at correct positions | unit | `dotnet test --filter "FullyQualifiedName~ScreenRenderer"` | Yes |
| RENDER-04 | Overworld screens render with metatile data from JSON | unit | `dotnet test --filter "FullyQualifiedName~ScreenRenderer"` | Yes |
| RENDER-05 | Dungeon rooms render per-cell metatile layouts | unit | `dotnet test --filter "FullyQualifiedName~RoomRenderer"` | Yes (needs update) |
| RENDER-06 | HUD renders hearts, counters, minimap | unit | `dotnet test --filter "FullyQualifiedName~HudRenderer"` | Yes |
| RENDER-07 | Scroll transitions animate 16 frames | unit | `dotnet test --filter "FullyQualifiedName~ScrollTransition"` | No - Wave 0 |
| PLAYER-01 | Player moves with correct speed and grid alignment | unit | `dotnet test --filter "FullyQualifiedName~PlayerMovement"` | Yes |
| INPUT-01 | Keyboard maps to NES buttons | unit | `dotnet test --filter "FullyQualifiedName~Input"` | No - Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Render OR FullyQualifiedName~Player" --no-build -q`
- **Per wave merge:** `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --no-build -q`
- **Phase gate:** Full suite green before verify-work

### Wave 0 Gaps
- [ ] `ScrollTransitionTests.cs` -- covers RENDER-07 (16-frame animation, offset calculations)
- [ ] `InputManagerTests.cs` -- covers INPUT-01 (key mapping verification)
- [ ] Update `RoomRendererTests.cs` -- add test for per-cell metatile rendering (currently tests only pass with the single-metatile bug)

## Sources

### Primary (HIGH confidence)
- Direct codebase analysis of all rendering files in ZeldaGame project
- GameState.cs render dispatch analysis (lines 545-564)
- PlayerRenderer.cs (RenderPlaceholder vs RenderWithTileLookup analysis)
- RoomRenderer.cs (single metatileId bug at line 103)
- DungeonExporter.cs (missing metatile grid in JSON export)
- GameDataLoader.cs (single bank/table loading limitation)
- wwwroot/game-data/ file structure and content analysis

### Secondary (MEDIUM confidence)
- NES Zelda memory map: sprite pattern table typically at PPU $1000 (Bank 0 Table 1)
- NES palette layout: background palettes 0-3, sprite palettes 4-7

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - all code exists, just needs wiring fixes
- Architecture: HIGH - rendering pipeline is established, bugs are identified
- Pitfalls: HIGH - bugs found by direct code reading, not speculation
- Data flow: MEDIUM - palette offset mapping needs runtime verification

**Research date:** 2026-03-26
**Valid until:** 2026-04-26 (stable codebase, no external dependencies changing)
