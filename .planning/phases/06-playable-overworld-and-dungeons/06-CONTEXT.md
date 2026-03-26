# Phase 6: Playable Overworld and Dungeons - Context

**Gathered:** 2026-03-26
**Status:** Ready for planning

<domain>
## Phase Boundary

Player can navigate the full overworld and all 9 dungeons — movement with correct collision detection, screen scroll transitions in all 4 directions, cave/dungeon/staircase entry from the overworld, and enemies spawning on overworld screens and dungeon rooms using decoded placement data. This phase also fixes Phase 5 rendering issues (Link sprite, overworld tilesets, dungeon room interiors).

</domain>

<decisions>
## Implementation Decisions

### Collision Behavior
- NES-faithful wall sliding: if one axis is blocked but the other isn't, Link slides along the wall
- Exact NES half-tile overlap tolerance: Link can squeeze through 1-tile gaps when partially aligned, grid correction nudges him into alignment (1px/tick toward nearest 8px line already implemented)
- Smaller hitbox for wall collision (NES-accurate ~8x8 to 12x12 centered), not full 16x16 sprite. Research exact NES hitbox sizes
- Fix PLAYER-02 failing collision test as a priority — collision is core to playability
- CollisionMap out-of-bounds = solid (already implemented, keep)

### Screen Transition Wiring
- NES-faithful edge-trigger: when Link reaches screen boundary, scroll transition starts immediately. Link appears on opposite side of new screen
- NES-faithful per-type transitions: research exact NES transition types and match each (staircase transition, cave entry, dungeon room-to-room scroll, overworld scroll)
- 16-frame scroll transitions (already decided in earlier phase, carry forward)
- Reuse ScrollTransition.cs for overworld and dungeon room-to-room scrolling
- CascadeWipe.cs for appropriate entry transitions as NES uses them
- SceneManager already handles overworld/dungeon/cave switching — wire transition triggers into it
- Cave/stairs entry requires player facing Up (NES behavior, already decided)

### Enemy Spawn Behavior
- NES-faithful: enemies spawn immediately on screen entry (no fade-in/animation)
- NES-faithful: enemies respawn when re-entering a screen (reset per visit)
- Spawn positions from decoded placement data via EnemySpawner.LoadForScreen (already built)
- Claude's discretion: integration approach for triggering spawns (SceneManager vs game loop)
- Claude's discretion: unified vs separate dungeon spawner (room IDs vs screen IDs)
- EnemyManager.AssignAI already maps all overworld and dungeon enemy types to AI classes

### Visual Fidelity
- Fix ALL rendering issues in this phase: Link sprite, overworld tilesets, dungeon room interiors
- Link must render with correct NES sprite (not green rectangle) — PlayerRenderer uses SpriteFrame lookup table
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

</decisions>

<specifics>
## Specific Ideas

- "NES-faithful" is always the correct answer for this pixel-perfect v1 — when in doubt, match the original NES behavior exactly
- The PLAYER-02 collision test failure is a known blocker that must be resolved
- Several Phase 5 rendering issues (RENDER-04, RENDER-05, PLAYER-01 green rectangle) need rework as part of this phase
- Enemy AI classes are all already built (Phase 3) — this phase wires them to actual screen data, not the AI itself
- EnemySpawner already handles position offsets for multiple enemies of same type (i * 24 horizontal offset)

</specifics>

<code_context>
## Existing Code Insights

### Reusable Assets
- SceneManager.cs: Scene switching (overworld/dungeon/cave) with EnterCave, EnterDungeon, ExitToOverworld — needs transition wiring
- EnemyManager.cs: Full AI assignment for all enemy types, LoadForScreen, UpdateAll, CleanupDead — needs to be called on screen changes
- EnemySpawner.cs: Creates EnemyInstance lists from decoder JSON — functional, needs wiring
- CollisionMap.cs / CollisionMapBuilder.cs: Metatile-based collision — needs hitbox size fix
- ScrollTransition.cs: Overworld scroll — needs integration with screen change triggers
- CascadeWipe.cs: Wipe transition — available for cave/dungeon entry
- PlayerRenderer.cs: SpriteFrame lookup with flip flags — needs sprite data fix (currently green rectangle)
- ScreenRenderer.cs: Overworld rendering — needs tileset correction
- RoomRenderer.cs: Dungeon rooms (12x7 metatile, 32px border) — needs interior tile fix
- OverworldMap.cs: Screen navigation with MoveToScreen
- DungeonMap.cs: Room navigation with position-based lookup
- CaveRenderer.cs / ShopInteraction.cs: Cave rendering and shop logic
- DungeonProgression.cs: Key/lock/door state tracking
- OverworldSecrets.cs: Bombable walls, burn trees
- SecondQuest.cs: Quest-appropriate dungeon data selection

### Established Patterns
- Per-entity Update/Render pattern (PlayerController/PlayerRenderer)
- SceneManager-first with ScreenRenderer fallback for backwards compatibility
- TDD with xUnit (test suite exists)
- TileLookup for pre-computed palette rendering
- SpriteRenderer with alpha blitting and flip support
- State machine for game modes (GameState.cs)
- Column-major flattening for metatile grids (col*7+row indexing)

### Integration Points
- EnemyManager.LoadForScreen needs to be called when SceneManager transitions complete
- PlayerController needs collision hitbox size adjustment
- GameState game loop needs to wire screen edge detection → transition triggers
- ScreenRenderer/RoomRenderer need tileset and room data fixes from decoder output
- PlayerRenderer needs correct sprite data loading (fix green rectangle)
- EnemyRenderer needs per-type sprite lookup from decoded sprite sheets

</code_context>

<deferred>
## Deferred Ideas

None — discussion stayed within phase scope

</deferred>

---

*Phase: 06-playable-overworld-and-dungeons*
*Context gathered: 2026-03-26*
