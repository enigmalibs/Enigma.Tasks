# CODE-REVIEW-D60E-PHASE01 — [Critical] Exit without hanging

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The desktop writes what is still waiting and leaves, also when it is closed right after a change. The exit path
blocked the user interface's thread on work that had to come back to it; that work now runs on the thread pool.
Closes ASYNC-01, and the exit half of TEST-02.

## Files touched

- Created: `tests/Enigma.Tasks.Desktop.UnitTests/ShutdownTests.cs`
- Modified: `src/Enigma.Tasks.Desktop/App.axaml.cs`; `README.md` (number of tests)

## Decisions taken at build time

- The whole of the exit runs on the pool, `StopAsync` included, rather than `ConfigureAwait(false)` on two awaits:
  the next `await` added there cannot bring the hang back.
- The host is disposed of on the calling thread, and also when a write fails.
- The test uses a thread of its own with a context that never runs what is posted to it, and not the headless
  platform's thread. A regression then fails after ten seconds; on the shared thread it would block every headless
  test.

## Deviations & follow-ups

- None. The hang the report derived from the code is real: the new test reproduces it on the code before the fix.

## Build/test evidence

- **Baseline of the run** (on the run branch, `47d5d4f`): solution 0 warnings; 955 tests, 954 passed, 0 failed,
  1 skipped (DPAPI, Windows only); `dotnet build src/Enigma.Tasks.Android -c Release` 0 warnings.
- Solution: 0 warnings; Core 400, Desktop 233 (1 skipped: Windows only), Mobile 324 = 957; 0 failed. No fix cycle
  needed. The suites run side by side, `dotnet test --no-build --project` each, Mobile's in parts that add up to
  the whole of it.
- New tests: a list and a catalog changed just before the exit are stored and the exit returns; the host is
  stopped and disposed of. With the old code, the first one fails on its time limit.
