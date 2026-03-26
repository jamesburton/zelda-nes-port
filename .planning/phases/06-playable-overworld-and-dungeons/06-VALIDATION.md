---
phase: 6
slug: playable-overworld-and-dungeons
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-26
---

# Phase 6 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.9.3 + FluentAssertions 8.9.0 |
| **Config file** | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| **Quick run command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~TESTNAME" --no-build -q` |
| **Full suite command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests -q` |
| **Estimated runtime** | ~15 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "FullyQualifiedName~Collision or FullyQualifiedName~Damage or FullyQualifiedName~PlayerCombat" -q`
- **After every plan wave:** Run `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests -q`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 06-01-01 | 01 | 1 | PLAYER-02 | unit | `dotnet test --filter "FullyQualifiedName~Collision" -q` | Yes (1 failing) | ⬜ pending |
| 06-01-02 | 01 | 1 | PLAYER-02 | unit | `dotnet test --filter "FullyQualifiedName~PlayerMovement" -q` | Yes | ⬜ pending |
| 06-02-01 | 02 | 1 | PLAYER-03 | unit | `dotnet test --filter "FullyQualifiedName~CaveEntry" -q` | No — W0 | ⬜ pending |
| 06-02-02 | 02 | 1 | PLAYER-03 | unit | `dotnet test --filter "FullyQualifiedName~SceneManager" -q` | No — W0 | ⬜ pending |
| 06-03-01 | 03 | 1 | PLAYER-04 | unit | `dotnet test --filter "FullyQualifiedName~Damage" -q` | Yes | ⬜ pending |
| 06-03-02 | 03 | 1 | COMBAT-01 | unit | `dotnet test --filter "FullyQualifiedName~PlayerCombat" -q` | Yes | ⬜ pending |
| 06-04-01 | 04 | 2 | ENEMY-01 | unit | `dotnet test --filter "FullyQualifiedName~OverworldEnemy" -q` | Yes | ⬜ pending |
| 06-04-02 | 04 | 2 | ENEMY-02 | unit | `dotnet test --filter "FullyQualifiedName~DungeonEnemy" -q` | Yes | ⬜ pending |
| 06-04-03 | 04 | 2 | ENEMY-04 | unit | `dotnet test --filter "FullyQualifiedName~EnemyStats" -q` | Yes | ⬜ pending |
| 06-04-04 | 04 | 2 | ENEMY-05 | unit | `dotnet test --filter "FullyQualifiedName~DropCounter" -q` | Yes | ⬜ pending |
| 06-05-01 | 05 | 2 | ENEMY-01 | integration | `dotnet test --filter "FullyQualifiedName~EnemySpawnIntegration" -q` | No — W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/ZeldaGame.Tests/Game/Player/CaveEntryTests.cs` — stubs for PLAYER-03 (cave/dungeon entry trigger detection)
- [ ] `tests/ZeldaGame.Tests/Game/World/EnemySpawnIntegrationTests.cs` — stubs for ENEMY-01/02 spawn wiring
- [ ] Fix existing `CollisionMapTests.BuildFromScreen_BoundaryMetatile_HasCorrectCollision` — currently failing

*Existing infrastructure covers PLAYER-02, PLAYER-04, COMBAT-01, ENEMY-04, ENEMY-05.*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Visual rendering correctness (Link sprite, enemy sprites, tiles) | RENDER-04, RENDER-05 | Visual output requires human inspection | Run game, navigate overworld/dungeons, verify sprites render correctly |
| Screen scroll transition feel | PLAYER-02 | Timing is subjective | Walk to screen edge, verify smooth 16-frame scroll |
| Cave/dungeon entry transition | PLAYER-03 | Visual transition quality | Walk to cave, verify wipe effect and scene switch |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
