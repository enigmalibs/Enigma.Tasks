# CODE-REVIEW-D60E-PHASE03 — [High] No task fails in silence

**Run:** review/2026-12-26-solution-review-fixes

## Summary

A task nobody waits for is now watched: its failure is logged, and said in the info bar or the snackbar. A theme or a
language that cannot be saved applies until the application is closed, says so, and can be changed back. Folding a
card on the phone no longer throws when the settings cannot be written. Closes EXC-01.

## Files touched

- Created: Core `Services/BackgroundTasks.cs`, `Services/IFailureReporter.cs`, `Settings/SettingsNotSavedException.cs`;
  desktop `Services/InfoBarFailureReporter.cs`; phone `Services/NotificationFailureReporter.cs`; tests
  `BackgroundTasksTests.cs`, `Infrastructure/RecordingLog.cs`
- Modified: `SettingsService.cs`, `ISettingsService.cs`, `CoreText.cs`, Core's project file,
  `Directory.Packages.props`; in both applications the registrations, the settings, checklist, catalog and shell
  ViewModels, and the navigation; the phone's `ActiveListService.cs`; the tests of these, both `TempApp.cs`, and
  `README.md` (number of tests)

## Decisions taken at build time

- One `BackgroundTasks` in the Core instead of one helper per application; only `IFailureReporter` differs.
- `WatchQuietly` for what is not worth a message: a fold, the order of the lists, whether edit mode is on. It logs.
  The theme, the language and the database say so.
- What a disk or a server refuses is shown in its own words. Any other exception is shown as one general sentence,
  and its details go to the log only.
- `SettingsNotSavedException` is an `IOException`: every caller that already handled a failed write still does, with a
  sentence that says what it means.
- `Microsoft.Extensions.Logging.Abstractions` is a direct reference of the Core, at the version Hosting brings.
- The desktop's `TempApp` uses the application's real container, as the phone's already did. A constructor can now
  change without its thirty call sites in the tests.

## Deviations & follow-ups

- Two `_ =` stay besides the InfoBar's: `SaveScheduler` reports its own failures through `SaveFailed`, and the
  snackbar's timer is below the reporter, which would need itself. Both go in PHASE17, with their timers.
- Nothing is written to a file yet: the log providers come in PHASE04.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Full rebuild: 0 warnings; Core 406, Desktop 238 (1 skipped: Windows only), Mobile 328 = 972; 0 failed. No fix cycle
  needed.
- New tests: the helper on its own; settings that cannot be saved, in the Core and on both settings pages; a fold that
  cannot be remembered; an unexpected failure in a database switch (both), in the report of a refused save and in the
  phone's first read.
