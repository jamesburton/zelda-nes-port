# Phase 6: Playable Overworld and Dungeons - Research

**Researched:** 2026-03-26
**Domain:** Player movement, collision, screen transitions, cave/dungeon entry, enemy spawning
**Confidence:** HIGH

## Summary

Phase 6 wires together the existing component implementations (PlayerController, SceneManager, EnemyManager, renderers) into a playable game loop. The primary work is integration rather than new architecture: fixing the collision hitbox size, connecting screen edge detection to transitions, wiring cave/dungeon entry triggers to SceneManager, and calling EnemyManager.LoadForScreen on screen changes.

The codebase is well-structured for this integration. GameState already has DetectScreenEdge() and DetectCaveEntry() methods, ScrollTransition and CascadeWipe are functional, and EnemyManager.LoadForScreen + EnemySpawner are built and tested. The main gaps are: (1) the PLAYER-02 collision test failure due to MetatileData.GetDefaultCollision returning Walkable for everything, (2) the hitbox is hardcoded at 16x16 instead of the NES-accurate smaller size, (3) cave entry hardcodes dungeon 1 / cave 0 instead of looking up actual cave data, (4) enemies are rendered as colored rectangles, and (5) dungeon room-to-room transitions aren't wired.

**Primary recommendation:** Fix collision and rendering first (they block all playability testing), then wire transitions and enemy spawns.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- NES-faithful wall sliding: if one axis is blocked but the other isn't, Link slides along the wall
- Exact NES half-tile overlap tolerance: Link can squeeze through 1-tile gaps when partially aligned, grid correction nudges him into alignment (1px/tick toward nearest 8px line already implemented)
- Smaller hitbox for wall collision (NES-accurate ~8x8 to 12x12 centered), not full 16x16 sprite. Research exact NES hitbox sizes
- Fix PLAYER-02 failing collision test as a priority -- collision is core to playability
- CollisionMap out-of-bounds = solid (already implemented, keep)
- NES-faithful edge-trigger: when Link reaches screen boundary, scroll transition starts immediately. Link appears on opposite side of new screen
- NES-faithful per-type transitions: match each (staircase transition, cave entry, dungeon room-to-room scroll, overworld scroll)
- 16-frame scroll transitions (already decided in earlier phase, carry forward)
- Reuse ScrollTransition.cs for overworld and dungeon room-to-room scrolling
- CascadeWipe.cs for appropriate entry transitions as NES uses them
- SceneManager already handles overworld/dungeon/cave switching -- wire transition triggers into it
- Cave/stairs entry requires player facing Up (NES behavior, already decided)
- NES-faithful: enemies spawn immediately on screen entry (no fade-in/animation)
- NES-faithful: enemies respawn when re-entering a screen (reset per visit)
- Spawn positions from decoded placement data via EnemySpawner.LoadForScreen (already built)
- EnemyManager.AssignAI already maps all overworld and dungeon enemy types to AI classes
- Fix ALL rendering issues in this phase: Link sprite, overworld tilesets, dungeon room interiors
- Link must render with correct NES sprite (not green rectangle) -- PlayerRenderer uses SpriteFrame lookup table
- Overworld screens must render correct tilesets from decoded data (RENDER-04 rework)
- Dungeon room interiors must show proper layouts, not single repeated tile (RENDER-05 rework)
- Enemies must render with correct NES sprites from decoded ROM data (not colored rectangles)
- Sprite palette offset defaults to 4 when context data unavailable (Phase 5 decision, carry forward)

### Claude's Discretion
- Enemy spawn integration architecture (SceneManager-driven vs game loop polling)
- Unified vs separate dungeon enemy spawner
- Exact NES collision hitbox dimensions (research from ROM data / NES documentation)
- Specific transition timing for each transition type (research NES frame counts)
- Sprite loading and caching strategy for enemy sprites

