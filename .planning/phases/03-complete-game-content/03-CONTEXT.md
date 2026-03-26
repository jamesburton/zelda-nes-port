# Phase 3: Complete Game Content - Context

**Gathered:** 2026-03-26
**Status:** Ready for planning

<domain>
## Phase Boundary

The full Legend of Zelda game playable from start to finish. All weapons and items functional, all enemy types with NES-faithful AI, all 9 dungeon bosses with attack patterns and vulnerabilities, full dungeon progression with keys/locks/item gates, triforce collection, game over/continue system, inventory/pause screen, and Second Quest with different layouts. Audio, save/continue persistence, and title screen are Phase 4.

</domain>

<decisions>
## Implementation Decisions

### Weapon/Item Behavior
- Exact NES recreation for all weapons: frame timing, hitbox sizes, projectile speeds, damage values, and special rules all match NES originals using ROM data tables
- Sword beam: fires at full health, NES range and speed
- Boomerang: NES diagonal return flight path. Stuns enemies on hit. Magical boomerang has longer range. Returns items to Link. One on screen at a time
- Bow: fires arrows, consumes rupees, correct damage per NES
- Bombs: full NES explosion — 2-second fuse, expanding explosion sprite, blast radius damage, opens bombable walls. Limit 1-2 active at a time
- Candle: shoots fire in facing direction, screen-based use limit (blue candle once per screen, red candle unlimited)
- Wand: fires projectiles with correct NES behavior, book upgrade adds fire trail
- Utility items (raft, ladder, recorder, power bracelet): Claude's discretion to match NES trigger behavior per item (most are passive/automatic)

### Enemy AI Approach
- Per-type behavior scripts: each enemy type gets its own AI class (OctorokAI, MoblinAI, DarknutAI, etc.) with shared base behaviors (random walk, chase player, fire projectile)
- All NES enemy types implemented: Octoroks, Moblins, Tektites, Leevers, Zoras, Lynels, Darknuts, Wizzrobes, Gibdos, Like Likes, Bubbles, Wallmasters, Stalfos, Keese, Gels/Zols, Ropes, Vires, Pols Voice, Lanmolas, Moldorms, Patras, Traps (~25+ types)
- Boss fights: Claude's discretion on phase-based patterns with NES-accurate vulnerabilities (Dodongo eats bombs, Gohma hit in eye when open, Ganon invisible until silver arrows)
- NES deterministic drop counter: global kill counter cycles through fixed drop tables (A/B table per enemy type). Not random — entirely deterministic matching NES behavior
- ROM data tables for enemy speed, health, damage values

### Dungeon Progression Flow
- NES-faithful key system: keys are dungeon-wide (any key opens any locked door in same dungeon), consumed on use. Locked doors, bombable walls, shutter doors (close on entry, open when all enemies killed). Compass reveals triforce room, map reveals floor plan
- NES-accurate dungeon gating: Dungeons 1-4 accessible from start with exploration. Later dungeons gated by items (raft for some, ladder for others). Player can sequence-break if they know where to go — matches NES freedom
- Full NES Second Quest: completely different dungeon locations on overworld, different room layouts, different item locations, harder enemy placements. Accessed by completing Quest 1 or entering name as "ZELDA"
- NES-faithful death/continue: game over screen on death. Continue restarts at dungeon entrance (died in dungeon) or starting screen (died in overworld). Hearts reset to 3. Inventory/rupees/keys preserved. Retry count tracked

### Inventory and Pause Screen
- NES-faithful subscreen: Press Start → game screen scrolls up vertically (~16 frames matching snappier transition speed), inventory slides in from below
- Layout: collected items grid with B-item selector cursor, dungeon map (if owned), triforce pieces display, current rupees/keys/bombs counters
- All item slots visible: uncollected items show as empty/dark slots, collected items show icons. Gives collection progress feeling
- Cursor selection: move between items, select to assign to B button (X key). Press Start again to close (scrolls back down)

### Claude's Discretion
- Boss fight phase patterns and AI details
- Enemy spawn logic per screen (loading from decoder data)
- Utility item trigger behavior per item (matching NES passive/automatic patterns)
- Specific enemy AI movement patterns and timing
- Item pickup animations and effects
- Cave/shop interaction UI
- Heart container placement and collection
- Overworld secret discovery mechanics (burn trees, bomb walls)

</decisions>

<specifics>
## Specific Ideas

- The deterministic drop counter is important for speedrunning integrity — NES speedrunners rely on knowing exactly when bombs/hearts drop
- Sequence-breaking dungeon order is a core part of Zelda's open-world feel — don't force linear progression
- "ZELDA" as player name to access Second Quest is an iconic feature that should be preserved
- EnemyPlaceholder from Phase 2 needs to be fully replaced with real enemy entities and AI

</specifics>

<code_context>
## Existing Code Insights

### Reusable Assets
- EnemyPlaceholder.cs / EnemyContactDamage.cs / EnemyRenderer.cs: Phase 2 stubs — replace with real enemy system but reuse contact damage/knockback/invincibility logic
- PlayerCombat.cs: Has basic sword (12-frame thrust) — extend with sword beam and weapon system
- PlayerState.cs: Player position, HP, direction, animation — extend with inventory and item tracking
- DungeonMap.cs: Room navigation graph — extend with key/lock/door state tracking
- CollisionMap.cs / CollisionMapBuilder.cs: Metatile collision — reuse for enemy collision
- GameState.cs: Six-mode state machine — add Inventory/Paused mode
- ScrollTransition.cs / CascadeWipe.cs: Reuse for dungeon transitions
- GameDataLoader.cs: JSON loading pipeline — extend to load enemy placement and item data
- Decoder output: enemies.json (enemy placements), items.json (item data), caves.json (cave contents)

### Established Patterns
- Per-entity Update/Render pattern (PlayerController/PlayerRenderer)
- TDD with xUnit (121 tests passing)
- TileLookup for pre-computed palette rendering
- SpriteRenderer with alpha blitting and flip support
- State machine for game modes

### Integration Points
- EnemyManager (stub) needs to load actual enemy placement data from decoder JSON per screen
- Weapon projectiles need SpriteRenderer integration for visual rendering
- Inventory screen needs new GameState mode and dedicated renderer
- Boss rooms need special room state tracking (locked until boss defeated)
- Second Quest uses quest2.json data already extracted by Phase 1 decoder

</code_context>

<deferred>
## Deferred Ideas

None — discussion stayed within phase scope

</deferred>

---

*Phase: 03-complete-game-content*
*Context gathered: 2026-03-26*
