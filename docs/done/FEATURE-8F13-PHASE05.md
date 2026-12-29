# FEATURE-8F13-PHASE05 — Phone: show the offline mode

**Run:** feature/2026-12-28-offline-mode

## Summary

While the remote database gives no answer, a strip at the top of every page that shows lists says so, with *Try again*. It
goes away by itself. *Try again* and *Refresh* give the reason when there is still no answer.

## Files touched

- Created: `src/Enigma.Tasks.Mobile/Views/OfflineStrip.axaml`, `OfflineStrip.axaml.cs`; tests — `OfflineRenderTests.cs`
- Modified, under `src/Enigma.Tasks.Mobile`: `Views/Pages/OverviewPage.axaml`, `ListPage.axaml`,
  `ChooseCatalogPage.axaml`, `PickItemsPage.axaml`, `ViewModels/ShellViewModel.cs`, `Services/ListActions.cs`,
  `CatalogActions.cs`, `IListActions.cs`, `Resources/Strings.cs`, `Themes/Styles.axaml`
- Modified: `README.md`; tests — `PaletteTests.cs`

## Decisions taken at build time

- At the top of the pages rather than above the tabs: there it takes part in the page's own layout, and neither the
  keyboard nor the snackbar has to know about it. The settings do not have it.
- The strip finds its state in the shell it is in, so that no page had to be given one more service.
- The strip does not give the reason, for want of room: the two buttons do. What happens by itself, such as the read when
  the application comes back to the foreground, only shows the strip.
- The button has the text's colour: the accent is hard to read on the strip in the dark theme.

## Deviations & follow-ups

- Not tried on a phone or an emulator: the pages were laid out, tapped and drawn on the headless platform.

## Build/test evidence

- Baseline: see `FEATURE-8F13-PHASE01.md`.
- 0 warnings, 0 errors. 1165 tests (Core 588, Desktop 241, Mobile 336), 1164 passed, 1 skipped (Windows only). No fix
  cycle.
- Android project, Release: 0 warnings, 0 errors.
- Tests added: 7 — six pages at three sizes in two languages, nothing shown online, *Try again* with and without an
  answer, *Refresh* on both pages. Both themes were also looked at, as pictures.
