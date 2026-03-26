---
phase: 03-complete-game-content
plan: 01
subsystem: combat
tags: [weapons, projectiles, inventory, items, tdd, xunit]

# Dependency graph
requires:
  - phase: 02-rendering-engine
    provides: "PlayerState, PlayerCombat, EnemyInstance, CollisionMap, InputManager"
provides:
  - "WeaponSystem with 6 projectile types and slot limits"
  - "Inventory class tracking all items, ammo, keys, rings"
  - "ItemDefinitions enum for all NES Zelda items"
  - "UtilityItems trigger logic (raft, ladder, recorder, power bracelet)"
  - "B-button/A-button weapon integration in PlayerCombat"
  - "WeaponDamage NES-accurate constants"
affects: [03-02-enemies, 03-03-bosses, 03-04-dungeons, 03-05-inventory-screen]

# Tech tracking
tech-stack:
  added: []
  patterns: [abstract-projectile-subclass, slot-limited-weapon-factory, per-dungeon-key-tracking]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/Projectile.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/WeaponSystem.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/WeaponDamage.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/SwordBeam.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/Boomerang.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/Arrow.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/Bomb.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/CandleFire.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Weapons/WandProjectile.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Items/Inventory.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Items/ItemDefinitions.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Items/UtilityItems.cs
  modified:
    - ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerCombat.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Player/PlayerState.cs
    - ZeldaDecoder/src/ZeldaGame/Game/Enemies/EnemyPlaceholder.cs

key-decisions:
  - "Abstract Projectile base with virtual OnEnemyHit for weapon-specific behavior (stun vs damage)"
  - "WeaponSystem factory pattern with CountOfType<T> for slot limit enforcement"
  - "B-button = sword swing (beam at full HP), A-button = fire equipped item weapon"
  - "Sword damage scales with sword level in PlayerCombat.CheckHits"
  - "Per-dungeon key tracking via Dictionary<int,int> in Inventory"

patterns-established:
  - "Projectile subclass pattern: override Update() for movement, OnEnemyHit() for effects"
  - "Slot-limited weapon factory: CountOfType<T> guards before creation"
  - "Ammo consumption with boolean return (ConsumeRupee/ConsumeBomb)"

requirements-completed: [COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-05, COMBAT-06, COMBAT-07, COMBAT-08]

# Metrics
duration: 7min
completed: 2026-03-26
---

# Phase 3 Plan 01: Weapons and Items Summary

**Complete weapon projectile system (sword beam, boomerang, arrow, bomb, candle, wand) with inventory tracking, utility items, and PlayerCombat B/A-button integration**

## Performance

- **Duration:** 7 min
- **Started:** 2026-03-26T00:57:42Z
- **Completed:** 2026-03-26T01:04:57Z
- **Tasks:** 2
- **Files modified:** 19

## Accomplishments
- All 6 weapon projectile types with NES-faithful behavior (speeds, ranges, damage values, slot limits)
- Inventory system tracking swords, B-weapons, utility items, rings, per-dungeon keys, rupees, bombs
- PlayerCombat extended with A-button weapon firing and sword beam at full HP
- 59 unit tests passing across weapons, inventory, and combat

## Task Commits

Each task was committed atomically:

1. **Task 1: Weapon projectile system and all 6 weapon types** - `b309f8c` (feat)
2. **Task 2: Inventory system, item definitions, utility items, and PlayerCombat weapon integration** - `67459b3` (feat)

## Files Created/Modified
- `Game/Weapons/Projectile.cs` - Abstract base class with hitbox collision and lifecycle
- `Game/Weapons/WeaponSystem.cs` - Factory with slot limits, manages active projectile list
- `Game/Weapons/WeaponDamage.cs` - NES-accurate damage constants from ROM data tables
- `Game/Weapons/SwordBeam.cs` - Full-HP beam, 3px/frame, destroyed on hit
- `Game/Weapons/Boomerang.cs` - Outward flight + diagonal return, 60-frame stun
- `Game/Weapons/Arrow.cs` - 4px/frame directional, silver variant
- `Game/Weapons/Bomb.cs` - 120-frame fuse, 16-frame explosion, 24px blast radius
- `Game/Weapons/CandleFire.cs` - Blue candle 1x/screen, travel + linger phases
- `Game/Weapons/WandProjectile.cs` - Book upgrade spawns fire at impact
- `Game/Items/Inventory.cs` - Full item tracking with ammo consumption and ring damage reduction
- `Game/Items/ItemDefinitions.cs` - Enum of all NES Zelda collectible items
- `Game/Items/UtilityItems.cs` - Raft/ladder/recorder/power bracelet trigger logic
- `Game/Player/PlayerCombat.cs` - Extended with A-button weapon firing and sword level scaling
- `Game/Player/PlayerState.cs` - Added Inventory property
- `Game/Enemies/EnemyPlaceholder.cs` - Added StunTimer for boomerang stun mechanic

## Decisions Made
- Abstract Projectile base with virtual OnEnemyHit allows weapon-specific behavior (boomerang stun vs arrow damage)
- WeaponSystem uses CountOfType<T> generic method for clean slot limit enforcement
- B-button triggers sword swing (with beam at full HP), A-button fires equipped item -- matches NES input mapping
- Sword damage in CheckHits now scales with SwordLevel (1/2/4 for wooden/white/magical)
- Per-dungeon key tracking uses Dictionary<int,int> for flexible dungeon ID mapping

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing Critical] Added StunTimer to EnemyInstance**
- **Found during:** Task 1 (Boomerang implementation)
- **Issue:** EnemyInstance had no StunTimer property needed for boomerang stun mechanic
- **Fix:** Added `public int StunTimer { get; set; }` to EnemyInstance
- **Files modified:** EnemyPlaceholder.cs
- **Verification:** Boomerang stun tests pass with StunTimer=60
- **Committed in:** b309f8c (Task 1 commit)

---

**Total deviations:** 1 auto-fixed (1 missing critical)
**Impact on plan:** Essential for boomerang stun mechanic. No scope creep.

## Issues Encountered
- Pre-existing test failures in EnemyStats and DropCounter tests (not caused by this plan's changes). Logged to deferred-items.md for future plans.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Weapon system ready for enemy AI integration (enemies can be damaged by all weapon types)
- Inventory ready for item pickup/shop integration and pause screen display
- Utility items have trigger logic stubs ready for collision map integration
- WeaponSystem.UpdateAll() integrates into game loop for projectile lifecycle management

---
*Phase: 03-complete-game-content*
*Completed: 2026-03-26*