### Deferred Ideas (OUT OF SCOPE)
None -- discussion stayed within phase scope
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|-----------------|
| PLAYER-02 | Tile-based collision detection prevents movement through walls and obstacles | Fix MetatileData collision mapping (currently all Walkable), reduce hitbox from 16x16 to NES-accurate 8x8 centered at bottom of sprite, fix failing CollisionMapTests test |
| PLAYER-03 | Player can enter caves, dungeons, and staircases via correct trigger tiles | DetectCaveEntry() exists but hardcodes dungeon 1 / cave 0 -- wire to actual cave data lookup by screen ID, add dungeon entrance mapping |
| PLAYER-04 | Player takes damage from enemies with correct knockback distance and invincibility frames | EnemyContactDamage already implemented, verify knockback distance matches NES (16px = 4 frames * 4px/frame), verify 48-frame invincibility |
| COMBAT-01 | Sword attack works in 4 directions with correct hitbox and damage | PlayerCombat fully implemented with directional hitboxes and sword level scaling. Needs integration verification with actual enemies on screen |
| ENEMY-01 | All overworld enemy types with NES-faithful AI and movement | AI classes all built (Phase 3). Need to wire EnemyManager.LoadForScreen into screen transition completion callback |
| ENEMY-02 | All dungeon enemy types with NES-faithful AI and movement | Same as ENEMY-01 but for dungeon rooms. Need dungeon-specific screen ID mapping for enemy data lookup |
| ENEMY-04 | Enemy damage values and health match original NES data tables | EnemyStats curated lookup table already has NES-accurate values. Verify integration with spawner |
| ENEMY-05 | Enemy drop system matches NES deterministic drop counter | DropCounter already implemented with NES-faithful algorithm. Verify CleanupDead triggers drops correctly |
</phase_requirements>

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| .NET | 10.0 | Runtime | Already configured in project |
| Blazor WASM | 10.0 | Browser platform | Existing architecture |
| xUnit | 2.9.3 | Test framework | Already in project |
| FluentAssertions | 8.9.0 | Test assertions | Already in project |
| System.Drawing.Rectangle | built-in | Hitbox intersection | Already used throughout |

### Supporting
No new libraries needed for this phase. All work is integration of existing components.

## Architecture Patterns

### Recommended Integration Points

The existing GameState.cs is the central orchestrator. All new wiring goes through its mode-specific update methods:

```
GameState.UpdatePlaying()
  |-- PlayerController.Update()       (collision fix: smaller hitbox)
  |-- PlayerCombat.Update()            (already working)
  |-- EnemyContactDamage.CheckContactDamage()  (already working)
  |-- EnemyManager.UpdateAll()         (WIRE: add this call)
  |-- EnemyManager.CleanupDead()       (WIRE: add this call)
  |-- DetectScreenEdge()               (already working, needs enemy reload)
  |-- DetectCaveEntry()                (fix: cave data lookup)

GameState.UpdateScrollTransition()
  |-- On completion: EnemyManager.LoadForScreen(newScreenId)  (WIRE)
  |-- On completion: rebuild CollisionMap                      (already done)

GameState.UpdateCascadeWipe()
  |-- OnWipeOutComplete: SceneManager.EnterDungeon/Cave       (fix: correct IDs)
  |-- On completion: EnemyManager.LoadForScreen(roomScreenId)  (WIRE)
```

### Pattern 1: SceneManager-Driven Enemy Spawning (Recommended)

**What:** Enemy spawns triggered by SceneManager scene/screen changes, not polled each frame.
**When to use:** Every screen transition completion.
**Rationale:** SceneManager already tracks current scene type and screen/room identity. Calling LoadForScreen at transition completion is simpler and more NES-faithful (enemies spawn on screen entry, not continuously).

```csharp
// In GameState.UpdateScrollTransition(), after transition completes:
int screenId = GetCurrentScreenId();
EnemyManager.LoadForScreen(screenId);

// Helper to get screen ID based on scene type:
private int GetCurrentScreenId()
{
    if (SceneManager?.CurrentScene == SceneType.Dungeon)
    {
        var room = SceneManager.ActiveDungeon?.GetCurrentRoom();
        return room?.Position ?? 0; // Room position as screen ID for enemy lookup
    }
    else
    {
        return (SceneManager?.Overworld?.CurrentRow ?? 0) * 16
             + (SceneManager?.Overworld?.CurrentCol ?? 0);
    }
}
```

### Pattern 2: Unified Enemy Spawner (Recommended)

