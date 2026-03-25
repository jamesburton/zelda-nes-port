# Feature Landscape

**Domain:** NES ROM Decoder + Blazor WebAssembly Game Recreation
**Researched:** 2026-03-25

## Table Stakes

Features users expect. Missing = product feels incomplete.

### ROM Decoder

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| iNES header parsing | Foundation -- everything else depends on this | Low | 16-byte header: magic bytes, PRG/CHR counts, mapper flags, mirroring |
| PRG ROM bank extraction | Game code and data lives in 8x16KB banks | Low | Sequential read after header, no compression |
| Tile/sprite decoding | Visual assets are the most tangible decoder output | Medium | Zelda uses CHR-RAM, tiles stored in PRG banks. 2bpp NES format (8x8 tiles, 16 bytes each) |
| NES palette application | Tiles are meaningless without correct colors | Medium | NES has 64 system colors. Zelda uses palette tables at known ROM offsets. Multiple palettes per context. |
| PNG sprite sheet export | Consumable visual output | Medium | Composite decoded tiles into organized sheets with correct palettes |
| Overworld map extraction | 128 screens define the game world | High | Column-based compression. 150 column definitions, screens reference columns. Offsets at $15418-$15F9B |
| Dungeon room extraction | 9 dungeons with unique layouts | High | 42 room layout templates at $160DE-$162D5. Both quests use different screen tables ($18700-$192FF) |
| Enemy data extraction | Enemy placement per screen | Medium | Monster type tables at $18800+. Placement data in screen data tables at $18400+ |
| Item/shop data extraction | Items, prices, cave contents | Medium | Store data at $18600-$1867F. Item codes scattered across banks |
| JSON data output | Machine-readable game data for any consumer | Low | System.Text.Json source-generated serialization of all extracted structures |

### Blazor Game Engine

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| 256x240 pixel-perfect rendering | NES-accurate display is the core promise | Medium | Frame buffer compositing in C#, single putImageData call per frame |
| 60fps game loop | NES ran at ~60fps (NTSC). Anything less feels wrong | Medium | requestAnimationFrame driving C# game loop via interop |
| Player movement (4-directional) | Core gameplay | Medium | Grid-aligned movement with sub-pixel positioning for smooth feel |
| Collision detection | Walls, enemies, items all need collision | High | Tile-based collision map + sprite-vs-sprite hitbox checking |
| Screen scrolling transitions | Iconic Zelda screen-to-screen scroll | Medium | Smooth scroll between adjacent screens matching NES timing (~32 frames) |
| Sword attack (basic) | Primary weapon, first thing players try | Medium | 4-directional swing, hitbox generation, enemy damage |
| Overworld rendering | 128-screen world map | Medium | Load screen data from decoded JSON, render tile layers |
| Dungeon rendering | 9 dungeons with different tilesets | Medium | Room-based layout, door states, pushable blocks |
| Keyboard input | Browser game needs keyboard controls | Low | Arrow keys + action buttons. No gamepad needed for MVP |
| HUD (hearts, rupees, items) | Players need status information | Low | Fixed top section rendering, separate from game area |

## Differentiators

Features that set product apart. Not expected from a basic port, but valued.

| Feature | Value Proposition | Complexity | Notes |
|---------|-------------------|------------|-------|
| All enemy AI faithful to NES | Most ports approximate. Faithful AI is rare | Very High | Each enemy type has unique movement/attack patterns. Dozens of enemy types |
| All 9 boss encounters | Bosses are the memorable moments | Very High | Each boss has unique attack patterns, vulnerabilities, and phases |
| Second Quest | Full game content -- most ports skip this | Medium | Different dungeon layouts, item locations. Data already in ROM ($18D00-$192FF) |
| Audio playback (music + SFX) | Transforms experience from visual demo to game | High | NES APU synthesis: 2 pulse, 1 triangle, 1 noise channel. Music data at $D60+ |
| Save/continue system | Original had battery saves. Browser needs equivalent | Medium | localStorage or IndexedDB for save state persistence |
| Item gating / progression | Makes it a real game, not a tech demo | High | Raft, ladder, power bracelet, stepladder gate specific screens/passages |
| All items and weapons functional | Boomerang, bow, bombs, candle, etc. | High | Each item has unique mechanics, interactions, and edge cases |
| Accurate NES physics/timing | Frame-perfect accuracy to original | Very High | Knockback distances, invincibility frames, damage tables, movement speeds |
| ROM file drag-and-drop loading | User supplies their own ROM -- no distribution issues | Low | File API reads ROM, decoder runs in browser or pre-processed data loaded |

