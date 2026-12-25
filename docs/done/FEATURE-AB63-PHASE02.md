# FEATURE-AB63-PHASE02 — Lighter menus, tap again to go back

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

A tap on the tab that is shown goes back to its first page. The Lists page's ⋮ menu is gone: it repeated two of the
tabs, and the third thing it held, *Import lists*, is a button of the top bar, as on the Catalogs page.

## Files touched

- Modified: `src/Enigma.Tasks.Mobile/` — `Navigation/ShellTabbedPage.cs`, `ViewModels/Pages/ListsPageViewModel.cs`,
  `Views/Pages/ListsPage.axaml`; tests — `ShellTabsRenderTests.cs`, `CatalogRenderTests.cs`, `ListsPageViewModelTests.cs`
  and those that opened a page with the commands removed; `README.md`, `docs/RELEASE-ANDROID.md`

## Decisions taken at build time

- Two quick taps on another tab arrive as a tap and a double tap. The second counts as a tap on the tab shown, so it
  goes back to its first page.
- The tests open the main pages with `INavigationService.PushAsync`, which selects the tab.
- Documentation sweep: *On Android* in the README, its test count, and the step of `RELEASE-ANDROID.md` that imports
  lists from the ⋮ menu.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 866 (Core 387, Desktop 222, Mobile 257), 865 passed, the same 1 skipped. Two
  fix cycles: the double tap, then the setup of its test.
- Emulator (API 36): a tap on *Lists* from an open list shows the lists.
