---
phase: 1
slug: rom-decoder
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-25
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.x + FluentAssertions |
| **Config file** | tests/ZeldaDecoder.Tests/ZeldaDecoder.Tests.csproj |
| **Quick run command** | `dotnet test tests/ZeldaDecoder.Tests --filter "Category!=Visual"` |
| **Full suite command** | `dotnet test tests/ZeldaDecoder.Tests` |
| **Estimated runtime** | ~10 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test tests/ZeldaDecoder.Tests --filter "Category!=Visual"`
- **After every plan wave:** Run `dotnet test tests/ZeldaDecoder.Tests`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 01-01-01 | 01 | 1 | DECODE-01 | unit | `dotnet test --filter "RomReader"` | ❌ W0 | ⬜ pending |
| 01-01-02 | 01 | 1 | DECODE-02 | unit | `dotnet test --filter "TileDecoder"` | ❌ W0 | ⬜ pending |
| 01-01-03 | 01 | 1 | DECODE-03 | unit | `dotnet test --filter "Palette"` | ❌ W0 | ⬜ pending |
| 01-02-01 | 02 | 1 | DECODE-04 | integration | `dotnet test --filter "SpriteSheet"` | ❌ W0 | ⬜ pending |
| 01-02-02 | 02 | 1 | DECODE-05 | integration | `dotnet test --filter "Overworld"` | ❌ W0 | ⬜ pending |
| 01-02-03 | 02 | 1 | DECODE-06 | integration | `dotnet test --filter "Dungeon"` | ❌ W0 | ⬜ pending |
| 01-03-01 | 03 | 2 | DECODE-07 | integration | `dotnet test --filter "Enemy"` | ❌ W0 | ⬜ pending |
| 01-03-02 | 03 | 2 | DECODE-08 | integration | `dotnet test --filter "Item"` | ❌ W0 | ⬜ pending |
| 01-03-03 | 03 | 2 | DECODE-09 | integration | `dotnet test --filter "Audio"` | ❌ W0 | ⬜ pending |
| 01-03-04 | 03 | 2 | DECODE-10 | e2e | `dotnet test --filter "EndToEnd"` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/ZeldaDecoder.Tests/ZeldaDecoder.Tests.csproj` — test project with xUnit + FluentAssertions
- [ ] `tests/ZeldaDecoder.Tests/RomReaderTests.cs` — stubs for DECODE-01
- [ ] `tests/ZeldaDecoder.Tests/TileDecoderTests.cs` — stubs for DECODE-02, DECODE-03
- [ ] `tests/ZeldaDecoder.Tests/Fixtures/` — test data (ROM header bytes, known tile patterns)

*Wave 0 creates the test project and initial test stubs. zelda.nes is required in project root for integration tests.*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Sprite sheets visually correct | DECODE-04 | Requires human visual inspection | Open exported PNGs, verify recognizable Zelda tiles |
| Overworld map recognizable | DECODE-05 | Visual comparison to known map | Compare composite map PNG to reference Zelda overworld |
| Dungeon rooms recognizable | DECODE-06 | Visual comparison needed | Compare room preview PNGs to known dungeon layouts |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
