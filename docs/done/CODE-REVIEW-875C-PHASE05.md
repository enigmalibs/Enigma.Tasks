# CODE-REVIEW-875C-PHASE05 — [Medium] Mask the pasted string

**Run:** review/2026-12-22-code-review-875c

## Summary

The connection string box is masked on the desktop and on the phone, as the password box is: the string holds
the password. Pasting still works, copying out of it does not. Closes SEC-05.

## Files touched

- Modified: `src/Enigma.Tasks.Desktop/Views/Pages/SettingsPageView.axaml`,
  `src/Enigma.Tasks.Mobile/Views/Pages/RemoteDatabasePage.axaml`; `RemoteDatabaseViewModelTests.cs` (desktop),
  `RemoteDatabaseRenderTests.cs` (phone)

## Decisions taken at build time

- The render tests paste through the headless clipboard instead of setting the view model's text.

## Deviations & follow-ups

- None. The documentation sweep found nothing stale.

## Build/test evidence

- Solution: 0 warnings; Core 288, Desktop 141 (1 skipped: Windows only), Mobile 183 = 612; 0 failed. One fix
  cycle (missing `using` lines in the tests). Baseline: see `CODE-REVIEW-875C-PHASE01.md`.
- Both render tests now check that exactly the two boxes holding a secret are masked, that a pasted string
  reaches the fields through *Fill in*, and that the box refuses to copy.
