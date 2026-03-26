# Roadmap: Zelda NES Port

## Overview

This roadmap delivers a pixel-perfect Legend of Zelda recreation in Blazor WebAssembly, starting with a ROM decoder that extracts all game data, then building up from a rendering foundation to a fully playable game with all enemies, dungeons, items, and audio. Each phase produces a verifiable, standalone artifact: Phase 1 outputs inspectable JSON and PNGs, Phase 2 produces a navigable overworld, Phase 3 delivers the complete game, and Phase 4 adds audio and persistence to finish the experience.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

- [x] **Phase 1: ROM Decoder** - Extract all game data from zelda.nes into structured JSON and PNG sprite sheets
- [x] **Phase 2: Rendering Engine and Core Gameplay** - Pixel-perfect 60fps rendering with player movement, collision, screen transitions, and basic sword combat (completed 2026-03-25)
- [x] **Phase 3: Complete Game Content** - All enemies, bosses, weapons, items, dungeons, progression, and Second Quest (completed 2026-03-26)
- [x] **Phase 4: Audio, Save, and Polish** - Music, sound effects, save/continue, title screen, and file select (completed 2026-03-26)

## Phase Details

### Phase 1: ROM Decoder
**Goal**: A working CLI tool that reads zelda.nes and outputs complete, accurate game data as structured JSON and PNG sprite sheets consumable by any platform target
**Depends on**: Nothing (first phase)
**Requirements**: DECODE-01, DECODE-02, DECODE-03, DECODE-04, DECODE-05, DECODE-06, DECODE-07, DECODE-08, DECODE-09, DECODE-10
**Success Criteria** (what must be TRUE):
  1. Running the decoder CLI against zelda.nes produces output files without errors
  2. Exported PNG sprite sheets display recognizable Zelda tiles and sprites with correct NES palette colors
  3. Overworld JSON contains all 128 screen layouts that match the original game map when visualized
  4. Dungeon JSON contains room layouts for all 9 dungeons across both quests
  5. Enemy, item, and audio data JSON files are present and contain structured, non-empty data
**Plans**: 3 plans

Plans:
- [x] 01-01: ROM decoder foundation (RomReader, TileDecoder, PaletteExtractor)
- [x] 01-02: Sprite sheets, overworld decoder, dungeon decoder
- [x] 01-03: Enemies, items, audio, CLI all command, manifest generation

### Phase 2: Rendering Engine and Core Gameplay
**Goal**: A playable Blazor WebAssembly application where the player can navigate the full overworld and dungeons at 60fps with basic sword combat
**Depends on**: Phase 1
**Requirements**: RENDER-01, RENDER-02, RENDER-03, RENDER-04, RENDER-05, RENDER-06, RENDER-07, PLAYER-01, PLAYER-02, PLAYER-03, PLAYER-04, COMBAT-01, INPUT-01
**Success Criteria** (what must be TRUE):
  1. Game renders the overworld at 256x240 resolution with stable 60fps frame rate in a browser
  2. Player can move in four directions with grid-aligned movement and cannot walk through walls or obstacles
  3. Screen-scroll transitions animate correctly when the player walks to the edge of a screen
  4. Player can enter caves and dungeons, and dungeon rooms render with correct layouts and door states
  5. Player can swing the sword in four directions and take damage from enemies with knockback and invincibility frames
**Plans**: 5 plans

Plans:
- [x] 02-01-PLAN.md — Blazor WASM project foundation: pixel buffer, game loop, JS interop, input system
- [x] 02-02-PLAN.md — Data loading pipeline, overworld rendering, HUD, and collision maps
- [x] 02-03-PLAN.md — Player movement with NES-faithful grid alignment and collision detection
- [x] 02-04-PLAN.md — Screen transitions, dungeon rendering, and cave/dungeon entry
- [x] 02-05-PLAN.md — Sword combat system and enemy contact damage with knockback

### Phase 3: Complete Game Content
**Goal**: The full Legend of Zelda game is playable from start to finish, including all enemies, bosses, weapons, items, dungeons, progression gates, and Second Quest
**Depends on**: Phase 2
**Requirements**: COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-05, COMBAT-06, COMBAT-07, COMBAT-08, ENEMY-01, ENEMY-02, ENEMY-03, ENEMY-04, ENEMY-05, PROG-01, PROG-02, PROG-03, PROG-04, PROG-05, INPUT-02
**Success Criteria** (what must be TRUE):
  1. All weapons and items function correctly (sword beam, boomerang, bow, bombs, candle, wand, raft, ladder, etc.)
  2. All overworld and dungeon enemy types move and attack with NES-faithful behavior patterns
  3. All 9 dungeon bosses are defeatable with their correct vulnerabilities and attack patterns
  4. A player can complete the game from start to finish, collecting all 8 triforce pieces and defeating Ganon
  5. Second Quest is accessible after completion with different dungeon layouts and enemy placements
**Plans**: 6 plans

Plans:
- [x] 03-01-PLAN.md — Weapon/item system: all 6 weapon projectiles, inventory tracking, B-button integration
- [x] 03-02-PLAN.md — Enemy base system, overworld enemy AI (9 types), stats tables, drop counter
- [x] 03-03-PLAN.md — Dungeon enemy AI (15 types): Darknuts, Wizzrobes, splitting enemies, segmented worms
- [ ] 03-04-PLAN.md — All 9 dungeon bosses with unique mechanics and vulnerabilities
- [x] 03-05-PLAN.md — Inventory/pause screen and game over/continue system
- [ ] 03-06-PLAN.md — Dungeon progression, item gates, Second Quest, caves/shops

### Phase 4: Audio, Save, and Polish
**Goal**: The game has music, sound effects, persistent save state, and a complete title/file-select flow, making it a finished product
**Depends on**: Phase 3
**Requirements**: AUDIO-01, AUDIO-02, AUDIO-03, INPUT-03, INPUT-04
**Success Criteria** (what must be TRUE):
  1. Overworld, dungeon, and title screen music plays during gameplay with recognizable NES audio character
  2. Sound effects play for sword swings, damage, item pickups, menu navigation, and other game events
  3. Title screen and file select screen are functional, allowing the player to start or continue a game
  4. Game progress persists across browser sessions via save/continue
**Plans**: 3 plans

Plans:
- [ ] 04-01-PLAN.md — NES APU audio engine: Web Audio bridge, MusicEngine, SfxEngine, hardcoded tracks and effects
- [ ] 04-02-PLAN.md — Save/load persistence and title screen/file select/name entry flow
- [ ] 04-03-PLAN.md — Audio-gameplay integration: SFX triggers, music switching, save timing, mute/volume

## Progress

**Execution Order:**
Phases execute in numeric order: 1 -> 2 -> 3 -> 4

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. ROM Decoder | 3/3 | Complete    | 2026-03-25 |
| 2. Rendering Engine and Core Gameplay | 5/5 | Complete    | 2026-03-25 |
| 3. Complete Game Content | 5/6 | Complete    | 2026-03-26 |
| 4. Audio, Save, and Polish | 3/3 | Complete   | 2026-03-26 |
