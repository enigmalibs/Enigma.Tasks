# FEATURE-107C-PHASE02 — Small navigation rail

**Run:** feature/2027-01-01-desktop-navigation

## Summary

The navigation on the left is the narrow bar of Enigma.TextEditor: 44 wide instead of 96, an icon of 20 per page and no
label. The name is the tooltip and what a screen reader says, and follows the language. *Lists* has the phone's icon.

## Files touched

- Modified: `src/Enigma.Tasks.Desktop/Views/MainWindow.axaml`, `Navigation/ShellNavigation.cs`,
  `ViewModels/Pages/ListsPageViewModel.cs`, `README.md`, `docs/done/FEATURE-107C-PHASE01.md`
- Modified, tests: `tests/Enigma.Tasks.Desktop.UnitTests/ShellRenderTests.cs`

## Decisions taken at build time

- The entries' theme is copied from Enigma.TextEditor's window, value for value. Both applications use the same control
  library, which offers no small rail of its own.
- That the names follow the language needs no test of its own: `ChoosingALanguage_ChangesEverythingAtOnce…` finds them in
  the rail, where the tooltips and the accessible names are now all there is.
- Documentation sweep: the README's number of tests.

## Deviations & follow-ups

- None from the plan. The number of fix cycles in PHASE01's record is corrected here.
- The same theme is now in two applications. A small rail in `Enigma.Avalonia.Desktop` would serve both.

## Build/test evidence

- The run's baseline is in `docs/done/FEATURE-107C-PHASE01.md`.
- 0 warnings, 0 errors. 1183 tests (Core 589, Desktop 258, Mobile 336), 1182 passed, 1 skipped (Windows only). No fix
  cycle.
- New test, on the real window: the rail's width, the three entries and where they are, one icon of 20 and no text in
  each, the tooltip and the accessible name.
- The four pages, drawn and looked at: in English and Dark at 1100 × 700, in French and Light at 640 × 480.
