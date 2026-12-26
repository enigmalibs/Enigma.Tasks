# CODE-REVIEW-D60E-PHASE06 — [Medium] One rule for expected failures

**Run:** review/2026-12-26-solution-review-fixes

## Summary

What a file, the database or a server may fail with is now one property, `exception.IsExpected`, used by every filter of
both applications. The desktop no longer shows a mistake in its own code as if the database had failed: such an
exception reaches the last resort of PHASE05. Closes EXC-03.

## Files touched

- Created: Core `Diagnostics/ExceptionExtensions.cs`; Core tests `ExceptionExtensionsTests.cs`
- Modified: Core `BackgroundTasks.cs`, `SettingsService.cs`, `FileSecretStore.cs`, `SqliteDatabase.cs`,
  `FileLoggerProvider.cs`, `SaveScheduler.cs` (a comment); in both applications `ListActions.cs`, `DatabaseSwitcher.cs`,
  `ActiveListServiceExtensions.cs`, the shell, backup and connection ViewModels; `MainWindowViewModelTests.cs`,
  `ShellViewModelTests.cs`; `README.md` (number of tests)

## Decisions taken at build time

- An extension property instead of the planned `ExpectedFailure.Is(exception)`: it is how the project extends a type it
  does not own, and `when (exception.IsExpected)` reads as the sentence it is.
- The first page is shown in a `finally`: after an unexpected exception, and after a cancelled start too, the window has
  a way out.
- Four filters keep a list of their own, each for a reason that is written there or in its name: the two of the
  connection to a server, which name what a network throws; `LegacyFileImporter.IsUnavailable`, narrower; and
  `SaveScheduler`, which reports whatever stopped a save, as the list is not saved either way.

## Deviations & follow-ups

- `NotSupportedException` and `InvalidOperationException` are no longer reported by the desktop's `ListActions`.
  Nothing in the solution throws them for something the user did.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 430, Desktop 241 (1 skipped: Windows only), Mobile 331 = 1002; 0 failed. Two fix cycles,
  both on a new test that looked for the phone's message in the wrong place.
- New tests: the rule, over twelve exceptions; in each application, the same calls on a database that throws an
  `InvalidOperationException` (thrown, nothing shown) and on one that is down (shown).
