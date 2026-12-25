# FEATURE-AB63-PHASE01 — Three tabs, each with its pages

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

The phone has a bar at the bottom of the screen: Lists, Catalogs, Settings. Each tab has its own pages and keeps its
place while another one is shown. Back closes a dialog, then the page, then goes to the Lists tab, then leaves the
application. Changing database closes what was open in the other tabs, which came from the database just left.

## Files touched

- Created: `src/Enigma.Tasks.Mobile/Navigation/` — `ShellTab.cs`, `ShellTabbedPage.cs`; tests —
  `ShellTabsRenderTests.cs`, `Infrastructure/ShellViewExtensions.cs`
- Deleted: `src/Enigma.Tasks.Mobile/Navigation/ShellNavigationPage.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `Navigation/INavigationService.cs`, `NavigationService.cs`, `ShellPage.cs`,
  `Services/DatabaseSwitcher.cs`, `PickSession.cs`, `ViewModels/ShellViewModel.cs`,
  `ViewModels/Pages/RemoteDatabasePageViewModel.cs`, `Views/ShellView.axaml`, `Themes/Styles.axaml`, `Theme.axaml`; the
  tests that looked for the single stack; `README.md`

## Decisions taken at build time

- `ShellTabbedPage` does not take the focus, as `TabbedPage` does: a tap beside a text box closed the keyboard.
- It also corrects `TabbedPage`, which avoids a camera cutout twice on a phone held sideways, once around the tabs and
  once in the page.
- A tab that is not shown goes back without a transition. Going to its first page before there is a screen does nothing.
- When an open catalog is gone, the Catalogs tab goes back to its first page, instead of the application going to Lists.
- The bar is coloured with the keys `TabbedPage`'s theme reads, in `Theme.axaml`, as the check boxes are.
- Documentation sweep: the README's test count, which was three behind.

## Deviations & follow-ups

- Catalogs and Settings are still in the Lists page's ⋮ menu: PHASE02.

## Build/test evidence

- **Baseline of the run** (`ddbb7e5`): 0 warnings, 0 errors. 851 tests (Core 387, Desktop 222, Mobile 242), 850 passed,
  1 skipped (Windows only).
- After: 0 warnings, 0 errors. 864 tests (Mobile 255), 863 passed, the same 1 skipped. Two fix cycles.
- Emulator (API 36), a Release build over 3.0.1: the three tabs, an open list kept while looking at another tab, Back
  from Settings to Lists and then out, and the phone held sideways with its cutout.
