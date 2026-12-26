# CODE-REVIEW-D60E-PHASE27 — [Low] Read the settings synchronously

**Run:** review/2026-12-26-solution-review-fixes

## Summary

`ISettingsService.Load()` replaces `LoadAsync()`, which both applications blocked on before their first window. There is
no asynchronous code left to block on at the start. Fixes ASYNC-02.

## Files touched

- Modified, Core: `Settings/ISettingsService.cs`, `Settings/SettingsService.cs`
- Modified, applications: `App.axaml.cs` of the desktop and of the phone
- Modified, tests: `SettingsServiceTests.cs`, `WorkspaceInitializerTests.cs`, `RemoteDatabaseServiceTests.cs`,
  `LocalizationTests.cs` (Core); `CompositionRootTests.cs`, `ListOrderTests.cs`, `ShellViewModelTests.cs` (Mobile)

## Decisions taken at build time

- `LoadAsync` is gone rather than kept beside `Load`: nothing else called it.

## Deviations & follow-ups

- One `GetAwaiter().GetResult()` is left, where the desktop saves on its way out: no message pump is left there to hold
  up, and it was not in the finding.
- The desktop still ignores what `Load` reports about a damaged file, which the phone shows. It did before, and it is not
  what the finding is about.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 482, Desktop 234 (1 skipped: Windows only), Mobile 324 = 1040; 0 failed. Android Release: 0 warnings, 0 errors.
- No fix cycle.
- The tests of a missing, damaged or older file are the same, and pass.
