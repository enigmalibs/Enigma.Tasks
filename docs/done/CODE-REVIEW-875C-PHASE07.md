# CODE-REVIEW-875C-PHASE07 — [Low] Forget typed secrets on leaving

**Run:** review/2026-12-22-code-review-875c

## Summary

Leaving the page empties the password and the connection string on both platforms, and nothing else. The forms
live as long as the application, so what was typed and never saved used to wait there for the next visit.
Closes SEC-07.

## Files touched

- Modified: `RemoteDatabaseViewModel.cs`, `SettingsPageViewModel.cs` (desktop);
  `RemoteDatabasePageViewModel.cs`, `RemoteDatabasePage.axaml.cs` (phone); `ShellRenderTests.cs` (desktop),
  `RemoteDatabaseRenderTests.cs` (phone)

## Decisions taken at build time

- The method is `ForgetTypedSecrets`, which clearing the form after a removal now uses as well.
- Both tests go through the real shell rather than calling the method, since what matters is that leaving
  the page reaches it.

## Deviations & follow-ups

- When Android destroys the activity in the background, the page is rebuilt and the two boxes are empty: the
  old page left its tree. The other fields are kept.
- The documentation sweep found nothing stale.

## Build/test evidence

- Solution: 0 warnings; Core 289, Desktop 142 (1 skipped: Windows only), Mobile 184 = 615; 0 failed.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings. One fix cycle (a missing `using` in a test).
  Baseline: see `CODE-REVIEW-875C-PHASE01.md`.
- On an emulator (API 36, started read-only), with the Release `.apk`: a typed password and a typed connection
  string are still there after opening Android's Settings application and coming back to the same process;
  after *Back* and reopening the page both are empty, and the host is as it was.