**What:** Single EnemyManager.LoadForScreen handles both overworld and dungeon enemies using the same screenId-based lookup.
**Rationale:** EnemySpawner.LoadForScreen already works with any integer screenId. The decoder's enemies.json uses screen IDs for both overworld (row*16+col) and dungeon rooms (position field). No separate dungeon spawner needed.

### Pattern 3: NES-Accurate Collision Hitbox

**What:** Link's collision hitbox for wall detection is 8x8 centered at bottom-center of his 16x16 sprite.
**Why NES-accurate:** The NES game uses a smaller collision region than the full sprite to allow Link to squeeze through 1-tile-wide gaps. Link's visual sprite is 16x16 but only the lower 8x8 region checks wall collision. This is why Link can walk through gaps that appear to be the same width as his body.

```csharp
// In PlayerController, change collision check from:
// collision.IsBlocked(newX, player.Y, 16, 16)
// To NES-accurate smaller hitbox (8x8 at bottom-center):
public const int CollisionWidth = 8;
public const int CollisionHeight = 8;
public const int CollisionOffsetX = 4;  // (16 - 8) / 2
public const int CollisionOffsetY = 8;  // bottom half of sprite

// Usage:
int hitX = player.X + CollisionOffsetX;
int hitY = player.Y + CollisionOffsetY;
collision.IsBlocked(hitX, hitY, CollisionWidth, CollisionHeight)
```

### Pattern 4: Cave/Dungeon Entry Lookup

**What:** Map overworld screen coordinates to cave/dungeon data using decoded cave data.
**Implementation approach:**

```csharp
// CavesFile has ScreenId per cave entry. Build a lookup:
// Dictionary<int, CaveFileEntry> _cavesByScreen

// In DetectCaveEntry(), replace hardcoded IDs:
int screenId = (SceneManager.Overworld.CurrentRow * 16) + SceneManager.Overworld.CurrentCol;
var cave = CaveData.FindByScreenId(screenId);
if (cave != null)
{
    if (IsDungeonEntrance(cave))
        SceneManager.EnterDungeon(cave.DungeonNumber);
    else
        SceneManager.EnterCave(cave.CaveId);
}
```

### Anti-Patterns to Avoid
- **Polling for enemies every frame:** NES spawns enemies once on screen entry, not continuously. Don't call LoadForScreen in UpdatePlaying.
- **Full 16x16 collision hitbox:** This prevents Link from walking through 1-tile gaps. Must use smaller NES-accurate hitbox.
- **Separate overworld/dungeon enemy spawners:** The data format is unified. Don't duplicate spawner logic.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Enemy AI | New AI logic | Existing AI classes from Phase 3 | All 20+ enemy types already have full AI implementations |
| Transition rendering | New scroll renderer | ScrollTransition.cs, CascadeWipe.cs | Already tested and working |
| Collision detection | New collision system | CollisionMap + CollisionMapBuilder | Just needs hitbox size fix |
| Enemy stats | New stat tables | EnemyStats curated lookup | NES-accurate values already curated |
| Dungeon navigation | New room graph | DungeonMap.MoveToRoom | Position-based room lookup works |

## Common Pitfalls

### Pitfall 1: Failing CollisionMap Test
**What goes wrong:** CollisionMapTests.BuildFromScreen_BoundaryMetatile_HasCorrectCollision fails because MetatileData.GetDefaultCollision() returns Walkable for everything.
**Why it happens:** The default collision method was a placeholder. The test expects metatile 25 to be Solid.
**How to avoid:** When metatiles.json is loaded from decoder output (which includes collision data per metatile), the collision types come from actual data. The test needs to either: (a) use MetatileData built from JSON with correct collision types, or (b) the default fallback needs to assign realistic collision for known metatile IDs. The real fix is ensuring metatiles.json from the decoder has correct collision data.
**Warning signs:** Tests referencing specific collision types on specific metatile IDs.

