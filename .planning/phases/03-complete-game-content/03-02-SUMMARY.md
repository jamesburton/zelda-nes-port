---
phase: 03-complete-game-content
plan: 02
subsystem: enemies
tags: [enemy-ai, nes-faithful, drop-counter, overworld-enemies, state-machine]

requires:
  - phase: 02-rendering-engine
    provides: "EnemyPlaceholder, EnemyContactDamage, CollisionMap, PlayerState, SpriteRenderer"
provides:
  - "EnemyBase abstract class with shared Wander/Chase/FireProjectile behaviors"
  - "EnemyStats with 28+ NES-accurate enemy type lookups"
  - "DropCounter with deterministic NES drop system"
  - "EnemySpawner loading from decoder JSON"
  - "9 overworld enemy AI classes with per-type behavior"
  - "EnemyProjectile system for enemy-fired projectiles"
  - "EnemyManager.UpdateAll driving per-enemy AI"
affects: [03-complete-game-content, dungeon-enemies, bosses, enemy-rendering]

tech-stack:
  added: []
  patterns: [per-type-ai-class, state-machine-enemy-ai, subpixel-movement, deterministic-drop-counter]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyBase.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyInstance.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyManager.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyStats.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/DropCounter.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemySpawner.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyProjectile.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/MovementPatterns.cs
    - ZeldaDecoder/src/ZeldaGame/Data/EnemyDataModels.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/OctorokAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/MoblinAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/TektiteAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/LeeverAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/ZoraAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/LynelAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/PeahatAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/ArmosAI.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/Overworld/GhiniAI.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyPlaceholder.cs (deleted, replaced by EnemyInstance.cs + EnemyManager.cs)

key-decisions:
  - "Curated NES-accurate stats in EnemyStats lookup (not decoder values which have byte alignment issues)"
  - "Per-type AI classes extending EnemyBase abstract class with shared movement helpers"
  - "EnemyProjectile as separate class from weapon Projectile (enemy-owned vs player-owned)"
  - "Subpixel movement using 96/256 per tick x 4 ticks/frame matching NES player movement"
  - "State machines for complex enemies (Tektite, Leever, Zora, Peahat) with timer-driven transitions"

patterns-established:
  - "Per-type enemy AI: each enemy type has its own class extending EnemyBase"
  - "State machine pattern: enum State + timer-driven transitions for complex enemy behaviors"
  - "EnemyBase.PendingProjectiles: AI spawns projectiles, EnemyManager collects them"
  - "EnemyInstance.ApplyStats: single method applies all curated stats from EnemyStats lookup"

requirements-completed: [ENEMY-01, ENEMY-04, ENEMY-05]

duration: 16min
completed: 2026-03-26
---

# Phase 3 Plan 02: Enemy Base System and Overworld AI Summary

**NES-accurate enemy base system with 28+ stat types, deterministic drop counter, 9 overworld AI classes with per-type state machines, and decoder JSON spawning**

## Performance

- **Duration:** 16 min
- **Started:** 2026-03-26T00:58:18Z
- **Completed:** 2026-03-26T01:14:03Z
- **Tasks:** 2 (TDD: 4 RED/GREEN commits)
- **Files modified:** 22

## Accomplishments
- Enemy base system with EnemyBase abstract class providing shared Wander/Chase/FireProjectile behaviors
- EnemyStats lookup with 28+ NES-accurate enemy types (HP, contact damage, speed, drop group, immunity flags)
- Deterministic drop counter matching NES behavior: 10-item group tables, forced fairy at 16 kills, rupee/bomb at 10 consecutive kills
- 9 overworld enemy AI classes with distinct movement and attack patterns
- EnemySpawner loading enemy placements from decoder JSON data
- EnemyManager.UpdateAll driving per-frame AI updates and enemy projectile lifecycle
- All 217 tests passing (48 new enemy tests, 0 regressions)

## Task Commits

