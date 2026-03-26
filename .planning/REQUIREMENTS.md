# Requirements: Zelda NES Port

**Defined:** 2025-03-25
**Core Value:** Pixel-perfect faithful recreation of the complete original Legend of Zelda, playable in a browser via Blazor

## v1 Requirements

Requirements for initial release. Each maps to roadmap phases.

### ROM Decoder

- [x] **DECODE-01**: Decoder parses iNES header and extracts PRG ROM banks correctly (8x16KB, MMC1 mapper)
- [x] **DECODE-02**: Decoder extracts all tile/sprite graphics from PRG-ROM banks (CHR-RAM format, 2bpp 8x8 tiles)
- [x] **DECODE-03**: Decoder applies correct NES palettes to extracted tiles (system palette + context-specific palette tables)
- [x] **DECODE-04**: Decoder exports organized PNG sprite sheets with correct palette colors
- [x] **DECODE-05**: Decoder extracts all 128 overworld screen layouts (column-based compression decoded)
- [x] **DECODE-06**: Decoder extracts all dungeon room layouts for both quests (42 room templates, quest-specific screen tables)
- [x] **DECODE-07**: Decoder extracts enemy placement data per screen (monster type tables + placement data)
- [x] **DECODE-08**: Decoder extracts item, shop, and cave data (store data, item codes, cave contents)
- [x] **DECODE-09**: Decoder extracts audio/music sequence data from ROM
- [x] **DECODE-10**: Decoder outputs all extracted data as structured JSON consumable by any platform target

### Rendering Engine