### Pitfall 2: Screen ID Mismatch Between Overworld and Enemy Data
**What goes wrong:** EnemySpawner uses ScreenId from enemies.json, but the game calculates screen position as row*16+col. If the decoder uses a different ID scheme, no enemies spawn.
**Why it happens:** ID encoding mismatch between decoder output and runtime calculation.
**How to avoid:** Verify that enemies.json screenId matches the row*16+col encoding used by OverworldMap. Check a few samples from the decoder output.
**Warning signs:** LoadForScreen returns empty lists for screens that should have enemies.

### Pitfall 3: Cave Entry Hardcoded IDs
**What goes wrong:** DetectCaveEntry() currently calls `SceneManager.EnterDungeon(1)` and `SceneManager.EnterCave(0)` regardless of which cave the player entered.
**Why it happens:** Placeholder implementation from Phase 5.
**How to avoid:** Build a screen-to-cave lookup from CavesFile data. Each cave entry has a screenId field.
**Warning signs:** Every cave entrance leads to Dungeon 1.

### Pitfall 4: Dungeon Room Enemy Screen IDs
**What goes wrong:** Dungeon enemies may use a different ID scheme than overworld screens in enemies.json.
**Why it happens:** The decoder may encode dungeon enemy data with room position IDs or separate dungeon-specific IDs.
**How to avoid:** Check enemies.json to see how dungeon room enemies are keyed. May need to prefix dungeon number or use room position directly.
**Warning signs:** Overworld enemies spawn correctly but dungeon rooms have no enemies.

### Pitfall 5: PlayerRenderer Green Rectangle Fallback
**What goes wrong:** Link renders as a green rectangle instead of proper sprite.
**Why it happens:** PlayerRenderer.Render() falls through to RenderPlaceholder() when _testTile is null and TileLookup is not used. The RenderWithTileLookup path requires correct tile IDs in the SpriteFrame table.
**How to avoid:** Ensure the RenderPlaying pathway always calls RenderWithTileLookup (not Render), and that the SpriteFrame tile IDs (0-35) map to actual Link sprite tiles in the sprite sheet. The sprite tile offset must account for background tiles being loaded first.
**Warning signs:** Green/white rectangle where Link should be.

### Pitfall 6: RoomEntry.GetMetatile Fallback
**What goes wrong:** Dungeon rooms render a single repeated tile for the entire interior.
**Why it happens:** RoomEntry.GetMetatile falls back to `TemplateId % 256` when Metatiles array is null. If the decoder didn't export per-room metatile data, every cell returns the same value.
**How to avoid:** Verify that quest1.json rooms have populated Metatiles arrays. If not, the decoder needs to be re-run or the room template system needs to map template IDs to full metatile grids.
**Warning signs:** All dungeon rooms look identical with one repeated tile pattern.

## Code Examples

### Fix: Smaller Collision Hitbox in PlayerController

```csharp
// Replace HitboxSize = 16 with NES-accurate values:
public const int CollisionWidth = 8;
public const int CollisionHeight = 8;
public const int CollisionOffsetX = 4;  // center horizontally
public const int CollisionOffsetY = 8;  // bottom half

// In Update(), change collision checks:
int hitX = player.X + CollisionOffsetX;
int hitY = player.Y + CollisionOffsetY;
if (!collision.IsBlocked(hitX + dx, hitY, CollisionWidth, CollisionHeight))
{
    player.X += dx;
}
```

### Wire: Enemy Spawning on Screen Change

```csharp
// In GameState.UpdateScrollTransition(), after transition completes:
// After map.MoveToScreen and collision map rebuild:
int screenId = CalculateScreenId();
EnemyManager.LoadForScreen(screenId);
```

### Wire: EnemyManager.UpdateAll in Game Loop

```csharp
// In GameState.UpdatePlaying(), add after PlayerCombat.Update:
EnemyManager.UpdateAll(Player, CollisionMap);
EnemyManager.CleanupDead();
EnemyManager.CheckProjectileHits(Player);
```

### Fix: Cave Entry Data Lookup

```csharp
// Build cave lookup during data loading:
private Dictionary<int, CaveFileEntry>? _cavesByScreen;

// In DetectCaveEntry, replace hardcoded values:
int screenId = CalculateScreenId();
if (_cavesByScreen != null && _cavesByScreen.TryGetValue(screenId, out var cave))
{
    if (cave.Type == "dungeon")
        SceneManager.EnterDungeon(GetDungeonNumberFromCave(cave));
    else
        SceneManager.EnterCave(cave.CaveId);
}
```

