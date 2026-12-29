# CODE-REVIEW-D60E-PHASE02 — [High] Never wait for the InfoBar

**Run:** review/2026-12-26-solution-review-fixes

## Summary

A desktop command ends when its work is done, not when the user closes the bar that reports it. After an import or
a paste the checklist page is shown at once, and after a failed start-up load the shell starts. Closes MVVM-01, and
the InfoBar half of TEST-02.

## Files touched

- Created: `src/Enigma.Tasks.Desktop/Services/InfoBarServiceExtensions.cs`
- Modified: `ListActions.cs`, `CatalogActions.cs`, `ListEditor.cs`, `MainWindowViewModel.cs`, `BackupViewModel.cs`,
  `DatabaseViewModel.cs`; `UiServiceDoubles.cs`, `HeadlessAvaloniaFixture.cs`, `ListsPageViewModelTests.cs`,
  `MainWindowViewModelTests.cs`; `README.md` (number of tests)

## Decisions taken at build time

- One extension, `Announce(title, message, severity)`, is the only code that starts a bar. The seven copies of the
  same four lines call it, so there is one place that says why the task is not awaited.
- `RunAsync` of the headless fixture fails after a minute. With a bar that never closes, a command that waits for
  one would otherwise block the whole run.

## Deviations & follow-ups

- Success messages still stay until they are closed: `Enigma.Avalonia.Desktop` 1.0.0 has no duration. The report
  suggests one once the package is at 1.1.0.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 400, Desktop 235 (1 skipped: Windows only), Mobile 324 = 959; 0 failed. No fix cycle
  needed.
- New tests: import, paste, duplicate, export and a failed refresh are over while their bar is open; the shell starts
  after a failed load. Every existing test of a command now runs with a bar nobody closes.
