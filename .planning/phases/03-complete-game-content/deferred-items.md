# Deferred Items - Phase 03

## Pre-existing Test Failures (Not caused by 03-01)

The following test failures exist in the codebase and are NOT caused by changes in plan 03-01:

- `EnemyStatsTests.GetStats_ReturnsNesAccurateValues` - Multiple enemy types return HP=1 instead of expected NES-accurate values. Likely stub/placeholder implementation in EnemyStats that needs real ROM data.
- `DropCounterTests` - Multiple failures: OnEnemyKilled returns null drops, ForcedDrop tests fail. Drop counter logic appears to be a stub.

These are Phase 3 enemy implementation concerns (likely plan 03-02 or similar) and should not be addressed in plan 03-01 (weapons/items).
