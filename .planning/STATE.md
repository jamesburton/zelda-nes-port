---
gsd_state_version: 1.0
milestone: v1.0
milestone_name: milestone
status: executing
stopped_at: Completed 06-01-PLAN.md
last_updated: "2026-03-27T01:43:16Z"
last_activity: 2026-03-27 — Completed 06-01 collision and cave entry plan
progress:
  total_phases: 8
  completed_phases: 5
  total_plans: 22
  completed_plans: 20
  percent: 25
---

# Project State

## Project Reference

See: .planning/PROJECT.md (updated 2026-03-26)

**Core value:** Pixel-perfect faithful recreation of the complete original Legend of Zelda, playable in a browser via Blazor
**Current focus:** Gap-filling — graphics, gameplay, and playability verification

## Current Position

Phase: 06-playable-overworld-and-dungeons
Plan: 3 of 3 in phase
Status: Executing phase 6 plans
Last activity: 2026-03-27 — Completed 06-02 enemy spawn wiring and sprite rendering

Progress: [███░░░░░░░] ~30% (enemies wired, sprites rendering)

## Performance Metrics

**Velocity:**
- Total plans completed: 18
- Average duration: 15 min
- Total execution time: 4.5 hours

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| 1. ROM Decoder | 3/3 | 81 min | 27 min |
| 2. Rendering Engine | 5/5 | 61 min | 12 min |
| 3. Game Content | 6/6 | 80 min | 13 min |
| 4. Audio/Save/Polish | 3/3 | 31 min | 10 min |

**Recent Trend:**
- Last 5 plans: 02-04 (10 min), 02-05 (16 min), 03-01 (7 min), 03-02 (16 min), 03-05 (14 min)
- Trend: accelerating

*Updated after each plan completion*
| Phase 03 P03 | 16 | 2 tasks | 18 files |
| Phase 03 P04 | 18 | 2 tasks | 13 files |
| Phase 03 P05 | 14 | 2 tasks | 8 files |
| Phase 03 P06 | 7 | 2 tasks | 13 files |
| Phase 04 P01 | 10 | 2 tasks | 17 files |
| Phase 04 P02 | 11 | 2 tasks | 13 files |
| Phase 04 P03 | 10 | 2 tasks | 14 files |
| Phase 05 P01 | 3 | 2 tasks | 3 files |
| Phase 05 P02 | 5 | 2 tasks | 5 files |
| Phase 06 P01 | 16 | 2 tasks | 10 files |

## Accumulated Context

### Decisions

Decisions are logged in PROJECT.md Key Decisions table.
Recent decisions affecting current work:

