---
phase: 01-rom-decoder
plan: 01
subsystem: decoder
tags: [nes, ines, rom-parsing, 2bpp-tiles, nes-palette, dotnet, xunit, system-commandline]

# Dependency graph
requires: []
provides:
  - "RomReader: iNES header parsing and PRG bank extraction from zelda.nes"
  - "TileDecoder: 2bpp NES tile pattern extraction into pixel arrays"
  - "PaletteExtractor: NES palette table extraction with RGB color mapping"
  - "CLI stub with tiles/overworld/dungeons/all subcommands"
affects: [01-02, 01-03, 02-01]

# Tech tracking
tech-stack:
  added: [".NET 10", "System.CommandLine 3.0.0-preview", "xUnit", "FluentAssertions 8.9.0"]
  patterns: ["TDD (red-green)", "static decoder classes", "record types for immutable ROM data", "_rom traceability layer"]

key-files:
  created:
    - ZeldaDecoder/src/ZeldaDecoder/Rom/RomReader.cs
    - ZeldaDecoder/src/ZeldaDecoder/Rom/INesHeader.cs
    - ZeldaDecoder/src/ZeldaDecoder/Rom/PrgBank.cs
    - ZeldaDecoder/src/ZeldaDecoder/Tiles/TileDecoder.cs
    - ZeldaDecoder/src/ZeldaDecoder/Tiles/PatternTable.cs
    - ZeldaDecoder/src/ZeldaDecoder/Tiles/Metatile.cs
    - ZeldaDecoder/src/ZeldaDecoder/Palettes/NesPalette.cs
    - ZeldaDecoder/src/ZeldaDecoder/Palettes/PaletteExtractor.cs
    - ZeldaDecoder/src/ZeldaDecoder/Palettes/PaletteSet.cs
    - ZeldaDecoder/src/ZeldaDecoder/Program.cs
    - ZeldaDecoder/tests/ZeldaDecoder.Tests/RomReaderTests.cs
    - ZeldaDecoder/tests/ZeldaDecoder.Tests/TileDecoderTests.cs
    - ZeldaDecoder/tests/ZeldaDecoder.Tests/PaletteTests.cs
  modified: []

key-decisions:
  - "Used .NET 10 (SDK available) with System.CommandLine 3.0.0-preview for CLI framework"
  - "Palette extraction reads from multiple known ROM locations (Bank 2 and Bank 6) instead of linear scan due to non-contiguous palette data"
  - "Shannon entropy heuristic (< 5.5) used to identify tile data blocks in Banks 1-3"
  - "TDD approach: failing tests committed first, then implementation"

patterns-established:
  - "Static decoder classes: RomReader.Read(), TileDecoder.DecodeTile(), PaletteExtractor.ExtractPalettes()"
  - "RomData record as central data carrier passed between decoders"
  - "RomOffset and RawBytes properties on all data models for ROM traceability"
  - "Test helper GetRomPath() walks up directories to find zelda.nes"

requirements-completed: [DECODE-01, DECODE-02, DECODE-03]

# Metrics
duration: 24min
completed: 2026-03-25
---

# Phase 1 Plan 1: ROM Decoder Foundation Summary

**iNES header parser, 2bpp tile pattern decoder, and NES palette extractor with 23 passing tests against zelda.nes**

## Performance

- **Duration:** 24 min
- **Started:** 2026-03-25T18:38:04Z
- **Completed:** 2026-03-25T19:02:00Z
- **Tasks:** 3
- **Files modified:** 15

## Accomplishments
- RomReader correctly parses zelda.nes: 8 PRG banks, mapper 1 (MMC1), CHR-RAM, battery SRAM
- TileDecoder extracts 2bpp NES tiles from PRG-ROM banks into 8x8 pixel arrays with color indices 0-3
- PaletteExtractor reads palette tables from Bank 2 (PRG offset 0x09552) and Bank 6, mapping to canonical 2C02G RGB colors
- CLI stub runs with tiles/overworld/dungeons/all subcommands and ROM validation
- All 23 unit tests pass with zero build warnings

## Task Commits

Each task was committed atomically (TDD: test then implementation):

1. **Task 1: Project scaffolding and ROM reader** - `1806f33` (test), `00ceea0` (feat)
2. **Task 2: Tile pattern decoder** - `e553680` (test), `3962b3f` (feat)
3. **Task 3: NES palette system** - `ff61f61` (test), `faf2104` (feat)

_TDD tasks each have two commits: failing tests (RED) then implementation (GREEN)_

