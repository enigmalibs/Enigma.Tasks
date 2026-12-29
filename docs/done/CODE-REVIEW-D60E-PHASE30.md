# CODE-REVIEW-D60E-PHASE30 — [Low] Assert the exact exception

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The test of a connection that cannot be written accepted any exception, a `NullReferenceException` too. It now expects
the one the settings throw. Fixes TEST-04.

## Files touched

- Modified: `tests/Enigma.Tasks.Core.UnitTests/RemoteDatabaseServiceTests.cs`

## Decisions taken at build time

- `SettingsNotSavedException`, and nothing else.

## Deviations & follow-ups

- The plan accepted an `IOException` or an `UnauthorizedAccessException`. The settings wrap either in a type of their
  own, so the test can name it.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 484, Desktop 238 (1 skipped: Windows only), Mobile 327 = 1049; 0 failed.
- No fix cycle.
- No `ThrowsAny<Exception>` is left in `tests/`; the `ThrowsAny` that remain are for `OperationCanceledException`.
