---
phase: 2
slug: rendering-engine-and-core-gameplay
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-25
---

# Phase 2 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.x + FluentAssertions |
| **Config file** | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| **Quick run command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "Category!=Visual&Category!=Browser"` |
| **Full suite command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests` |
| **Estimated runtime** | ~15 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "Category!=Visual&Category!=Browser"`
- **After every plan wave:** Run `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 20 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 02-01-01 | 01 | 1 | RENDER-01, RENDER-02, RENDER-03 | unit | `dotnet test --filter "Renderer"` | ❌ W0 | ⬜ pending |
| 02-01-02 | 01 | 1 | RENDER-04, RENDER-06 | unit | `dotnet test --filter "Overworld\|HUD"` | ❌ W0 | ⬜ pending |
| 02-01-03 | 01 | 1 | INPUT-01 | unit | `dotnet test --filter "Input"` | ❌ W0 | ⬜ pending |
| 02-02-01 | 02 | 2 | PLAYER-01, PLAYER-02 | unit | `dotnet test --filter "Player\|Collision"` | ❌ W0 | ⬜ pending |
| 02-02-02 | 02 | 2 | RENDER-07 | unit | `dotnet test --filter "Transition"` | ❌ W0 | ⬜ pending |
| 02-02-03 | 02 | 2 | PLAYER-03, RENDER-05 | unit | `dotnet test --filter "Dungeon\|Cave"` | ❌ W0 | ⬜ pending |
| 02-03-01 | 03 | 3 | COMBAT-01, PLAYER-04 | unit | `dotnet test --filter "Combat\|Damage"` | ❌ W0 | ⬜ pending |
| 02-03-02 | 03 | 3 | all | e2e | `dotnet test --filter "Integration"` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj` — test project with xUnit
- [ ] Test stubs for renderer, player, collision, transition, combat
- [ ] Shared test fixtures for loading decoded game data

*Wave 0 creates the test project. Integration tests require browser for Blazor WASM canvas verification.*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| 60fps rendering in browser | RENDER-02 | Requires real browser frame timing | Open in Chrome, check DevTools Performance tab |
| Screen scroll visual correctness | RENDER-07 | Visual animation quality | Walk to screen edge, verify smooth scroll |
| Overworld renders recognizable map | RENDER-04 | Visual comparison | Navigate overworld, compare to known Zelda map |
| Dungeon rooms render correctly | RENDER-05 | Visual comparison | Enter Level 1, verify room layouts |
| Sword attack animation | COMBAT-01 | Visual/feel check | Press Z in all 4 directions, verify hitbox |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 20s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
