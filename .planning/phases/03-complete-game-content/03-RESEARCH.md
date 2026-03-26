# Phase 3: Complete Game Content - Research

**Researched:** 2026-03-26
**Domain:** NES Legend of Zelda game mechanics recreation (enemies, weapons, items, dungeons, progression)
**Confidence:** HIGH

## Summary

Phase 3 transforms the existing rendering engine and basic combat from Phase 2 into a fully playable Legend of Zelda game. The scope is massive -- approximately 25+ enemy types with distinct AI, 9 bosses with unique mechanics, 8+ weapons/items, a deterministic drop system, dungeon key/lock progression, inventory screen, death/continue system, and a complete Second Quest. The existing codebase provides solid foundations: EnemyInstance/EnemyManager stubs ready for real AI, PlayerCombat ready for weapon system extension, DungeonMap/SceneManager ready for progression logic, and decoder JSON data (enemies.json, items.json, caves.json, quest1.json, quest2.json) already extracted and served as static assets.

The NES game uses a fixed object slot system (19 max objects), grid-based movement with 4 ticks per frame, and a deterministic drop counter that is critical for faithful recreation. Enemy AI follows simple patterns (wander, chase, shoot) with per-type behavior scripts. Boss fights have specific vulnerability rules (Dodongo eats bombs, Gohma's eye, Ganon requires silver arrows). The inventory subscreen scrolls up vertically when Start is pressed.

**Primary recommendation:** Build in layers -- weapon system and enemy base class first, then individual enemy/boss implementations, then progression/dungeon mechanics, then inventory screen and death/continue. Use the decoder JSON data as the source of truth for enemy placements and stats, but curate NES-accurate stat values since the decoder output has some raw byte parsing artifacts.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- Exact NES recreation for all weapons: frame timing, hitbox sizes, projectile speeds, damage values, and special rules all match NES originals using ROM data tables
- Sword beam: fires at full health, NES range and speed
- Boomerang: NES diagonal return flight path. Stuns enemies on hit. Magical boomerang has longer range. Returns items to Link. One on screen at a time
- Bow: fires arrows, consumes rupees, correct damage per NES
- Bombs: full NES explosion -- 2-second fuse, expanding explosion sprite, blast radius damage, opens bombable walls. Limit 1-2 active at a time
- Candle: shoots fire in facing direction, screen-based use limit (blue candle once per screen, red candle unlimited)
- Wand: fires projectiles with correct NES behavior, book upgrade adds fire trail
- Per-type behavior scripts: each enemy type gets its own AI class (OctorokAI, MoblinAI, DarknutAI, etc.) with shared base behaviors (random walk, chase player, fire projectile)
- All NES enemy types implemented (~25+ types)
- NES deterministic drop counter: global kill counter cycles through fixed drop tables (A/B table per enemy type). Not random -- entirely deterministic matching NES behavior
- ROM data tables for enemy speed, health, damage values
- NES-faithful key system: keys are dungeon-wide, consumed on use. Locked doors, bombable walls, shutter doors
- NES-accurate dungeon gating: Dungeons 1-4 accessible from start, later dungeons gated by items. Sequence-breaking allowed
- Full NES Second Quest: different dungeon locations, room layouts, item locations, harder enemies. Accessed by completing Quest 1 or entering "ZELDA"
- NES-faithful death/continue: game over on death, continue restarts at dungeon entrance or starting screen, hearts reset to 3, inventory/rupees/keys preserved
- NES-faithful subscreen: Start scrolls game up (~16 frames), inventory slides in. Layout: items grid with B-item selector, dungeon map, triforce display, counters

### Claude's Discretion
- Boss fight phase patterns and AI details
- Enemy spawn logic per screen (loading from decoder data)
- Utility item trigger behavior per item (matching NES passive/automatic patterns)
- Specific enemy AI movement patterns and timing
- Item pickup animations and effects
- Cave/shop interaction UI
- Heart container placement and collection
- Overworld secret discovery mechanics (burn trees, bomb walls)

### Deferred Ideas (OUT OF SCOPE)
None -- discussion stayed within phase scope
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|-----------------|
| COMBAT-02 | Sword beam fires at full health matching NES range and speed | Sword beam object uses slot $0E, fires when HP=MaxHP, travels full screen width at standard projectile speed |
| COMBAT-03 | Boomerang stuns enemies and retrieves items with correct flight path | Boomerang uses slot $0F, diagonal return path, stun timer at $3C, one on screen at a time |
| COMBAT-04 | Bow fires arrows consuming rupees with correct damage | Arrow uses slot $12, consumes 1 rupee per shot, travels in facing direction |
| COMBAT-05 | Bombs placed and explode with correct blast radius and timing | Bombs use slots $10-11, 2-second fuse (~120 frames), expanding explosion sprite, opens bombable walls |
| COMBAT-06 | Candle shoots fire with screen-based use limits | Fire uses slots $10-11, blue candle 1x per screen, red candle unlimited |
| COMBAT-07 | Magic wand fires projectiles correctly | Wand uses slot $12, book upgrade creates fire trail at impact point |
| COMBAT-08 | All other items functional (raft, ladder, recorder, etc.) | Utility items are passive/trigger-based, each has specific activation context |
| ENEMY-01 | All overworld enemy types with NES-faithful AI | ~10 overworld types: Octoroks, Moblins, Tektites, Leevers, Zoras, Lynels, Peahats, Armos, Ghini, Rocks |
| ENEMY-02 | All dungeon enemy types with NES-faithful AI | ~15 dungeon types: Stalfos, Darknuts, Wizzrobes, Gibdos, Like Likes, Keese, Gels/Zols, Ropes, Vires, Pols Voice, Goriya, Wallmasters, Bubbles, Lanmolas, Moldorms |
| ENEMY-03 | All 9 dungeon bosses with correct patterns and vulnerabilities | Aquamentus, Dodongo, Manhandla, Gleeok, Digdogger, Gohma, Patra, Ganon (detailed below) |
| ENEMY-04 | Enemy damage and health match NES data tables | Curated HP/damage table needed; decoder values need validation against known NES values |
| ENEMY-05 | Enemy drop system matches NES deterministic drop counter | Kill counter 0-9 cycling, groups A/B/C/D/X, forced drops at 10-kill and 16-kill streaks |
| PROG-01 | All 9 dungeons accessible with item-gated progression | Dungeons 1-4 open, 5+ require raft/ladder/etc. from quest JSON data |
| PROG-02 | Triforce collection tracked, completion triggers Second Quest | 8 triforce pieces (dungeons 1-8), collecting all unlocks dungeon 9, completing game unlocks Quest 2 |
| PROG-03 | Item gates function correctly | Raft passages, ladder gaps, power bracelet rocks, recorder warps |
| PROG-04 | Second Quest with different layouts, items, enemies | Uses quest2.json data already decoded; different dungeon entrance locations on overworld |
| PROG-05 | Game over and continue with correct death/respawn | Death triggers game over screen, continue resets HP to 3 hearts, preserves inventory |
| INPUT-02 | Inventory/pause screen accessible and functional | Start key triggers vertical scroll transition, subscreen with item grid and B-button selector |
</phase_requirements>

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| .NET 10 | 10.0 | Runtime and language | Already established in Phase 2 |
| Blazor WebAssembly | 10.0 | Browser hosting | Already established |
| System.Text.Json | built-in | JSON deserialization | Already used by GameDataLoader |
| System.Drawing.Rectangle | built-in | Hitbox intersection | Already used by PlayerCombat and EnemyContactDamage |
| xUnit | 2.9.3 | Test framework | Already established with 121 tests |
| FluentAssertions | 8.9.0 | Test assertions | Already established |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| coverlet.collector | 6.0.4 | Code coverage | Test runs |

### Alternatives Considered
None -- stack is fully established from Phase 2. No new dependencies needed.

## Architecture Patterns

### Recommended Project Structure
```
ZeldaGame/
  Game/
    Enemies/
      Base/
        EnemyBase.cs          # Abstract base with shared logic
        EnemyAI.cs            # AI behavior interface/base
        MovementPatterns.cs   # Wander, Chase, Flee helpers
      Overworld/
        OctorokAI.cs          # Per-type AI classes
        MoblinAI.cs
        TektiteAI.cs
        LeeverAI.cs
        ZoraAI.cs
        LynelAI.cs
        PeahatAI.cs
        ArmosAI.cs
        GhiniAI.cs
      Dungeon/
        StalfosAI.cs
        DarknutAI.cs
        WizzrobeAI.cs
        GoriyaAI.cs
        GibdoAI.cs
        LikeLikeAI.cs
        KeeseAI.cs
        GelZolAI.cs
        RopeAI.cs
        VireAI.cs
        PolsVoiceAI.cs
        WallmasterAI.cs
        BubbleAI.cs
        LanmolaAI.cs
        MoldormAI.cs
      Bosses/
        AquamentusAI.cs
        DodongoAI.cs
        ManhandlaAI.cs
        GleeokAI.cs
        DigdoggerAI.cs
        GohmaAI.cs
        PatraAI.cs
        GanonAI.cs
      EnemyInstance.cs        # Extended from Phase 2
      EnemyManager.cs         # Extended from Phase 2
      EnemyRenderer.cs        # Extended with real sprites
      EnemySpawner.cs         # Loads placements from JSON
      DropCounter.cs          # Deterministic drop system
    Weapons/
      WeaponSystem.cs         # Manages active projectiles
      SwordBeam.cs
      Boomerang.cs
      Arrow.cs
      Bomb.cs
      CandleFire.cs
      WandProjectile.cs
    Items/
      Inventory.cs            # Player inventory state
      ItemPickup.cs           # Pickup animation/effects
      ItemDefinitions.cs      # All item IDs and properties
      UtilityItems.cs         # Raft, ladder, recorder, etc.
    Player/
      PlayerCombat.cs         # Extended with weapon system
      PlayerState.cs          # Extended with inventory
    World/
      DungeonProgression.cs   # Key/lock/door state
      DungeonMap.cs           # Extended with progression
      SecondQuest.cs          # Quest switching logic
      OverworldSecrets.cs     # Bombable walls, burnable trees
    HUD/
      InventoryScreen.cs      # Pause/subscreen renderer
      GameOverScreen.cs       # Death/continue screen
      InventoryTransition.cs  # Vertical scroll animation
    Caves/
      CaveRenderer.cs         # Cave/shop interior rendering
      ShopInteraction.cs      # Buy/sell mechanics
  Data/
    EnemyDataModels.cs        # Deserialization for enemies.json
    ItemDataModels.cs         # Deserialization for items.json
    CaveDataModels.cs         # Deserialization for caves.json
```

### Pattern 1: Per-Type Enemy AI with Shared Base
**What:** Each enemy type has its own AI class inheriting from EnemyBase. Shared behaviors (wander, chase, shoot) are composable helpers.
**When to use:** All enemy implementations.
**Example:**
```csharp
// Follows existing per-entity Update/Render pattern from Phase 2
public abstract class EnemyBase
{
    public EnemyInstance Instance { get; }
    public abstract void Update(PlayerState player, CollisionMap collision);

    // Shared behaviors
    protected void Wander(CollisionMap collision) { /* random direction, grid-aligned */ }
    protected void ChasePlayer(PlayerState player, CollisionMap collision) { /* move toward player */ }
    protected void FireProjectile(Direction dir, int speed) { /* create projectile */ }
}

public class OctorokAI : EnemyBase
{
    private int _shotTimer;
    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision);
        if (--_shotTimer <= 0) { FireProjectile(Instance.Facing, 2); _shotTimer = 120; }
    }
}
```

### Pattern 2: Weapon Projectile System
**What:** All weapon projectiles share a common lifecycle (create, update position, check collision, destroy). Each has type-specific behavior.
**When to use:** All ranged weapons (sword beam, boomerang, arrow, bomb, candle, wand).
**Example:**
```csharp
public abstract class Projectile
{
    public int X { get; set; }
    public int Y { get; set; }
    public bool IsActive { get; set; }
    public abstract void Update(List<EnemyBase> enemies, CollisionMap collision);
    public abstract void Render(PixelBuffer buffer);
}

public class SwordBeam : Projectile
{
    // Fires only when player HP == MaxHP
    // Travels in facing direction at ~3px/frame until off-screen or hitting enemy
}
```

### Pattern 3: Deterministic Drop Counter
**What:** Global kill counter (0-9 cycling) with group-based drop tables plus forced drop counters (10-kill rupee/bomb, 16-kill fairy).
**When to use:** Every enemy death.
**Example:**
```csharp
public class DropCounter
{
    private int _killCounter; // 0-9 cycling
    private int _consecutiveKills; // resets on player hit
    private bool _bombFlag; // 10th kill was with bomb
    private int _fairyCount; // counts to 16

    public ItemDrop? OnEnemyKilled(EnemyDropGroup group, bool killedWithBomb)
    {
        if (group == EnemyDropGroup.X) return null;
        _consecutiveKills++;
        _fairyCount++;

        // Forced drops take priority
        if (_fairyCount >= 16) { _fairyCount = 0; return ItemDrop.Fairy; }
        if (_consecutiveKills >= 10) { _consecutiveKills = 0; return _bombFlag ? ItemDrop.Bomb : ItemDrop.FiveRupees; }

        // Standard drop based on group and counter
        var drop = DropTable.GetDrop(group, _killCounter);
        _killCounter = (_killCounter + 1) % 10;
        return drop;
    }

    public void OnPlayerHit() { _consecutiveKills = 0; _bombFlag = false; }
}
```

### Pattern 4: Inventory Screen State Machine
**What:** Inventory screen is a new GameMode with its own scroll-in/scroll-out transition and cursor-based item selection.
**When to use:** When player presses Start.
**Example:**
```csharp
// Add to GameMode enum: Inventory
// Transition: Playing -> InventoryTransition (scrolling up ~16 frames) -> Inventory
// Transition back: Inventory -> InventoryTransition (scrolling down) -> Playing
```

### Anti-Patterns to Avoid
- **Monolithic enemy class:** Do NOT put all enemy behavior in a single switch statement. Use per-type AI classes as user decided.
- **Random drops:** The NES drop system is deterministic. Never use Random for item drops.
- **Shared key pool across dungeons:** Keys are per-dungeon in the NES game, not cross-dungeon.
- **Hardcoded enemy placements:** Load from decoder JSON (enemies.json), not hardcoded positions.
- **Linear dungeon forcing:** The NES allows sequence-breaking. Don't gate dungeons 1-4 artificially.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Hitbox intersection | Custom overlap math | System.Drawing.Rectangle.IntersectsWith | Already proven in PlayerCombat, handles edge cases |
| JSON deserialization | Manual parsing | System.Text.Json with model classes | Already established pattern in GameDataLoader |
| Sprite rendering | New rendering pipeline | SpriteRenderer.BlitTile/BlitTileFlippedH/V | Already handles transparency, clipping, flipping |
| Grid-based collision | New collision system | CollisionMap + CollisionMapBuilder | Already handles metatile collision, OOB |

**Key insight:** Phase 2 established all the low-level infrastructure. Phase 3 should build game content ON TOP of it, not rebuild any rendering/collision/input systems.

## Common Pitfalls

### Pitfall 1: Decoder Enemy Stats Are Not NES-Accurate
**What goes wrong:** The enemies.json from the decoder has raw byte parsing that produces incorrect stat values (e.g., Octorok health=133 instead of 1 HP, Darknut damage=24 instead of 2). The decoder scanned ROM tables but byte alignment is off.
**Why it happens:** ROM enemy stat tables have complex encoding (health stored as multiples of $10 in RAM $0485, max effective value 15). The decoder's heuristic scanning got some offsets wrong.
**How to avoid:** Create a curated `EnemyStats` lookup table in code with NES-accurate values. Use decoder data for enemy TYPE NAMES and PLACEMENTS, but override stats with known-correct values.
**Warning signs:** Enemy dies in one hit when it should take 4, or enemy deals way too much damage.

### Pitfall 2: Boomerang Diagonal Return Path Math
**What goes wrong:** The NES boomerang has a specific diagonal return behavior where both X and Y interpret subpixel position independently, creating an unpredictable diagonal arc.
**Why it happens:** On NES, subpixel position is shared between axes during diagonal movement, causing speed anomalies.
**How to avoid:** Implement boomerang as: fly outward in facing direction, then arc back toward player position with independent axis tracking. Don't try to make it a simple linear return.
**Warning signs:** Boomerang returns in a straight line instead of curving.

### Pitfall 3: Darknut Directional Immunity
**What goes wrong:** Darknuts can only be hit from the sides or behind, never from the front (where their shield faces). Implementing this incorrectly makes them trivially easy or impossibly hard.
**Why it happens:** Need to compare sword direction against enemy facing direction.
**How to avoid:** Check if weapon hit direction opposes enemy facing. If sword direction == enemy facing direction, block the hit.
**Warning signs:** Darknuts die from any direction, or are invulnerable from all directions.

### Pitfall 4: Shutter Doors Not Reopening
**What goes wrong:** Shutter doors close when entering a room and should open when all enemies are killed. If enemy count tracking is wrong, doors stay permanently shut.
**Why it happens:** Enemies that split (Zols into Gels, Vires into Keese) change the enemy count. Dead enemies not cleaned up properly.
**How to avoid:** Track "required kills" at room entry. Shutter opens when all required enemies are dead. Splitting enemies should not increase the required kill count.
**Warning signs:** Room gets stuck with doors locked after clearing all visible enemies.

### Pitfall 5: Key System Scope
**What goes wrong:** Using keys from one dungeon in another, or keys persisting between dungeon visits incorrectly.
**Why it happens:** NES keys are dungeon-scoped -- any key works on any locked door in the SAME dungeon, but key counts don't transfer between dungeons.
**How to avoid:** Store key count per dungeon. Reset key count when leaving a dungeon (keys are consumed on use, leftover keys are lost on exit).
**Warning signs:** Player has keys from dungeon 1 usable in dungeon 3.

### Pitfall 6: Game Over HP Reset
**What goes wrong:** Continue after death should reset HP to 3 hearts (6 half-hearts), NOT full health. Getting this wrong makes the game too easy or too hard.
**Why it happens:** Confusing "max HP" with "continue HP".
**How to avoid:** On continue: set HP = 6 (3 hearts), preserve MaxHP, preserve all inventory/items/rupees/keys.
**Warning signs:** Player respawns with full hearts or with zero hearts.

### Pitfall 7: Object Slot Limits
**What goes wrong:** Too many projectiles/enemies on screen causing performance issues or visual glitches.
**Why it happens:** NES had strict 19-object limit. Without enforcing limits, bombs + sword beams + enemy projectiles can pile up.
**How to avoid:** Enforce projectile limits: 1 sword beam, 1 boomerang, 2 bombs max, 1 arrow, limited enemy projectiles. Match NES slot allocation.
**Warning signs:** Multiple boomerangs or arrows on screen simultaneously.

## Code Examples

### Extending EnemyInstance for Phase 3
```csharp
// Extend existing EnemyInstance with Phase 3 properties
public sealed class EnemyInstance
{
    // ... existing Phase 2 properties (Id, X, Y, HP, MaxHP, etc.)

    // Phase 3 additions:
    public int TypeId { get; set; }           // Links to enemy type definition
    public Direction Facing { get; set; }      // Current facing direction
    public EnemyDropGroup DropGroup { get; set; }
    public int SubX { get; set; }             // Subpixel X (0-255)
    public int SubY { get; set; }             // Subpixel Y (0-255)
    public int Speed { get; set; }            // Subpixel speed per tick
    public int StunTimer { get; set; }        // Boomerang stun countdown
    public int ObjectTimer { get; set; }      // General-purpose timer (auto-decrement)
    public int ImmunityFlags { get; set; }    // Weapon immunity bitmask
    public bool IsMoving { get; set; }
    public int AnimationFrame { get; set; }
    public int AnimationTimer { get; set; }
    public EnemyBase? AI { get; set; }        // Per-type AI behavior
}
```

### Curated Enemy Stats Table
```csharp
// NES-accurate stats (not from decoder -- decoder values have byte alignment issues)
public static class EnemyStats
{
    public static readonly Dictionary<string, EnemyStat> Stats = new()
    {
        // Overworld enemies: { Name, HP, ContactDamage, Speed, DropGroup, ImmunityFlags }
        ["RedOctorok"]    = new(1,  1, 1, EnemyDropGroup.A, 0),
        ["BlueOctorok"]   = new(2,  1, 2, EnemyDropGroup.A, 0),
        ["RedMoblin"]     = new(2,  1, 1, EnemyDropGroup.B, 0),
        ["BlueMoblin"]    = new(3,  1, 2, EnemyDropGroup.B, 0),
        ["RedTektite"]    = new(1,  1, 2, EnemyDropGroup.B, 0),
        ["BlueTektite"]   = new(1,  1, 3, EnemyDropGroup.B, 0),
        ["RedLeever"]     = new(2,  1, 1, EnemyDropGroup.D, 0),
        ["BlueLeever"]    = new(4,  2, 2, EnemyDropGroup.D, 0),
        ["Zora"]          = new(2,  1, 0, EnemyDropGroup.C, 0),
        ["RedLynel"]      = new(4,  2, 2, EnemyDropGroup.C, 0),
        ["BlueLynel"]     = new(6,  4, 2, EnemyDropGroup.C, 0),
        ["Peahat"]        = new(2,  1, 2, EnemyDropGroup.C, 0),  // invincible when flying
        ["Armos"]         = new(3,  1, 2, EnemyDropGroup.C, 0),
        ["Ghini"]         = new(9,  1, 1, EnemyDropGroup.C, 0),

        // Dungeon enemies
        ["Stalfos"]       = new(2,  1, 1, EnemyDropGroup.D, 0),
        ["RedDarknut"]    = new(4,  2, 1, EnemyDropGroup.B, 0),  // front-shielded
        ["BlueDarknut"]   = new(8,  2, 2, EnemyDropGroup.B, 0),  // front-shielded
        ["RedWizzrobe"]   = new(4,  2, 0, EnemyDropGroup.C, 0),  // teleports
        ["BlueWizzrobe"]  = new(10, 2, 0, EnemyDropGroup.C, 0),  // teleports
        ["RedGoriya"]     = new(3,  1, 1, EnemyDropGroup.B, 0),
        ["BlueGoriya"]    = new(5,  2, 1, EnemyDropGroup.B, 0),
        ["Gibdo"]         = new(7,  2, 1, EnemyDropGroup.D, 0),
        ["LikeLike"]      = new(9,  1, 1, EnemyDropGroup.C, 0),  // steals shield
        ["Keese"]         = new(1,  1, 2, EnemyDropGroup.X, 0),
        ["Gel"]           = new(1,  1, 1, EnemyDropGroup.X, 0),  // boomerang kills
        ["Zol"]           = new(1,  1, 1, EnemyDropGroup.D, 0),  // splits into 2 Gels
        ["Rope"]          = new(1,  1, 3, EnemyDropGroup.C, 0),  // charges when aligned
        ["Vire"]          = new(1,  1, 2, EnemyDropGroup.D, 0),  // splits into 2 Keese
        ["PolsVoice"]     = new(10, 2, 2, EnemyDropGroup.D, 0),  // arrow instant-kill
        ["Wallmaster"]    = new(2,  1, 2, EnemyDropGroup.D, 0),  // sends to entrance
        ["Bubble"]        = new(0,  0, 2, EnemyDropGroup.X, 0x3F), // unkillable, disables sword
    };
}
```

### Weapon Damage Values
```csharp
// NES-accurate weapon damage (in hit points, where Wooden Sword = 1)
public static class WeaponDamage
{
    public const int WoodenSword = 1;
    public const int WhiteSword = 2;    // half the hits
    public const int MagicalSword = 4;  // quarter the hits
    public const int SwordBeam = 1;     // same as wooden sword always
    public const int Arrow = 2;         // same as white sword
    public const int SilverArrow = 4;   // instant-kill most, needed for Ganon
    public const int Bomb = 4;          // same as magical sword
    public const int Boomerang = 0;     // stun only (except Gel/Keese: kills)
    public const int MagicalBoomerang = 0; // stun only, longer range
    public const int WandBeam = 2;
    public const int Fire = 1;          // candle or book flame
}
```

### Boss Vulnerability Reference
```csharp
// Boss-specific kill mechanics
public static class BossData
{
    // Aquamentus (Dungeons 1, 7 in Q2): Moves back/forth, fires 3 fireballs spread
    // HP: 6 wooden sword hits. Vulnerable to: Sword, Bombs, Arrow, Wand

    // Dodongo (Dungeons 2, 5 in Q2): Walks in pattern, immune to all weapons
    // Kill method: Feed 2 bombs (place in path, Dodongo "eats" them). Sword after stunned

    // Manhandla (Dungeon 3): 4 petals + center. Center bomb kills all petals
    // Each petal: 3 HP. Speeds up as petals die. Vulnerable to: Sword, Bombs

    // Gleeok (Dungeons 4, 6, 8): Multi-headed dragon, 2/3/4 heads by dungeon
    // First head: 10 hits. Remaining: 6 hits each. Severed heads fly and shoot fireballs
    // Vulnerable to: Sword (body/head), Wand body only

    // Digdogger (Dungeon 5, 7): Invulnerable until Recorder played (shrinks)
    // After shrink: splits into 1 or 3 mini-Digdoggers, 2 bomb hits each
    // Vulnerable (after recorder): All weapons including Boomerang

    // Gohma (Dungeons 6, 8): Moves side to side, periodically opens eye
    // Kill method: Arrow to open eye. Red Gohma: 1 arrow. Blue Gohma: 3 arrows
    // Immune to all other weapons

    // Patra (Dungeon 9): 8 orbiting pieces + core. Two orbit patterns (2D circle, 3D ellipse)
    // Kill babies first with sword, then attack core (11 HP sword hits)

    // Ganon (Dungeon 9): INVISIBLE. Moves in figure-8 pattern, 4 blocks then 90-degree turn
    // Hit with sword to make briefly visible. Need 4 Magic Sword / 8 White / 15 Wooden hits
    // When hit enough: turns red/brown. MUST use Silver Arrow to finish
    // Immune to everything except Sword (for revealing) and Silver Arrow (for killing)
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Placeholder red squares for enemies | Real per-type sprites via SpriteRenderer | Phase 3 | EnemyRenderer.cs needs complete rewrite to use TileLookup sprite rendering |
| Static enemy positions | JSON-loaded placements from decoder | Phase 3 | EnemyManager.LoadForScreen reads enemies.json |
| Single sword attack | Full weapon system with 8+ weapons | Phase 3 | PlayerCombat extended with weapon selection from inventory |
| No inventory tracking | Full Inventory class | Phase 3 | PlayerState extended with Inventory reference |
| Stub EnemyManager.LoadForScreen | Real enemy spawning from decoder data | Phase 3 | Load enemy type + placement per screen from enemies.json |
| Basic GameMode enum (6 modes) | Extended with Inventory mode | Phase 3 | Add GameMode.Inventory for pause screen |
| DoorStates as strings | Door state tracking with key/lock logic | Phase 3 | DungeonProgression manages door unlocking |

## Open Questions

1. **Decoder enemy placement data quality**
   - What we know: enemies.json has type IDs and spawn positions per screen. The stat values (health, damage, speed) from the decoder are NOT NES-accurate (byte alignment issues in ROM scanning).
   - What's unclear: Whether the placement data (screen assignments, X/Y positions, counts) is accurate enough to use directly, or needs curation too.
   - Recommendation: Use placements from decoder as-is (positions are simpler to extract correctly), but curate all stat values with known-correct NES data.

2. **Drop table exact sequences**
   - What we know: Groups A/B/C/D/X exist. Counter cycles 0-9. Items are: rupee(5), bomb, heart, fairy, clock. Forced drops at consecutive kill 10 (rupee/bomb) and 16 (fairy).
   - What's unclear: The exact item at each counter position for each group (the reference charts are images, not extractable text).
   - Recommendation: Use the ROM data or reference the well-known speedrunning community data tables. The system IS deterministic and can be validated by gameplay testing.

3. **Second Quest dungeon entrance overworld mappings**
   - What we know: quest2.json has different dungeon layouts. Caves.json has cave/dungeon entrance locations. The overworld map is the same but entrance locations change.
   - What's unclear: Whether caves.json has separate Quest 1 vs Quest 2 entries, or if the mapping needs to be overlaid.
   - Recommendation: Inspect caves.json structure during implementation. May need a quest-specific cave mapping layer.

4. **Bomb explosion visual**
   - What we know: 2-second fuse, expanding explosion, blast radius damage.
   - What's unclear: Exact explosion sprite frame sequence and timing.
   - Recommendation: Match visually using NES sprite reference. The mechanical timing (120 frames fuse, ~16 frame explosion) is more important than pixel-perfect explosion sprites.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.3 + FluentAssertions 8.9.0 |
| Config file | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| Quick run command | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "Category=Phase3" -x` |
| Full suite command | `dotnet test ZeldaDecoder/ZeldaDecoder.sln` |

### Phase Requirements to Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| COMBAT-02 | Sword beam fires at full HP | unit | `dotnet test --filter "FullyQualifiedName~SwordBeamTests" -x` | No - Wave 0 |
| COMBAT-03 | Boomerang stun + return path | unit | `dotnet test --filter "FullyQualifiedName~BoomerangTests" -x` | No - Wave 0 |
| COMBAT-04 | Arrow consumes rupees + damage | unit | `dotnet test --filter "FullyQualifiedName~ArrowTests" -x` | No - Wave 0 |
| COMBAT-05 | Bomb fuse + explosion + wall open | unit | `dotnet test --filter "FullyQualifiedName~BombTests" -x` | No - Wave 0 |
| COMBAT-06 | Candle screen-use limits | unit | `dotnet test --filter "FullyQualifiedName~CandleTests" -x` | No - Wave 0 |
| COMBAT-07 | Wand projectile + book fire | unit | `dotnet test --filter "FullyQualifiedName~WandTests" -x` | No - Wave 0 |
| COMBAT-08 | Utility item triggers | unit | `dotnet test --filter "FullyQualifiedName~UtilityItemTests" -x` | No - Wave 0 |
| ENEMY-01 | Overworld enemy AI patterns | unit | `dotnet test --filter "FullyQualifiedName~OverworldEnemyTests" -x` | No - Wave 0 |
| ENEMY-02 | Dungeon enemy AI patterns | unit | `dotnet test --filter "FullyQualifiedName~DungeonEnemyTests" -x` | No - Wave 0 |
| ENEMY-03 | Boss attack patterns + vulnerabilities | unit | `dotnet test --filter "FullyQualifiedName~BossTests" -x` | No - Wave 0 |
| ENEMY-04 | Enemy HP/damage match NES tables | unit | `dotnet test --filter "FullyQualifiedName~EnemyStatsTests" -x` | No - Wave 0 |
| ENEMY-05 | Drop counter deterministic cycle | unit | `dotnet test --filter "FullyQualifiedName~DropCounterTests" -x` | No - Wave 0 |
| PROG-01 | Dungeon accessibility + item gates | unit | `dotnet test --filter "FullyQualifiedName~DungeonProgressionTests" -x` | No - Wave 0 |
| PROG-02 | Triforce collection tracking | unit | `dotnet test --filter "FullyQualifiedName~TriforceTests" -x` | No - Wave 0 |
| PROG-03 | Item gate checks (raft, ladder, etc.) | unit | `dotnet test --filter "FullyQualifiedName~ItemGateTests" -x` | No - Wave 0 |
| PROG-04 | Second Quest data loading | unit | `dotnet test --filter "FullyQualifiedName~SecondQuestTests" -x` | No - Wave 0 |
| PROG-05 | Death/continue HP reset + inventory preserve | unit | `dotnet test --filter "FullyQualifiedName~GameOverTests" -x` | No - Wave 0 |
| INPUT-02 | Inventory screen transition + cursor | unit | `dotnet test --filter "FullyQualifiedName~InventoryScreenTests" -x` | No - Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "Category!=Integration" -x`
- **Per wave merge:** `dotnet test ZeldaDecoder/ZeldaDecoder.sln`
- **Phase gate:** Full suite green before verify-work

### Wave 0 Gaps
- [ ] `ZeldaGame.Tests/Game/Weapons/SwordBeamTests.cs` -- covers COMBAT-02
- [ ] `ZeldaGame.Tests/Game/Weapons/BoomerangTests.cs` -- covers COMBAT-03
- [ ] `ZeldaGame.Tests/Game/Weapons/ArrowTests.cs` -- covers COMBAT-04
- [ ] `ZeldaGame.Tests/Game/Weapons/BombTests.cs` -- covers COMBAT-05
- [ ] `ZeldaGame.Tests/Game/Weapons/CandleTests.cs` -- covers COMBAT-06
- [ ] `ZeldaGame.Tests/Game/Weapons/WandTests.cs` -- covers COMBAT-07
- [ ] `ZeldaGame.Tests/Game/Enemies/DropCounterTests.cs` -- covers ENEMY-05
- [ ] `ZeldaGame.Tests/Game/Enemies/EnemyStatsTests.cs` -- covers ENEMY-04
- [ ] `ZeldaGame.Tests/Game/Enemies/EnemyAITests.cs` -- covers ENEMY-01, ENEMY-02
- [ ] `ZeldaGame.Tests/Game/Enemies/BossTests.cs` -- covers ENEMY-03
- [ ] `ZeldaGame.Tests/Game/World/DungeonProgressionTests.cs` -- covers PROG-01, PROG-02, PROG-03
- [ ] `ZeldaGame.Tests/Game/World/SecondQuestTests.cs` -- covers PROG-04
- [ ] `ZeldaGame.Tests/Game/World/GameOverTests.cs` -- covers PROG-05
- [ ] `ZeldaGame.Tests/Game/HUD/InventoryScreenTests.cs` -- covers INPUT-02

## Sources

### Primary (HIGH confidence)
- [Red Candle Technical Information](https://redcandle.us/Legend_of_Zelda/Technical_Information) - Object system architecture, RAM addresses, movement mechanics, weapon immunity flags, forced drop system details, subgrid mechanics
- [Red Candle Bosses](https://redcandle.us/Legend_of_Zelda/Bosses) - Detailed boss HP, attack patterns, vulnerabilities, hitbox details, Ganon figure-8 movement
- [RPGClassics Zelda 1 Enemies](https://tartarus.rpgclassics.com/zelda1/1stquest/enemies.shtml) - Complete enemy HP table (wooden/white/magic sword hits), movement descriptions, special mechanics

### Secondary (MEDIUM confidence)
- [ZeldaSpeedRuns Item Drops Chart](https://www.zeldaspeedruns.com/loz/generalknowledge/item-drops-chart) - Drop counter cycling, group assignments, forced drop mechanics
- [ZeldaSpeedRuns Forced Item Drops](https://www.zeldaspeedruns.com/loz/tech/forced-item-drops) - 10-kill and 16-kill forced drop details, bomb flag behavior
- [SDA Knowledge Base](https://kb.speeddemosarchive.com/The_Legend_of_Zelda) - Consecutive kill counter, forced fairy/bomb drops
- [Zelda Dungeon Second Quest](https://www.zeldadungeon.net/the-legend-of-zelda-second-quest-walkthrough/) - Second Quest dungeon locations, item changes, enemy upgrades
- [StrategyWiki Bosses](https://strategywiki.org/wiki/The_Legend_of_Zelda/Bosses) - Boss fight strategies and mechanics reference

### Tertiary (LOW confidence)
- Decoder output enemies.json stat values - Byte alignment likely incorrect for health/damage/speed; use curated values instead
- [Zelda Fandom Subscreen](https://zelda.fandom.com/wiki/Subscreen) - Inventory screen layout description (general, not NES-specific technical)

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - No new dependencies, fully established from Phase 2
- Architecture: HIGH - Per-type AI classes is standard pattern, matches user decision, follows existing code patterns
- Enemy mechanics: HIGH - Red Candle and speedrunning community sources are authoritative with ROM-level analysis
- Boss mechanics: HIGH - Red Candle boss data includes RAM-level analysis of HP, hitboxes, and patterns
- Drop system: MEDIUM - Overall system well-documented, exact per-group table values only available as images
- Weapon mechanics: MEDIUM - General behavior well-known, some specific frame timings need validation during implementation
- Inventory screen: MEDIUM - Layout and behavior described, exact scroll timing and cursor behavior need tuning
- Decoder data quality: LOW - Enemy stats from decoder are demonstrably wrong; placements likely usable but need validation

**Research date:** 2026-03-26
**Valid until:** 2026-04-26 (stable domain -- NES game mechanics don't change)
