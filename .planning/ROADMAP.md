# Roadmap: Zelda NES Port

## Overview

This roadmap delivers a pixel-perfect Legend of Zelda recreation in Blazor WebAssembly. Phases 1-4 built the initial codebase — ROM decoder, rendering engine, game content code, and audio/save infrastructure. However, playability assessment on 2026-03-26 revealed that most game features have code but are not verified working or properly wired together. Phases 5-8 address these gaps systematically: fix graphics and rendering first, then make the game navigable and playable, then wire up all combat and enemies, and finally verify progression/audio/polish end-to-end.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

- [x] **Phase 1: ROM Decoder** - Extract all game data from zelda.nes into structured JSON and PNG sprite sheets
- [~] **Phase 2: Rendering Engine and Core Gameplay** - Code written but graphics broken, Link is placeholder, dungeons render wrong *(needs rework in Phase 5)*
- [~] **Phase 3: Complete Game Content** - AI classes exist but enemy spawning unwired, weapons/bosses unverified *(needs rework in Phases 6-7)*
- [~] **Phase 4: Audio, Save, and Polish** - Infrastructure exists but unverified end-to-end *(needs verification in Phase 8)*
- [x] **Phase 5: Graphics and Rendering Fix-up** - Fix all visual rendering: Link sprite, overworld tiles, dungeon rooms, HUD, transitions (completed 2026-03-26)
- [ ] **Phase 6: Playable Overworld and Dungeons** - Player movement, collision, enemy spawning, screen transitions, cave/dungeon entry all working
- [ ] **Phase 7: Combat, Weapons, and Bosses** - All weapons functional, all enemy/boss encounters working, inventory screen
- [ ] **Phase 8: Progression, Audio, Save, and End-to-End** - Full game completable start to finish with audio, save, Second Quest

## Phase Details

### Phase 1: ROM Decoder
**Goal**: A working CLI tool that reads zelda.nes and outputs complete, accurate game data as structured JSON and PNG sprite sheets consumable by any platform target
**Depends on**: Nothing (first phase)
**Requirements**: DECODE-01, DECODE-02, DECODE-03, DECODE-04, DECODE-05, DECODE-06, DECODE-07, DECODE-08, DECODE-09, DECODE-10
**Status**: Complete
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

### Phase 2: Rendering Engine and Core Gameplay (INITIAL — needs rework)
**Goal**: A playable Blazor WebAssembly application where the player can navigate the full overworld and dungeons at 60fps with basic sword combat
**Depends on**: Phase 1
**Requirements**: RENDER-01 through RENDER-07, PLAYER-01 through PLAYER-04, COMBAT-01, INPUT-01
**Status**: Code written but NOT verified playable. Known issues: Link renders as green rectangle, dungeon rooms render single repeated tile, collision map has failing test.
**Plans**: 5 plans (code written, not verified)

Plans:
- [x] 02-01-PLAN.md — Blazor WASM project foundation: pixel buffer, game loop, JS interop, input system
- [x] 02-02-PLAN.md — Data loading pipeline, overworld rendering, HUD, and collision maps
- [x] 02-03-PLAN.md — Player movement with NES-faithful grid alignment and collision detection
- [x] 02-04-PLAN.md — Screen transitions, dungeon rendering, and cave/dungeon entry
- [x] 02-05-PLAN.md — Sword combat system and enemy contact damage with knockback

### Phase 3: Complete Game Content (INITIAL — needs rework)
**Goal**: The full Legend of Zelda game is playable from start to finish
**Depends on**: Phase 2
**Requirements**: COMBAT-02 through COMBAT-08, ENEMY-01 through ENEMY-05, PROG-01 through PROG-05, INPUT-02
**Status**: AI classes and weapon code exist but spawn wiring incomplete, no verified playable encounters.
**Plans**: 6 plans (code written, not verified)

Plans:
- [x] 03-01-PLAN.md — Weapon/item system
- [x] 03-02-PLAN.md — Enemy base system, overworld enemy AI
- [x] 03-03-PLAN.md — Dungeon enemy AI
- [ ] 03-04-PLAN.md — All 9 dungeon bosses
- [x] 03-05-PLAN.md — Inventory/pause screen and game over/continue
- [ ] 03-06-PLAN.md — Dungeon progression, item gates, Second Quest, caves/shops

### Phase 4: Audio, Save, and Polish (INITIAL — needs verification)
**Goal**: Music, sound effects, persistent save state, and complete title/file-select flow
**Depends on**: Phase 3
**Requirements**: AUDIO-01, AUDIO-02, AUDIO-03, INPUT-03, INPUT-04
**Status**: Infrastructure code exists (Web Audio, SaveManager, title screen) but unverified end-to-end.
**Plans**: 3 plans (code written, not verified)

