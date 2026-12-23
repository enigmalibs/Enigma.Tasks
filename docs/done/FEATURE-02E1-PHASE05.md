# FEATURE-02E1-PHASE05 — Reload a list changed elsewhere

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

When a save is refused because somebody else changed or deleted the list, both applications read the lists again
and say why, instead of failing again at every change. The phone keeps the open list open, and leaves its page
when the list is gone.

## Files touched

- Created: `Services/ActiveListServiceExtensions.cs` in both applications; `ListChangedElsewhereTests.cs` (Mobile)
- Modified, Desktop: `Resources/Strings.cs`, `Resources/Messages.cs`, `Services/ListActions.cs`,
  `ViewModels/MainWindowViewModel.cs`; tests `MainWindowViewModelTests.cs`, `Infrastructure/TempApp.cs`
- Modified, Mobile: `Navigation/INavigationService.cs`, `NavigationService.cs`, `Resources/Strings.cs`,
  `Services/ActiveListService.cs`, `IActiveListService.cs`, `ListActions.cs`, `ViewModels/ShellViewModel.cs`; tests
  `ActiveListServiceTests.cs`, `ShellRenderTests.cs`, `Infrastructure/TempApp.cs`
- `README.md` (test count)

## Decisions taken at build time

- The reload lives in one extension method per application, `ReloadAfterAsync`, called from the four places the plan
  names.
- Waiting saves are written before the reload. A list read before its own save would look changed by somebody else at
  its next change.
- When the reload itself fails, the message leaves out "The lists were read again.", which would be false.

## Deviations & follow-ups

- `ResetToAsync(ShellPage.Lists)`, which the plan calls, would have shown a second Lists page above the first: that page
  is the root. `NavigationService` now goes back to the root for it, with a test in the real shell.
- The phone's tests of the shell are in a class of their own, `ListChangedElsewhereTests`, not in `ShellViewModelTests`:
  they need the headless dispatcher.
- On the desktop, a refused save in a catalog brings back the cards of the Catalogs page: every reload closes the open
  catalog. Keeping it open contradicts an existing test, so it was left as it is.
- On the phone, renaming a list from its own page after somebody deleted it says so but leaves the page empty; Back
  leaves it. The actions have no navigation.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 667 (Core 332, Desktop 145, Mobile 190), 666 passed, the same 1 skipped.
- One fix cycle: an attempt to keep the desktop's open catalog open failed `Edits_AreThereAfterARestart`; it was removed.
- New tests: a list changed through a second repository is read again, stays open and can be saved; one deleted there
  leaves its page on the phone; a refused rename reads again too; a failed reload does not claim to have worked.
