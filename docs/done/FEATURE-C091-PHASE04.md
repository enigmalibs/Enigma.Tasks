# FEATURE-C091-PHASE04 — Desktop settings card

**Run:** feature/2026-12-22-feature-c091

## Summary

The desktop's Settings page has a *Remote database* card: paste a connection string or type the fields,
test the connection, save it, remove it.

## Files touched

- Created: Desktop `ViewModels/Pages/RemoteDatabaseViewModel.cs`; `RemoteDatabaseViewModelTests.cs`
- Modified: Desktop `SettingsPageViewModel.cs`, `SettingsPageView.axaml`, `Resources/`,
  `ServiceCollectionExtensions.cs`; `README.md`, `RELEASENOTES.md`; the desktop suite's `TempApp.cs`,
  project file, `CompositionRootTests.cs`, `SettingsPageViewModelTests.cs`, `UiThreadAffinityTests.cs`

## Decisions taken at build time

- An outcome is shown without waiting for its bar to be closed; waiting would keep the form disabled.
- Without a saved connection, and after a removal, the port box holds 5432 rather than nothing.
- After a save the fields show what was saved, with surrounding spaces gone.
- A settings file that cannot be written is reported as *Connection not saved*.
- The paste box needed an accessible name the plan did not list: *Connection string*.
- The suite links Core's two test doubles instead of copying them.

## Deviations & follow-ups

- To check by hand, not run (it needs a Neon account and writes to the user's keyring): paste Neon's
  string, *Fill in*, *Test connection* answers `Connected to PostgreSQL …`, save, restart, test again
  without retyping; then PHASE03's `secret-tool lookup`.

## Build/test evidence

- 0 warnings; Core 238, Desktop 133 (+13, 1 skipped: Windows only), Mobile 165 = 536; 0 failed, after one
  fix cycle (the fields kept their surrounding spaces after a save). Baseline: see
  `FEATURE-C091-PHASE01.md`.
- The card was rendered to an image in a 640-pixel window, the narrowest allowed, and looked at.