Plans:
- [ ] 04-01-PLAN.md — NES APU audio engine
- [ ] 04-02-PLAN.md — Save/load persistence and title screen
- [ ] 04-03-PLAN.md — Audio-gameplay integration

---

### Phase 5: Graphics and Rendering Fix-up
**Goal**: All visual rendering is correct — Link shows proper sprites, overworld tiles look right, dungeon rooms render per-cell layouts, HUD is accurate, transitions work
**Depends on**: Phase 1 (decoder output)
**Requirements**: RENDER-01, RENDER-04, RENDER-05, RENDER-06, RENDER-07, PLAYER-01, INPUT-01
**Success Criteria** (what must be TRUE):
  1. Link renders with correct sprite graphics (not placeholder rectangle) in all 4 directions and animation frames
  2. Overworld screens render with correct metatile-to-tile mapping and NES-accurate palette colors
  3. Dungeon rooms render with per-cell metatile layouts (not single repeated tile)
  4. HUD displays correctly with hearts, rupees, keys, minimap, and equipped item
  5. Screen scroll transitions animate smoothly without visual glitches
**Plans**: 2 plans

Plans:
- [x] 05-01-PLAN.md — Data pipeline fix: decoder metatile grid export, sprite tile loading, palette context tracking
- [x] 05-02-PLAN.md — Rendering fixes: scene-aware dispatch, Link sprites, per-cell dungeon rooms, HUD live data

### Phase 6: Playable Overworld and Dungeons
**Goal**: Player can navigate the full overworld and all 9 dungeons — movement, collision, screen transitions, cave/dungeon entry, and enemies appearing on screen
**Depends on**: Phase 5
**Requirements**: PLAYER-02, PLAYER-03, PLAYER-04, COMBAT-01, ENEMY-01, ENEMY-02, ENEMY-04, ENEMY-05
**Success Criteria** (what must be TRUE):
  1. Player movement works with correct collision detection (fix failing test, verify wall/obstacle blocking)
  2. Player can walk between overworld screens with working transitions in all 4 directions
  3. Player can enter caves, dungeons, and staircases from the overworld
  4. Enemies spawn on overworld screens using decoded placement data
  5. Enemies spawn in dungeon rooms with correct types and counts
**Plans**: 3 plans

Plans:
- [ ] 06-01-PLAN.md — Fix collision system (MetatileData mapping, 8x8 hitbox) and wire cave/dungeon entry to decoded data
- [ ] 06-02-PLAN.md — Wire enemy spawning into game loop and fix enemy sprite rendering
- [ ] 06-03-PLAN.md — Dungeon room-to-room transitions, combat integration verification, visual checkpoint

### Phase 7: Combat, Weapons, and Bosses
**Goal**: All combat is functional — sword, all secondary weapons, all enemy encounters, all 9 bosses defeatable, inventory screen working
**Depends on**: Phase 6
**Requirements**: COMBAT-02 through COMBAT-08, ENEMY-03, INPUT-02
**Success Criteria** (what must be TRUE):
  1. Sword attack hits enemies with correct damage, sword beam fires at full health
  2. All secondary weapons work (boomerang, bow, bombs, candle, wand) with correct NES behavior
  3. All 9 dungeon bosses are encounter-able and defeatable with their correct vulnerabilities
  4. Inventory/pause screen opens and allows item selection
  5. All utility items work (raft, ladder, recorder, power bracelet, etc.)
**Plans**: TBD (to be created via /gsd:plan-phase 7)

### Phase 8: Progression, Audio, Save, and End-to-End
**Goal**: Complete game — playable start to finish with progression gates, audio, save system, Second Quest
**Depends on**: Phase 7
**Requirements**: PROG-01 through PROG-05, AUDIO-01 through AUDIO-03, INPUT-03, INPUT-04
**Success Criteria** (what must be TRUE):
  1. All 9 dungeons accessible with correct item-gated progression order
  2. Game completable: collect 8 triforce pieces, defeat Ganon, rescue Zelda
  3. Second Quest accessible after completion with different layouts
  4. Music and sound effects play correctly during gameplay
  5. Game progress saves and loads correctly across browser sessions
**Plans**: TBD (to be created via /gsd:plan-phase 8)

## Progress

**Execution Order:**
Phases execute in numeric order: 1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. ROM Decoder | 3/3 | Complete | 2026-03-25 |
| 2. Rendering Engine (initial) | 5/5 | Code written, unverified | 2026-03-25 |
| 3. Game Content (initial) | 4/6 | Code written, unverified | 2026-03-26 |
| 4. Audio/Save (initial) | 3/3 | Code written, unverified | 2026-03-26 |
| 5. Graphics Fix-up | 2/2 | Complete   | 2026-03-26 |
| 6. Playable Overworld/Dungeons | 2/3 | In Progress|  |
| 7. Combat/Weapons/Bosses | 0/? | Not started | — |
| 8. Progression/Audio/Save/E2E | 0/? | Not started | — |