- [x] **RENDER-01**: Game renders at NES-native 256x240 resolution with pixel-perfect tile accuracy
- [x] **RENDER-02**: Game loop runs at stable 60fps using requestAnimationFrame driving C# game loop
- [x] **RENDER-03**: Rendering uses pixel buffer pattern (full frame composited in C#, single putImageData per frame)
- [x] **RENDER-04**: Overworld renders all 128 screens from decoded JSON data with correct tilesets
- [x] **RENDER-05**: Dungeons render with correct room layouts, tilesets, and door states
- [x] **RENDER-06**: HUD renders correctly as fixed top section (hearts, rupees, keys, current item, minimap)
- [x] **RENDER-07**: Screen scroll transitions match NES timing (~32 frames) for overworld movement

### Player & Movement

- [x] **PLAYER-01**: Player moves in 4 directions with NES-accurate speed and grid alignment
- [x] **PLAYER-02**: Tile-based collision detection prevents movement through walls and obstacles
- [x] **PLAYER-03**: Player can enter caves, dungeons, and staircases via correct trigger tiles
- [x] **PLAYER-04**: Player takes damage from enemies with correct knockback distance and invincibility frames

### Combat & Weapons

- [x] **COMBAT-01**: Sword attack works in 4 directions with correct hitbox and damage
- [x] **COMBAT-02**: Sword beam fires at full health matching NES range and speed
- [x] **COMBAT-03**: Boomerang stuns enemies and retrieves items with correct flight path
- [x] **COMBAT-04**: Bow fires arrows consuming rupees with correct damage
- [x] **COMBAT-05**: Bombs can be placed and explode with correct blast radius and timing
- [x] **COMBAT-06**: Candle shoots fire in correct direction with screen-based use limits
- [x] **COMBAT-07**: Magic wand fires projectiles with correct behavior
- [x] **COMBAT-08**: All other items functional (raft, ladder, stepladder, power bracelet, recorder, etc.)

### Enemies & Bosses

- [x] **ENEMY-01**: All overworld enemy types implemented with NES-faithful AI and movement patterns
- [x] **ENEMY-02**: All dungeon enemy types implemented with NES-faithful AI and movement patterns
- [x] **ENEMY-03**: All 9 dungeon bosses implemented with correct attack patterns and vulnerabilities
- [x] **ENEMY-04**: Enemy damage values and health match original NES data tables
- [x] **ENEMY-05**: Enemy drop system matches NES deterministic drop counter

### Progression

- [x] **PROG-01**: All 9 dungeons accessible in correct order with item-gated progression
- [x] **PROG-02**: Triforce piece collection tracked, game completion triggers Second Quest
- [x] **PROG-03**: Item gates function correctly (raft passages, ladder gaps, power bracelet rocks, etc.)
- [x] **PROG-04**: Second Quest accessible with different dungeon layouts, item locations, and enemy placement
- [x] **PROG-05**: Game over and continue system works with correct death/respawn behavior

### Audio

- [x] **AUDIO-01**: Overworld, dungeon, and title screen music plays from extracted sequence data
- [x] **AUDIO-02**: Sound effects play for sword, damage, item pickup, menu, and other game events
- [x] **AUDIO-03**: Audio synthesis matches NES APU characteristics (2 pulse + triangle + noise channels)

### Input & UI

- [x] **INPUT-01**: Keyboard controls mapped to NES controller (arrows + two action buttons + start + select)
- [x] **INPUT-02**: Inventory/pause screen accessible and functional for item selection
- [x] **INPUT-03**: Title screen and file select screen functional
- [x] **INPUT-04**: Save/continue persists game state to browser storage (localStorage or IndexedDB)

## v2 Requirements

Deferred to "Faithful Feel" milestone.

- **MODERN-01**: Smoothed controls with analog input support
- **MODERN-02**: Widescreen rendering option
- **MODERN-03**: Gamepad support via Gamepad API
- **MODERN-04**: Touch controls for mobile browsers

## Out of Scope

| Feature | Reason |
|---------|--------|
| Full NES emulation | This is a recreation, not an emulator |
| Widescreen / HD rendering | Breaks pixel-perfect promise; deferred to milestone 2 |
| Touch controls | Web browser keyboard only for v1 |
| Multiplayer | Not in original game |
| ROM distribution | Legal — user supplies their own ROM |
| Gamepad support | Keyboard sufficient for v1; low-effort add-on later |
| Map editor / modding tools | Scope creep; decoder JSON enables this later |
| Speed running features | Not part of faithful recreation |

## Traceability

Which phases cover which requirements. Updated during roadmap creation.

| Requirement | Phase | Status |
|-------------|-------|--------|
| DECODE-01 | Phase 1 | Complete |
| DECODE-02 | Phase 1 | Complete |
| DECODE-03 | Phase 1 | Complete |
| DECODE-04 | Phase 1 | Complete |
| DECODE-05 | Phase 1 | Complete |
| DECODE-06 | Phase 1 | Complete |
| DECODE-07 | Phase 1 | Complete |
| DECODE-08 | Phase 1 | Complete |
| DECODE-09 | Phase 1 | Complete |
| DECODE-10 | Phase 1 | Complete |
| RENDER-01 | Phase 2 | Complete |
| RENDER-02 | Phase 2 | Complete |
| RENDER-03 | Phase 2 | Complete |
| RENDER-04 | Phase 2 | Complete |
| RENDER-05 | Phase 2 | Complete |
| RENDER-06 | Phase 2 | Complete |
| RENDER-07 | Phase 2 | Complete |
| PLAYER-01 | Phase 2 | Complete |
| PLAYER-02 | Phase 2 | Complete |
| PLAYER-03 | Phase 2 | Complete |
| PLAYER-04 | Phase 2 | Complete |
| COMBAT-01 | Phase 2 | Complete |
| INPUT-01 | Phase 2 | Complete |
| COMBAT-02 | Phase 3 | Complete |
| COMBAT-03 | Phase 3 | Complete |
| COMBAT-04 | Phase 3 | Complete |
| COMBAT-05 | Phase 3 | Complete |
| COMBAT-06 | Phase 3 | Complete |
| COMBAT-07 | Phase 3 | Complete |
| COMBAT-08 | Phase 3 | Complete |
| ENEMY-01 | Phase 3 | Complete |
| ENEMY-02 | Phase 3 | Complete |
| ENEMY-03 | Phase 3 | Complete |
| ENEMY-04 | Phase 3 | Complete |
| ENEMY-05 | Phase 3 | Complete |
| PROG-01 | Phase 3 | Complete |
| PROG-02 | Phase 3 | Complete |
| PROG-03 | Phase 3 | Complete |
| PROG-04 | Phase 3 | Complete |
| PROG-05 | Phase 3 | Complete |
| INPUT-02 | Phase 3 | Complete |
| AUDIO-01 | Phase 4 | Complete |
| AUDIO-02 | Phase 4 | Complete |
| AUDIO-03 | Phase 4 | Complete |
| INPUT-03 | Phase 4 | Complete |
| INPUT-04 | Phase 4 | Complete |

**Coverage:**
- v1 requirements: 46 total
- Mapped to phases: 46
- Unmapped: 0

---
*Requirements defined: 2025-03-25*
*Last updated: 2026-03-25 after roadmap creation*
