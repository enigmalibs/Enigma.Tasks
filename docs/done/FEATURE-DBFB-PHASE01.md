# FEATURE-DBFB-PHASE01 — Lists and catalogs in your own order

**Run:** feature/2026-12-26-phone-drag-reorder

## Summary

On the phone, lists and catalogs can be moved up and down from their ⋮ menu. They are sorted by name until one is moved;
from then on they keep the order they were given, and a new one goes last. The order is in the phone's settings.

## Files touched

- Created: tests — `tests/Enigma.Tasks.Mobile.UnitTests/ListOrderTests.cs`
- Modified: `src/Enigma.Tasks.Core/Settings/AppSettings.cs`; `src/Enigma.Tasks.Mobile/` —
  `Services/IActiveListService.cs`, `ActiveListService.cs`, `ActiveCatalogService.cs`,
  `ViewModels/Pages/ListsPageViewModel.cs`, `ListCardViewModel.cs`, `CatalogsPageViewModel.cs`,
  `CatalogCardViewModel.cs`, `ChooseCatalogPageViewModel.cs`, `Views/Pages/ListsPage.axaml`, `CatalogsPage.axaml`;
  tests — `SettingsServiceTests.cs`, `AddFromCatalogRenderTests.cs`, `SharedListRenderTests.cs`; `README.md`

## Decisions taken at build time

- The write of the settings is not waited for, as for the desktop's folded cards: the list is already at its place. A
  write that fails is not reported, and the order is then the former one at the next start.
- The identity of a deleted list stays in the settings: it could also be one of the other database, or one that somebody
  stopped sharing and may share again.
- Documentation sweep: *On Android* in the README, and its test count.

## Deviations & follow-ups

- The desktop writes the new setting too, always empty: both applications share the settings' format.

## Build/test evidence

- **Baseline of the run** (`055095e`): 0 warnings, 0 errors. 915 tests (Core 399, Desktop 231, Mobile 285), 914 passed,
  1 skipped (Windows only).
- After: 0 warnings, 0 errors. 931 tests (Core 400, Desktop 231, Mobile 300), 930 passed, the same 1 skipped. One fix
  cycle: the analyzer asked for a cancellation token in the new tests.
