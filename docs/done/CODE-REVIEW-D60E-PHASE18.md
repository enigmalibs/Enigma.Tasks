# CODE-REVIEW-D60E-PHASE18 — [Medium] Tests wait for signals

**Run:** review/2026-12-26-solution-review-fixes

## Summary

No test compares the clock with a deadline any more. A test waits for a task or an event where there is one, and
otherwise runs the dispatcher through one shared helper, `UiPump`, which stops with the test and has the only time limit.
Second part of TEST-01.

## Files touched

- Created: `tests/Shared/UiPump.cs`, linked in the tests of both applications
- Modified, desktop tests: `Infrastructure/HeadlessAvaloniaFixture.cs`, `TempApp.cs`, `UiServiceDoubles.cs`;
  `ChecklistPageViewModelTests.cs`, `FrenchRenderTests.cs`, `MainWindowViewModelTests.cs`, `SettingsPageViewModelTests.cs`,
  `SettingsPageViewTests.cs`, `ShellRenderTests.cs`, `UiThreadAffinityTests.cs`, the project file
- Modified, phone tests: `Infrastructure/HeadlessAvaloniaFixture.cs`, `Finger.cs`, `RecordingNotifications.cs`;
  `ListChangedElsewhereTests.cs`, `ShellTabsRenderTests.cs`, the project file

## Decisions taken at build time

- `TempApp.NextSettingsChangeAsync` waits for the settings' own event, which comes after the file is written.
- `HeadlessAvaloniaFixture.Run` carries the caller's execution context to the UI thread. `TestContext.Current` is then the
  test's own there, with its cancellation token.
- The one limit is 30 seconds. It is for a test that is stuck, so it can be generous; what never came true is named in the
  message.
- The French render tests wait for the page that has to arrive, where they ran the dispatcher for 40 ms and hoped.

## Deviations & follow-ups

- `UiPump` runs dispatcher frames, and not only its jobs: those leave out the timers, such as the one that scrolls a list
  during a drag. Found by a partial run, before the first full one.
- The two fixtures are still two files that say nearly the same (PHASE31).

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 461, Desktop 232 (1 skipped: Windows only), Mobile 318 = 1011; 0 failed, twice in a row. No
  fix cycle needed.
- `grep` over `tests/`: no `DateTime.UtcNow`, no `Thread.Sleep`; the one `Task.Delay` left takes a token.
