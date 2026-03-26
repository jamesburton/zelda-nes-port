---
phase: 4
slug: audio-save-and-polish
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-26
---

# Phase 4 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.x + FluentAssertions |
| **Config file** | ZeldaDecoder/tests/ZeldaGame.Tests/ZeldaGame.Tests.csproj |
| **Quick run command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests --filter "Category!=Browser"` |
| **Full suite command** | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests` |
| **Estimated runtime** | ~30 seconds |

---

## Sampling Rate

- **After every task commit:** Run quick command
- **After every plan wave:** Run full suite
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 30 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 04-01-01 | 01 | 1 | AUDIO-01, AUDIO-03 | unit | `dotnet test --filter "Music\|Audio"` | ❌ W0 | ⬜ pending |
| 04-01-02 | 01 | 1 | AUDIO-02 | unit | `dotnet test --filter "SFX\|Sound"` | ❌ W0 | ⬜ pending |
| 04-02-01 | 02 | 2 | INPUT-03 | unit | `dotnet test --filter "Title\|FileSelect"` | ❌ W0 | ⬜ pending |
| 04-02-02 | 02 | 2 | INPUT-04 | unit | `dotnet test --filter "Save"` | ❌ W0 | ⬜ pending |

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Music sounds like NES Zelda | AUDIO-01, AUDIO-03 | Audio quality is subjective | Listen to overworld/dungeon/title music, compare to NES original |
| SFX play at correct moments | AUDIO-02 | Requires live gameplay | Swing sword, pick up items, take damage — verify sounds |
| Title screen animation | INPUT-03 | Visual animation quality | Watch title sequence, verify waterfall and demo mode |
| Save persists across refresh | INPUT-04 | Browser integration test | Save game, refresh browser, verify data persists |

---

## Validation Sign-Off

- [ ] All tasks have automated verify
- [ ] Sampling continuity maintained
- [ ] Feedback latency < 30s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
