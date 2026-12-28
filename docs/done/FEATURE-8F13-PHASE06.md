# FEATURE-8F13-PHASE06 — Desktop: show the offline mode

**Run:** feature/2026-12-28-offline-mode

## Summary

While the remote database gives no answer, a strip above the page says so, with the reason and *Try again*. It goes away
by itself. *Try again*, `F5` and the arrows of the pages say so too when there is still no answer.

## Files touched

- Created: tests — `OfflineRenderTests.cs`
- Modified, under `src/Enigma.Tasks.Desktop`: `Views/MainWindow.axaml`, `ViewModels/MainWindowViewModel.cs`,
  `Services/ListActions.cs`, `CatalogActions.cs`, `IListActions.cs`, `Resources/Strings.cs`, `Messages.cs`,
  `Themes/Styles.axaml`
- Modified: `README.md`; tests — `ShellRenderTests.cs`

## Decisions taken at build time

- One strip in the window rather than one per page: the settings have it too, which is where a refused password is
  corrected.
- *Try again* is `F5`'s command: there is one thing to do, and one way to report it.
- The strip's texts are bound to the window's ViewModel, because the window is not built again when the language changes.
- When the application asks by itself, at the start and every 30 seconds, only the strip shows.

## Deviations & follow-ups

- The reason stays in the language it was given in until the server is asked again.
- Not tried against a real server: see `FEATURE-8F13-PHASE03.md`.

## Build/test evidence

- Baseline: see `FEATURE-8F13-PHASE01.md`.
- 0 warnings, 0 errors. 1172 tests (Core 588, Desktop 248, Mobile 336), 1171 passed, 1 skipped (Windows only). No fix
  cycle.
- Tests added: 7 — the smallest window and the usual one, in two languages, nothing shown online, *Try again* with and
  without an answer, one message for the page's arrows, a change of language. Both themes were also looked at, as pictures.
