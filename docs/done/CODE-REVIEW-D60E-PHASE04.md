# CODE-REVIEW-D60E-PHASE04 — [Medium] Log what fails

**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every failure that was only said in a bar or a snackbar now also leaves its exception in a log: a small file on the
desktop, the phone's own log on Android. A save that fails on the way out, with nobody left to tell, is there too.
Closes LOG-01.

## Files touched

- Created: Core `Diagnostics/FileLoggerProvider.cs`, `Diagnostics/LoggerExtensions.cs`; Android
  `LogcatLoggerProvider.cs`; tests `FileLoggerProviderTests.cs`, `LoggerExtensionsTests.cs`, desktop
  `Infrastructure/AppContainer.cs`
- Modified: Core `DataLocation.cs`, `RemoteDatabaseService.cs`, `PostgresConnectionTester.cs`; in both applications
  `ListActions.cs`, `CatalogActions.cs`, `DatabaseSwitcher.cs`, the shell, backup and connection ViewModels; the phone's
  `ListCatalogActions.cs` and `App.axaml.cs`; the desktop's registrations; Android `MainApplication.cs`; their tests;
  `README.md` (a new section, number of tests)

## Decisions taken at build time

- One extension, `LogFailure(exception, operation)`, decides what is logged. A file that is not a list, and a list that
  somebody else changed first, are noted at `Information` without their exception: neither is a failure of the
  application, and the second one's message names the list.
- The file is opened for each entry: the application logs a few lines on a bad day, and a file that stays closed can be
  read or deleted at any time. On Linux only its owner can read it.
- The logger is in the services that swallow an exception themselves too: the connection test and the password store
  only ever returned a sentence.
- The desktop's render tests resolve the container over a folder that does not exist, so that a failure in a test
  cannot write to the developer's own log.

## Deviations & follow-ups

- An exception's own text can hold a path, a server or a database user. The README says so.
- `ReloadAfterAsync` still drops the reason when the second read fails; the refused save before it is logged. It moves
  to the Core in PHASE08.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 415, Desktop 239 (1 skipped: Windows only), Mobile 329 = 983; 0 failed. No fix cycle
  needed. `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors. The Android provider was compiled,
  not run on a phone.
- New tests: the content, the size, the mode and the silence of the file; what is logged and what is not; in both
  applications a failed save, load and change of database, without the list's name.
