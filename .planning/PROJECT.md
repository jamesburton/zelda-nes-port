# Zelda NES Port

## What This Is

A from-scratch decode of the original NES Legend of Zelda ROM into a fully playable recreation on modern platforms, starting with Blazor (C#/WebAssembly). The project includes a shared ROM decoder tool that extracts all game data (graphics, maps, logic, audio) into common formats consumable by multiple platform targets (Blazor, TypeScript, Godot, Unity).

## Core Value

Pixel-perfect faithful recreation of the complete original Legend of Zelda, playable in a browser via Blazor — every screen, enemy, item, dungeon, and boss behaving exactly as the NES original.

## Requirements

### Validated

(None yet — ship to validate)

### Active

- [ ] Shared C# ROM decoder that extracts tile/sprite data, palettes, map layouts, game logic/state, and audio from zelda.nes
- [ ] Blazor WebAssembly game engine that renders NES-accurate graphics at original resolution
- [ ] Pixel-perfect overworld with all 128 screens, screen-scroll transitions, and tile-accurate rendering
- [ ] Player movement and collision matching original NES physics and timing
- [ ] All items and weapons functional (sword, boomerang, bow, bombs, etc.)
- [ ] All 9 dungeons with room layouts, locked doors, keys, maps, compasses
- [ ] All enemy types with NES-accurate AI and behavior patterns
- [ ] All boss encounters with correct attack patterns and vulnerabilities
- [ ] Game progression system (triforce pieces, item gates, dungeon order)
- [ ] Audio playback of extracted music and sound effects
- [ ] Second Quest accessible after completing the game
- [ ] Save/continue system

### Out of Scope

- TypeScript, Godot, and Unity ports — future milestones, not this one
- "Faithful feel" modernization (improved controls, widescreen) — second milestone after pixel-perfect
- "Modern remake" (HD sprites, modern UX) — third milestone
- Multiplayer or online features — not part of any planned milestone
- Mobile-specific controls — web browser only for now

## Context

- The original NES ROM (zelda.nes, 128KB) is available in the project root
- ROM decoding is from scratch — not using existing disassembly projects as a primary source
- The decoder is a standalone C# .NET CLI tool that outputs common formats (JSON for data, PNG for graphics) so all four planned platform projects can consume the same extracted data
- Blazor was chosen as the first platform because it aligns with the C# decoder toolchain
- The project follows a layered milestone approach: pixel-perfect first, then faithful feel, then modern remake — each building on the previous

## Constraints

- **Tech stack (decoder)**: C# .NET CLI tool — shared across all platform targets
- **Tech stack (game)**: Blazor WebAssembly — first platform target
- **Accuracy**: NES-accurate behavior is the bar for the pixel-perfect milestone — timing, physics, graphics, audio must match the original
- **ROM format**: iNES format (mapper 1/MMC1), 128KB PRG ROM + 8KB CHR ROM
- **Legal**: This is a port/recreation project; the ROM file is user-supplied

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| C# for ROM decoder | Aligns with Blazor, strong binary parsing, .NET tooling already needed | — Pending |
| Blazor as first platform | C# ecosystem synergy with decoder, WebAssembly for browser deployment | — Pending |
| Shared decoder architecture | All 4 platform targets consume same extracted data, avoids duplication | — Pending |
| Decode from scratch | Full understanding of ROM format, no dependency on external disassembly projects | — Pending |
| Layered milestones (pixel-perfect → faithful → modern) | Each builds on previous, pixel-perfect validates accuracy before adding features | — Pending |

---
*Last updated: 2025-03-25 after initialization*