## Files Created/Modified
- `ZeldaDecoder/src/ZeldaDecoder/Rom/RomReader.cs` - iNES header parsing and PRG bank extraction
- `ZeldaDecoder/src/ZeldaDecoder/Rom/INesHeader.cs` - iNES header data model with RomOffset and RawBytes
- `ZeldaDecoder/src/ZeldaDecoder/Rom/PrgBank.cs` - 16KB PRG bank abstraction
- `ZeldaDecoder/src/ZeldaDecoder/Tiles/TileDecoder.cs` - 2bpp tile decoding with entropy-based table scanning
- `ZeldaDecoder/src/ZeldaDecoder/Tiles/PatternTable.cs` - 256-tile pattern table container
- `ZeldaDecoder/src/ZeldaDecoder/Tiles/Metatile.cs` - 2x2 metatile model with collision type
- `ZeldaDecoder/src/ZeldaDecoder/Palettes/NesPalette.cs` - Canonical 64-color 2C02G system palette
- `ZeldaDecoder/src/ZeldaDecoder/Palettes/PaletteExtractor.cs` - Multi-location palette extraction from ROM
- `ZeldaDecoder/src/ZeldaDecoder/Palettes/PaletteSet.cs` - 4x4 palette set with NES-to-RGB resolution
- `ZeldaDecoder/src/ZeldaDecoder/Program.cs` - CLI entry with System.CommandLine subcommands
- `ZeldaDecoder/tests/ZeldaDecoder.Tests/RomReaderTests.cs` - 7 RomReader tests
- `ZeldaDecoder/tests/ZeldaDecoder.Tests/TileDecoderTests.cs` - 6 TileDecoder tests
- `ZeldaDecoder/tests/ZeldaDecoder.Tests/PaletteTests.cs` - 9 Palette tests (+ 1 default test removed)

## Decisions Made
- Used .NET 10 SDK (available on system) rather than .NET 8 since the SDK was already installed
- System.CommandLine 3.0.0-preview.2 API: used `SetAction` and `Parse().Invoke()` (changed from 2.x API)
- Palette data in zelda.nes is non-contiguous: 2 sets at PRG 0x09552, then code, then more palettes at Bank 6. Implemented multi-location extraction with known offsets instead of naive linear scan.
- Shannon entropy threshold of 5.5 for tile data detection (< 5.5 = likely tile/table data)

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] System.CommandLine 3.0 API changes**
- **Found during:** Task 1 (Program.cs CLI stub)
- **Issue:** System.CommandLine 3.0.0-preview has breaking API changes from 2.x: no Argument(name, description) constructor, no InvokeAsync on RootCommand, different Option constructor
- **Fix:** Adapted to new API: Argument with Description property, Option with name+alias params, SetAction with ParseResult, Parse().Invoke() pattern
- **Files modified:** ZeldaDecoder/src/ZeldaDecoder/Program.cs
- **Verification:** CLI builds and runs `--help` successfully
- **Committed in:** 00ceea0

**2. [Rule 1 - Bug] FluentAssertions 8.x API change**
- **Found during:** Task 1 (RomReader tests)
- **Issue:** FluentAssertions 8.9.0 removed `NotAllSatisfy` method
- **Fix:** Changed to `Should().Contain(b => b != 0)` equivalent assertion
- **Files modified:** ZeldaDecoder/tests/ZeldaDecoder.Tests/RomReaderTests.cs
- **Verification:** Test compiles and passes
- **Committed in:** 1806f33

**3. [Rule 1 - Bug] Non-contiguous palette data in zelda.nes**
- **Found during:** Task 3 (Palette extraction)
- **Issue:** Plan assumed palette data was contiguous at PRG 0x09552, but only 2 of expected 4+ sets are contiguous before code data begins
- **Fix:** Implemented multi-location extraction scanning known palette offsets in Bank 2 and Bank 6
- **Files modified:** ZeldaDecoder/src/ZeldaDecoder/Palettes/PaletteExtractor.cs
- **Verification:** All 9 palette tests pass including >= 4 distinct groups
- **Committed in:** faf2104

---

**Total deviations:** 3 auto-fixed (2 bugs, 1 blocking)
**Impact on plan:** All fixes were necessary for correctness. The palette data layout discovery is important context for Plan 02 and Plan 03. No scope creep.

## Issues Encountered
- `.slnx` format: .NET 10 `dotnet new sln` creates `.slnx` instead of `.sln` -- minor naming difference, no functional impact

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- ROM reading, tile decoding, and palette extraction are complete and tested
- Ready for Plan 02: sprite sheet PNG export (needs TileDecoder + PaletteExtractor)
- Ready for Plan 03: overworld/dungeon/enemy data extraction (needs RomReader + PrgBank)
- CLI subcommand stubs are in place for Plan 02/03 to implement

## Self-Check: PASSED

- All 13 source/test files: FOUND
- All 6 task commits: FOUND
- 23/23 tests passing
- Zero build warnings

---
*Phase: 01-rom-decoder*
*Completed: 2026-03-25*
