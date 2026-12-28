# CODE-REVIEW-D60E-PHASE17 — [Medium] Drive time in the tests

**Run:** review/2026-12-26-solution-review-fixes

## Summary

`SaveScheduler` and `NotificationService` go by a `TimeProvider`. Their tests move a clock by hand (`ManualTime`), where
they waited up to 600 ms to show that nothing had happened. First part of TEST-01.

## Files touched

- Created: Core tests `Infrastructure/ManualTime.cs`, linked in the phone's tests
- Modified: Core `Workspace/SaveScheduler.cs`, `DependencyInjection/ServiceCollectionExtensions.cs`; phone
  `Services/NotificationService.cs`; Core tests `SaveSchedulerTests.cs`, `Infrastructure/RecordingWorkspaceStore.cs`; phone
  tests `NotificationServiceTests.cs`, `ListActionsTests.cs`, the project file

## Decisions taken at build time

- A clock of fifty lines instead of `Microsoft.Extensions.TimeProvider.Testing`: the project needs a delay that goes off
  once, and a new package is not worth that.
- `ManualTime.Waiting` counts the timers left. "The old timer is gone" is then a fact, and not an absence observed for a
  while.
- The container registers `TimeProvider.System`, so a test replaces the clock of a whole application.
- The two durations of a message are constants: tests set them only to wait less.

## Deviations & follow-ups

- The catalogs' scheduler still goes by the system's clock: `ActiveCatalogService` creates it itself (PHASE22).

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 461, Desktop 232 (1 skipped: Windows only), Mobile 318 = 1011; 0 failed. No fix cycle
  needed.
- Tests added: a change starts the wait again; a message with an action stays longer.
