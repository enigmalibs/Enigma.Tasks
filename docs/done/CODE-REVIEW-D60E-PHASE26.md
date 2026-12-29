# CODE-REVIEW-D60E-PHASE26 — [Low] Dispose the save timers

**Run:** review/2026-12-26-solution-review-fixes

## Summary

`SaveScheduler` makes a `CancellationTokenSource` at every change, and released only those that were discarded. The
method that waits now releases its own, however the wait ends. Fixes EXC-05.

## Files touched

- Modified: `src/Enigma.Tasks.Core/Workspace/SaveScheduler.cs`,
  `tests/Enigma.Tasks.Core.UnitTests/SaveSchedulerTests.cs`

## Decisions taken at build time

- The source is released under the gate. The others cancel it while they hold the gate and forget it before they let go,
  so none can cancel a source that is gone.
- `Discard` only cancels, like the others. Before, it could release the source of a wait that had not begun.
- `DelayOf` is internal, for the tests: nothing else shows that a source was released.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 482, Desktop 234 (1 skipped: Windows only), Mobile 324 = 1040; 0 failed.
- No fix cycle.
- Tests added: the source of a wait that is replaced, flushed, elapsed or discarded is released.