Each task was committed atomically (TDD RED then GREEN):

1. **Task 1: Enemy base system** - `b43c3dc` (test: RED), `8c6a303` (feat: GREEN)
2. **Task 2: Overworld enemy AI** - `51aef98` (test: RED), `7df3ba1` (feat: GREEN)

## Files Created/Modified
- `EnemyBase.cs` - Abstract base with Wander/Chase/FireProjectile shared behaviors
- `EnemyInstance.cs` - Extended with TypeId, SubX/Y, StunTimer, AI, DropGroup, ImmunityFlags
- `EnemyManager.cs` - UpdateAll with per-enemy AI, projectile collection, AssignAI routing
- `EnemyStats.cs` - 28+ NES-accurate curated stat entries
- `DropCounter.cs` - Deterministic NES drop tables (groups A/B/C/D), forced drops
- `EnemySpawner.cs` - Loads enemy placements from decoder JSON
- `EnemyProjectile.cs` - Directional and homing enemy-fired projectiles
- `MovementPatterns.cs` - RandomWalk, ChasePlayer, JumpArc, BurrowCycle, TeleportCycle helpers
- `EnemyDataModels.cs` - JSON deserialization models for enemies.json
- `Overworld/OctorokAI.cs` - Wander + rock projectile every ~120 frames
- `Overworld/MoblinAI.cs` - Wander + arrow projectile every ~90 frames
- `Overworld/TektiteAI.cs` - Grounded/jumping state machine with parabolic arc
- `Overworld/LeeverAI.cs` - Underground/surface cycle, invulnerable while burrowed
- `Overworld/ZoraAI.cs` - Hidden/surface/attack/submerge cycle, homing fireball
- `Overworld/LynelAI.cs` - Chases player + sword beam every ~60 frames
- `Overworld/PeahatAI.cs` - Circular flight, invulnerable while flying
- `Overworld/ArmosAI.cs` - Stationary until touched, then aggressive chase
- `Overworld/GhiniAI.cs` - Leader flag, random wander

## Decisions Made
- Used curated NES-accurate stats in code (not decoder output which has byte alignment issues in stat tables)
- Per-type AI classes extending EnemyBase (not monolithic switch statement)
- State machine pattern for complex enemies (Tektite, Leever, Zora, Peahat)
- EnemyProjectile separate from weapon Projectile (different ownership and behavior)
- Subpixel movement matching NES pattern (96/256 per tick, 4 ticks per frame)

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Created WeaponSystem/WandProjectile/CandleFire stubs**
- **Found during:** Task 1 (build failed due to pre-existing test references)
- **Issue:** Weapon test files from Plan 03-01 referenced WeaponSystem, WandProjectile, CandleFire classes that were already implemented in source but some tests used older constructor signatures
- **Fix:** Files were already present from a previous partial execution; confirmed they compiled correctly
- **Files modified:** Already existed: WeaponSystem.cs, WandProjectile.cs, CandleFire.cs
- **Verification:** Full build passes, all 217 tests pass
- **Committed in:** Part of 8c6a303

---

**Total deviations:** 1 auto-fixed (1 blocking)
**Impact on plan:** Weapon stub files were already present, no scope creep.

## Issues Encountered
- Pre-existing weapon test files from Plan 03-01 caused build failures. These were already resolved by existing source files from a previous execution.
- DropCounter wrap test needed adjustment: the forced drop at 10 consecutive kills interferes with simple counter wrap testing. Fixed by resetting consecutive counter with OnPlayerHit() between cycles.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Enemy base system complete and ready for dungeon enemies and bosses (Plan 03)
- EnemyBase class provides foundation for all ~15 dungeon enemy types
- AssignAI in EnemyManager ready to be extended with dungeon type routing
- EnemyProjectile system ready for dungeon enemy projectiles (Goriya boomerangs, Wizzrobe beams)

---
*Phase: 03-complete-game-content*
*Completed: 2026-03-26*