## Anti-Features

Features to explicitly NOT build.

| Anti-Feature | Why Avoid | What to Do Instead |
|--------------|-----------|-------------------|
| Full NES emulation | This is a recreation, not an emulator. Emulating CPU/PPU/APU is a different (harder) project | Decode ROM data statically, recreate game logic in C# |
| Widescreen / HD rendering | Breaks pixel-perfect promise. This is milestone 2/3 territory | Render at 256x240, scale with CSS. Keep rendering pipeline resolution-independent for future |
| Touch controls | Out of scope per PROJECT.md | Keyboard only. Touch is a future mobile milestone |
| Multiplayer | Not in original game, not in any milestone | Single player only |
| ROM distribution | Legal minefield | User supplies their own zelda.nes file |
| Gamepad support (MVP) | Adds complexity for small user segment | Keyboard first. Gamepad API is a low-effort add-on later |
| Map editor / modding tools | Scope creep. Build the game first | Decoder outputs JSON that could theoretically support this later |
| Speed running features (timer, splits) | Not part of faithful recreation | Could be added post-completion as enhancement |

## Feature Dependencies

```
iNES Header Parsing
  -> PRG Bank Extraction
    -> Tile Decoding + Palette Application
      -> PNG Export (decoder output)
      -> Overworld Map Extraction -> Overworld Rendering
      -> Dungeon Room Extraction -> Dungeon Rendering
    -> Enemy Data Extraction -> Enemy AI + Rendering
    -> Item Data Extraction -> Item System + HUD
    -> Audio Data Extraction -> Audio Playback

Canvas Setup + Game Loop
  -> Pixel Buffer Rendering
    -> Tile Rendering
      -> Overworld Rendering
      -> Dungeon Rendering
    -> Sprite Rendering
      -> Player Character
      -> Enemies
      -> Items/Projectiles

Player Movement + Collision
  -> Sword Attack
    -> All Weapons
  -> Screen Transitions
    -> Dungeon Navigation (doors, keys, maps)
  -> Item Pickup
    -> Inventory System
    -> Item Gating / Progression

Enemy AI
  -> Boss Encounters (specialized AI)
  -> Damage System (hearts, knockback)
  -> Game Over / Continue
```

## MVP Recommendation

**Phase 1 -- Decoder Foundation:**
1. iNES parsing + bank extraction
2. Tile decoding with palette application
3. PNG sprite sheet export
4. Overworld map data extraction to JSON

**Phase 2 -- Minimal Playable Game:**
1. Canvas rendering with pixel buffer pattern
2. 60fps game loop
3. Overworld rendering (load from decoded data)
4. Player movement + collision
5. Screen transitions
6. Sword attack (basic combat)

**Phase 3 -- Complete Game:**
1. All items and weapons
2. All enemy types with AI
3. All 9 dungeons
4. All boss encounters
5. Progression system (triforce, item gates)
6. HUD and inventory

**Phase 4 -- Polish:**
1. Audio (music + SFX)
2. Second Quest
3. Save/continue
4. Title screen and menus

**Defer:** Audio is deferred because it's complex (APU synthesis) and the game is fully playable without it. Second Quest is deferred because it reuses the same engine with different data -- low effort once the engine is complete.

## Sources

- [Computer Archaeology - Zelda](https://www.computerarcheology.com/NES/Zelda/) - ROM structure and data organization
- [Data Crystal - Zelda ROM Map](https://datacrystal.tcrf.net/wiki/The_Legend_of_Zelda/ROM_map) - Specific offset tables
- [Data Crystal - Zelda Main](https://datacrystal.tcrf.net/wiki/The_Legend_of_Zelda) - Technical specifications
- [NESdev Wiki - iNES](https://www.nesdev.org/wiki/INES) - ROM format specification
- [PacManBlazor](https://github.com/SteveDunn/PacManBlazor) - Proven Blazor game architecture reference
- [Invent with Python - Zelda Map Data](https://inventwithpython.com/blog/2012/12/10/8-bit-nes-legend-of-zelda-map-data/) - Map data analysis