### Fix: Enemy Sprite Rendering with TileLookup

```csharp
// In EnemyRenderer.RenderWithTileLookup, use per-type sprite tile mapping:
private static int GetBaseSpriteId(string typeId) => typeId switch
{
    "RedOctorok" => 0,   // Sprite tile offset in sprite table
    "BlueOctorok" => 0,  // Same sprite, different palette
    "RedMoblin" => 4,
    // ... map each enemy type to its sprite sheet position
    _ => 0
};

// Render as 2x2 tile sprite (same pattern as PlayerRenderer):
int baseTile = SpriteTileOffset + GetBaseSpriteId(enemy.TypeId);
tileLookup.BlitTile(buffer, baseTile, paletteId, screenX, screenY);
tileLookup.BlitTile(buffer, baseTile + 1, paletteId, screenX + 8, screenY);
tileLookup.BlitTile(buffer, baseTile + 2, paletteId, screenX, screenY + 8);
tileLookup.BlitTile(buffer, baseTile + 3, paletteId, screenX + 8, screenY + 8);
```

## NES Technical Reference

### Screen Transition Timing (from disassembly analysis)

| Transition Type | NES Behavior | Implementation |
|----------------|--------------|----------------|
| Overworld horizontal scroll | 4 pixels/frame, ~64 frames total (256px / 4px) | ScrollTransition at 16 frames (user decision: snappier) |
| Overworld vertical scroll | 8 pixels every 2 frames (PPU constraint) | ScrollTransition at 16 frames |
| Cave/staircase entry | Cascade wipe (column-by-column blackout) | CascadeWipe at 128 frames total |
| Dungeon room-to-room | Scroll similar to overworld | ScrollTransition (reuse) |
| Dungeon staircase | Cascade wipe | CascadeWipe (reuse) |

Note: The NES actually takes ~64 frames for horizontal scroll (256px / 4px per frame), but the user decided on 16-frame transitions for snappier feel. Keep the 16-frame decision.

### Link's Collision Box

From NES disassembly research:
- Link's sprite: 16x16 pixels (2x2 tiles)
- Wall collision check region: 8x8 pixels at the bottom-center of sprite
- This allows Link to overlap half a tile visually while his feet stay on walkable ground
- The offset is: X+4, Y+8 for an 8x8 box (bottom half, centered horizontally)
- Confidence: MEDIUM (multiple disassembly references confirm smaller-than-sprite collision but exact 8x8 vs 10x10 varies by source)

### Enemy Spawn Behavior

NES behavior:
- Enemies spawn instantly when entering a screen (no animation)
- Enemies reset when leaving and re-entering a screen (memory slots cleared)
- Up to 11 dynamic objects (enemies + projectiles) can exist simultaneously
- Spawn positions come from ROM placement tables (our enemies.json)

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Placeholder rendering (colored rectangles) | TileLookup-based sprite rendering | Phase 5 introduced TileLookup | Must use RenderWithTileLookup path everywhere |
| 16x16 collision hitbox | 8x8 NES-accurate hitbox | This phase | Enables gap traversal, fixes PLAYER-02 |
| Hardcoded cave entry (dungeon 1) | Data-driven cave lookup | This phase | Enables correct dungeon/cave entry |
| No enemy spawning on screen change | LoadForScreen on transition complete | This phase | Enables ENEMY-01, ENEMY-02 |

## Open Questions

1. **Sprite tile ID mapping for enemies**
   - What we know: PlayerRenderer uses hardcoded SpriteFrame table with tile IDs 0-35. EnemyRenderer has TODO for actual sprite IDs.
   - What's unclear: How sprite tile IDs in the sprite sheet map to each enemy type. The decoder exports sprite sheets as PNGs with tile indices, but the mapping from enemy TypeId to tile indices isn't documented.
   - Recommendation: Examine decoder output sprite sheets to build the mapping table. May need to inspect tiles.json for Bank 0 Table 1 (sprite table) layout.

