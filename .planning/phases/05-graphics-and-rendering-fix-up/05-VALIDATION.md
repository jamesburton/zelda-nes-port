---
phase: 5
slug: graphics-and-rendering-fix-up
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-26
---

# Phase 5 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xunit 2.9.3 + FluentAssertions 8.9.0 |
| **Config file** | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| **Quick run command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Render OR FullyQualifiedName~Player" --no-build -q` |
| **Full suite command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --no-build -q` |
| **Estimated runtime** | ~10 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Render OR FullyQualifiedName~Player" --no-build -q`
- **After every plan wave:** Run `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --no-build -q`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 05-01-01 | 01 | 1 | RENDER-01 | unit | `dotnet test --filter "FullyQualifiedName~ScreenRenderer"` | Yes | ⬜ pending |
| 05-01-02 | 01 | 1 | RENDER-04 | unit | `dotnet test --filter "FullyQualifiedName~ScreenRenderer"` | Yes | ⬜ pending |
| 05-01-03 | 01 | 1 | RENDER-05 | unit | `dotnet test --filter "FullyQualifiedName~RoomRenderer"` | Yes (needs update) | ⬜ pending |
| 05-02-01 | 02 | 1 | PLAYER-01 | unit | `dotnet test --filter "FullyQualifiedName~PlayerMovement"` | Yes | ⬜ pending |
| 05-02-02 | 02 | 1 | RENDER-06 | unit | `dotnet test --filter "FullyQualifiedName~HudRenderer"` | Yes | ⬜ pending |
| 05-03-01 | 03 | 2 | RENDER-07 | unit | `dotnet test --filter "FullyQualifiedName~ScrollTransition"` | ❌ W0 | ⬜ pending |
| 05-03-02 | 03 | 2 | INPUT-01 | unit | `dotnet test --filter "FullyQualifiedName~Input"` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `ScrollTransitionTests.cs` — stubs for RENDER-07 (16-frame animation, offset calculations)
- [ ] `InputManagerTests.cs` — stubs for INPUT-01 (key mapping verification)
- [ ] Update `RoomRendererTests.cs` — add tests for per-cell metatile rendering

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Overworld screens look correct vs NES | RENDER-04 | Visual comparison needed | Run game, compare 5 known screens against NES screenshots |
| Link sprite animation looks correct | PLAYER-01 | Visual accuracy | Run game, walk in all 4 directions, compare to NES |
| HUD layout matches NES | RENDER-06 | Visual layout | Run game, compare HUD positioning/spacing to NES |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
