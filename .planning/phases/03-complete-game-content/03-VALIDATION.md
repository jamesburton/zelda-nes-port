---
phase: 3
slug: complete-game-content
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-26
---

# Phase 3 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.x + FluentAssertions |
| **Config file** | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| **Quick run command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "Category!=Visual&Category!=Browser"` |
| **Full suite command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests` |
| **Estimated runtime** | ~25 seconds |

---

## Sampling Rate

- **After every task commit:** Run quick command (non-visual tests)
- **After every plan wave:** Run full suite
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 30 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 03-01-01 | 01 | 1 | COMBAT-02 thru COMBAT-08 | unit | `dotnet test --filter "Weapon"` | ❌ W0 | ⬜ pending |
| 03-01-02 | 01 | 1 | INPUT-02 | unit | `dotnet test --filter "Inventory"` | ❌ W0 | ⬜ pending |
| 03-02-01 | 02 | 2 | ENEMY-01, ENEMY-04, ENEMY-05 | unit | `dotnet test --filter "Enemy"` | ❌ W0 | ⬜ pending |
| 03-02-02 | 02 | 2 | ENEMY-02 | unit | `dotnet test --filter "DungeonEnemy"` | ❌ W0 | ⬜ pending |
| 03-03-01 | 03 | 3 | ENEMY-03 | unit | `dotnet test --filter "Boss"` | ❌ W0 | ⬜ pending |
| 03-04-01 | 04 | 3 | PROG-01 thru PROG-05 | unit | `dotnet test --filter "Progression"` | ❌ W0 | ⬜ pending |
| 03-05-01 | 05 | 4 | PROG-04 | integration | `dotnet test --filter "SecondQuest"` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] Test stubs for weapon system, enemy AI, boss fights, progression, inventory
- [ ] Shared fixtures for game state, collision map, player state

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Boomerang flight path looks correct | COMBAT-03 | Visual trajectory | Throw boomerang, verify diagonal return |
| Boss attack patterns feel right | ENEMY-03 | Gameplay feel | Fight each boss, verify pattern phases |
| Full game completable | PROG-02 | End-to-end playthrough | Complete all 9 dungeons, defeat Ganon |
| Second Quest differences visible | PROG-04 | Visual verification | Start Second Quest, verify different dungeon locations |
| Inventory scroll animation | INPUT-02 | Visual animation quality | Press Start, verify scroll transition |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity maintained
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 30s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