- Pixel buffer rendering pattern (putImageData) is non-negotiable for 60fps
- Zelda tile graphics are in PRG-ROM banks 0-3 (CHR-RAM, not CHR-ROM)
- Overworld uses column-based compression, not flat tile grids
- Audio deferred to Phase 4 to avoid blocking playable game
- Palette data in zelda.nes is non-contiguous; extracted from multiple known offsets (Bank 2 + Bank 6)
- Shannon entropy < 5.5 threshold for tile data vs code detection
- Using .NET 10 with System.CommandLine 3.0.0-preview
- SixLabors.ImageSharp for PNG generation (pure .NET, no native deps)
- Column-based overworld decompression with fallback scanning for ROM offsets
- Palette application functional but has room for refinement
- Enemy types use curated stat data combined with ROM stat table scanning
- Audio extraction is best-effort with pointer table scanning and heuristic fallback
- ManifestGenerator scans actual output directory for accuracy
- --strict flag on root command applies to all subcommands
- JSImport/JSExport with MemoryView ArraySegment for zero-copy pixel buffer transfer (not IJSRuntime)
- InputManager uses backing-field setter to re-evaluate button state on scheme switch
- GameLoop exposes UpdateCount/RenderCount for testability without browser context
- Subpixel movement: 96/256 per tick x 4 ticks/frame = 1.5px/frame (NES-faithful)
- Grid correction nudges perpendicular axis 1px/tick toward nearest 8px line
- CollisionMap treats out-of-bounds and negative coords as solid
- PlayerRenderer uses SpriteFrame lookup table with flip flag for Left/Right mirroring
- Reused CollisionType enum from Game.World namespace (avoid duplicate in Data namespace)
- MetatileData uses default tile mapping table (decoder does not export metatile definitions JSON)
- HudRenderer uses pixel-level drawing helpers (not tile-based) for Phase 2 initial implementation
- Decoder output served from wwwroot/game-data/ as Blazor static assets
- 16-frame scroll transition (snappier per user decision, not 32)
- Cascade wipe: 32 columns x 2 frames each, 128 total frames for full wipe cycle
- Cave/stairs entry requires player facing Up (matching NES behavior)
- DungeonMap uses position-based room lookup (row*16+col encoding)
- RoomRenderer: 12x7 metatile room centered with 32px border walls
- System.Drawing.Rectangle for hitbox intersection (built-in, no dependency)
- Auto-incrementing EnemyInstance.Id via static counter for once-per-swing tracking
- Contact damage uses center-to-center vector for knockback direction (larger axis wins)
- EnemyManager.LoadForScreen is stub in Phase 2 -- actual enemy data loading in Phase 3
- Curated NES-accurate stats in EnemyStats lookup (not decoder values which have byte alignment issues)
- Per-type AI classes extending EnemyBase abstract class with shared movement helpers
- EnemyProjectile separate from weapon Projectile (enemy-owned vs player-owned)
- State machines for complex enemies (Tektite, Leever, Zora, Peahat) with timer-driven transitions
- Abstract Projectile base with virtual OnEnemyHit for weapon-specific behavior (stun vs damage)
- WeaponSystem factory pattern with CountOfType<T> for slot limit enforcement
- B-button = sword swing (beam at full HP), A-button = fire equipped item weapon
- Sword damage scales with sword level in PlayerCombat.CheckHits
- Per-dungeon key tracking via Dictionary<int,int> in Inventory
- [Phase 03]: Curated NES-accurate stats in EnemyStats lookup (not decoder values)
- [Phase 03]: Per-type AI classes extending EnemyBase with state machine pattern for complex enemies
- [Phase 03]: HP reset on continue locked at 6 (3 hearts), never MaxHP
- [Phase 03]: Inventory screen uses pixel-level drawing matching HudRenderer pattern
- [Phase 03]: Death flow: Dead(60 frames) -> GameOver(menu) -> HandleContinue -> Playing
- [Phase 03]: Directional front shielding via IsFrontalAttack (weaponDir == opposite of facing = blocked)
- [Phase 03]: OnSpawnChildren callback for splitting enemies (Zol->Gels, Vire->Keese)
- [Phase 03]: Position history queue for segmented worm body following (4-frame delay per segment)
- [Phase 03]: SwordDisabledTimer on PlayerState for Bubble sword disable effect
- [Phase 03]: Arrow instant-kill via weapon-type-aware TakeDamage on PolsVoiceAI
- [Phase 03]: BossBase extends EnemyBase with IsBoss, HeartContainer drop, and defeat persistence
- [Phase 03]: Dodongo bomb-eating uses hitbox overlap with active fuse state (not explosion)
- [Phase 03]: Gohma eye state machine with ForceEyeState test helper for deterministic testing
- [Phase 03]: Ganon cumulative sword damage tracking with configurable threshold for final phase
- [Phase 03]: BossRoomState as separate class for clean persistence across room transitions
- [Phase 03]: DungeonDirection enum separate from Engine.Direction to avoid namespace ambiguity
- [Phase 03]: Shutter doors track entry enemy count (splitting enemies don't increase requirement)
- [Phase 03]: Item gates: dungeons 1-4 free, 5=raft, 6=ladder, 7=recorder, 8=bracelet, 9=all triforce
- [Phase 04]: Injectable Action delegate for JS audio bridge enables unit testing without browser
- [Phase 04]: PeriodicWave Fourier coefficients (64 harmonics) for NES-accurate pulse duty cycles
- [Phase 04]: SFX ticks before music in AudioManager.Tick() to prevent channel state conflicts
- [Phase 04]: setTargetAtTime with 3ms smoothing to avoid audio clicks
- [Phase 04]: Injectable storage delegates (Func/Action) for SaveManager testability without browser context
- [Phase 04]: Shared pixel font glyph system (TitleScreen.GetGlyph) reused across all title screens
- [Phase 04]: Game boots to TitleScreen mode (not Loading) for NES-faithful boot flow
- [Phase 04]: SaveData version field (int=1) for future migration support
- [Phase 04]: Non-NES key edge detection via InputManager.ConsumeKeyPress for M/+/- without modifying NES button enum
- [Phase 04]: Mode-based music dedup: _lastMusicMode prevents redundant PlayTrack calls
- [Phase 04]: NES-faithful consumable reset on continue: rupees=0, keys cleared, bombs=8
- [Phase 04]: Save-quit from inventory via Select button (NES pause menu pattern)
- [Phase 05]: Column-major flattening for metatile grids (col*7+row indexing)
- [Phase 05]: Sprite palette offset defaults to 4 when context data unavailable
- [Phase 05]: SceneManager-first with ScreenRenderer fallback for backwards compatibility
- [Phase 05]: SpritePaletteOffset as property on GameState set from GameDataLoader
- [Phase 05]: Simple colored square for equipped B-item indicator (full sprites Phase 7)
- [Phase 06]: 8x8 hitbox at offset (X+4, Y+8) for NES-accurate bottom-center collision
- [Phase 06]: CaveFileEntry schema updated to match actual caves.json (caveType, contents, romOffset)
- [Phase 06]: Dungeon number from contents string parsing ("Dungeon N entrance")
- [Phase 06]: First cave per screen wins in lookup dictionary (TryAdd for dedup)
- [Phase 06]: Enemy sprite tile IDs use estimated NES offsets starting at tile 36, TODO for decoder refinement
- [Phase 06]: Blue enemy variants use spritePaletteOffset + 1 for alternate palette
- [Phase 06]: Hit flash uses palette 0 with blink-on-odd-frames effect
- [Phase 06]: CalculateCurrentScreenId: overworld=row*16+col, dungeon=room.Position

### Pending Todos

None yet.

### Blockers/Concerns

None yet.

## Session Continuity

Last session: 2026-03-27T01:43:16Z
Stopped at: Completed 06-01-PLAN.md
Resume file: .planning/phases/06-playable-overworld-and-dungeons/06-01-SUMMARY.md