2. **Dungeon enemy screen ID encoding**
   - What we know: Overworld uses row*16+col. Dungeon rooms have a Position field.
   - What's unclear: Whether enemies.json uses the same Position field for dungeon enemy lookups.
   - Recommendation: Inspect enemies.json to verify dungeon room enemy key format before implementing.

3. **Metatile collision data completeness**
   - What we know: metatiles.json from decoder includes collision field per metatile. MetatileData.CreateDefault() is only used as fallback.
   - What's unclear: Whether all 120+ overworld metatile collision types are correctly set in metatiles.json.
   - Recommendation: Verify a sample of metatiles (water, walls, walkable ground) have correct collision in decoder output.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.3 + FluentAssertions 8.9.0 |
| Config file | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| Quick run command | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~TESTNAME" --no-build -q` |
| Full suite command | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests -q` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| PLAYER-02 | Collision blocks walls/obstacles | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Collision" -q` | Yes (6 tests, 1 failing) |
| PLAYER-03 | Cave/dungeon entry triggers | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~CaveEntry" -q` | No -- Wave 0 |
| PLAYER-04 | Damage + knockback + invincibility | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Damage" -q` | Yes |
| COMBAT-01 | Sword attack 4 directions | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~PlayerCombat" -q` | Yes |
| ENEMY-01 | Overworld enemy spawn + AI | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~OverworldEnemy" -q` | Yes |
| ENEMY-02 | Dungeon enemy spawn + AI | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~DungeonEnemy" -q` | Yes |
| ENEMY-04 | Enemy damage/health values | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~EnemyStats" -q` | Yes |
| ENEMY-05 | Drop counter deterministic | unit | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~DropCounter" -q` | Yes |

### Sampling Rate
- **Per task commit:** `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Collision or FullyQualifiedName~Damage or FullyQualifiedName~PlayerCombat" -q`
- **Per wave merge:** `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests -q`
- **Phase gate:** Full suite green before /gsd:verify-work

### Wave 0 Gaps
- [ ] `tests/ZeldaGame.Tests/Game/Player/CaveEntryTests.cs` -- covers PLAYER-03 (cave/dungeon entry trigger detection)
- [ ] `tests/ZeldaGame.Tests/Game/World/EnemySpawnIntegrationTests.cs` -- covers ENEMY-01/02 spawn wiring
- [ ] Fix existing CollisionMapTests.BuildFromScreen_BoundaryMetatile_HasCorrectCollision -- currently failing

## Sources

### Primary (HIGH confidence)
- Codebase analysis: All .cs files in ZeldaGame project read and analyzed
- CollisionMap.cs, PlayerController.cs, GameState.cs, SceneManager.cs, EnemyManager.cs, EnemySpawner.cs
- Test suite: CollisionTests.cs, CollisionMapTests.cs (identified failing test)

### Secondary (MEDIUM confidence)
- [Zelda Screen Transitions are Undefined Behaviour](https://www.gridbugs.org/zelda-screen-transitions-are-undefined-behaviour/) - PPU scroll implementation, 4px/frame horizontal, 8px/2frames vertical
- [Red Candle - Legend of Zelda Technical Information](https://redcandle.us/Legend_of_Zelda/Technical_Information) - Link 8px movement grid, sub-tile collision
- [ZeldaSpeedRuns - Screen Scrolling](https://www.zeldaspeedruns.com/loz/tech/screen-scrolling) - Screen edge detection mechanics
- [Zelda 1 disassembly (aldonunez)](https://github.com/aldonunez/zelda1-disassembly) - Reference for collision box implementation

### Tertiary (LOW confidence)
- Exact collision hitbox dimensions (8x8 vs 10x10) -- multiple sources agree it's smaller than 16x16 but exact size varies. Using 8x8 as conservative NES-faithful choice.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - no new libraries, all existing code
- Architecture: HIGH - integration patterns are straightforward, existing code structure supports all needed changes
- Collision fix: MEDIUM - exact hitbox size needs validation through gameplay testing
- Enemy sprite mapping: MEDIUM - tile ID mapping needs verification against decoder output
- Pitfalls: HIGH - identified from direct code analysis of current state

**Research date:** 2026-03-26
**Valid until:** Indefinite (project-specific research, not library-version dependent)
