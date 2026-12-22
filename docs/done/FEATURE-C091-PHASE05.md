# FEATURE-C091-PHASE05 — Phone remote database page

**Run:** feature/2026-12-22-feature-c091

## Summary

The phone has a *Remote database* page, opened from Settings, with the desktop card's form: paste, fill
in, test, save, remove. The Android head can now add its own services to the container.

## Files touched

- Created: Mobile `ViewModels/Pages/RemoteDatabasePageViewModel.cs`,
  `Views/Pages/RemoteDatabasePage.axaml` and `.axaml.cs`; `RemoteDatabasePageViewModelTests.cs`,
  `RemoteDatabaseRenderTests.cs`
- Modified: Mobile `App.axaml.cs`, `Navigation/` (`ShellPage`, `ContainerPageFactory`),
  `SettingsPageViewModel.cs`, `SettingsPage.axaml` and `.axaml.cs`, `Themes/Styles.axaml`,
  `Resources/Strings.cs`, `ServiceCollectionExtensions.cs`; `README.md` (test count); the mobile suite's
  project file, `CompositionRootTests.cs`, `SettingsPageViewModelTests.cs`

## Decisions taken at build time

- The paste box and the password are marked sensitive, so the keyboard does not learn them; the database,
  user name and parameters are not capitalised.
- A removal whose password could not be deleted says so, and still goes back: the connection is gone.
- The desktop's form and this one stay two classes, as planned: they differ in every outcome they report.

## Deviations & follow-ups

- Until PHASE06, the phone says the password will be asked again, as the plan expects.
- Found, not fixed: `HeadlessAvaloniaFixture.Run<TResult>` calls itself without end, in both suites (its
  inner lambda binds to the same overload). No test uses it; a new one that does aborts the whole suite.

## Build/test evidence

- 0 warnings; Core 238, Desktop 133 (1 skipped: Windows only), Mobile 179 (+14) = 550; 0 failed, after one
  fix cycle (a new test used the fixture overload above). Baseline: see `FEATURE-C091-PHASE01.md`.
- The page was rendered to an image at a phone's width and looked at.
