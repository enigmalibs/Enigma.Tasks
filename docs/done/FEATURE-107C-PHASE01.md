# FEATURE-107C-PHASE01 — Lists open in place, like catalogs

**Run:** feature/2027-01-01-desktop-navigation

## Summary

On the desktop, *Open* shows a list inside *Lists*, with an arrow beside its name that goes back to all of them, as a
catalog does inside *Catalogs*. The *Checklist* page, its entry in the rail and its "no list open" state are gone. The
application starts where it was left: on the open list, or on all of them. No list opens by itself any more, neither at
the start nor at a refresh.

## Files touched

- Created: `src/Enigma.Tasks.Desktop/Views/Pages/ListsPageView.axaml` and `.axaml.cs`
- Modified, `src/Enigma.Tasks.Desktop`: `DependencyInjection/ServiceCollectionExtensions.cs`,
  `Navigation/ShellNavigation.cs`, `Navigation/ShellPage.cs`, `Resources/Strings.cs`, `Services/IListActions.cs`,
  `Services/LastListService.cs`, `Services/PickSession.cs`, `ViewModels/MainWindowViewModel.cs`, in `ViewModels/Pages`
  the `Card`, `CatalogEditor`, `CatalogsPage`, `ChecklistPage`, `ListCard`, `ListsPage` and `OverviewPage` ViewModels,
  `Views/Pages/ChecklistPageView.axaml`, `Views/Pages/OverviewPageView.axaml`
- Modified, comments only: `src/Enigma.Tasks.Core/Services/IActiveListService.cs`, `Settings/AppSettings.cs`
- Modified: `README.md`, and 13 files of `tests/Enigma.Tasks.Desktop.UnitTests`

## Decisions taken at build time

- `ListsPageViewModel` no longer navigates: opening a list is enough to show it, since the page is already there.
- `ChecklistPageView` and `OverviewPageView` are not registered any more: they are parts of a page, built by its XAML.
- `ChecklistPageView.axaml` lost the panel around its content, so nearly all its lines moved by two columns:
  `git diff -w` shows the 20 that changed.
- Without the bar that marked the open card, the cards' text starts 14 pixels further to the left.
- Documentation sweep: the README's *Lists* and *Catalogs* under *Using it on the desktop*, and its number of tests.

## Deviations & follow-ups

- None from the plan.
- `Ctrl+S` exports the open list, as before, and now does nothing on the cards, where no list is open any more.
- `Ctrl+E` and `Ctrl+Z` act once something in the list has the focus, as they did on the *Checklist* page and do in a
  catalog.

## Build/test evidence

- **Baseline of the run**, on the code of `740683f`: 0 warnings, 0 errors. 1180 tests (Core 589, Desktop 255, Mobile
  336), 1179 passed, 1 skipped (Windows only).
- After: 0 warnings, 0 errors. 1182 tests (Core 589, Desktop 257, Mobile 336), 1181 passed, the same 1 skipped.
- Three fix cycles, in the tests alone, two of which stopped at a missing `using`: nine tests expected the first list to
  open by itself, and one took the setting written on the way back to the cards for its own. The desktop's suite then
  passed six times in a row.
- New tests: back and forth between the cards and a list; a refresh on either; a list that is gone at a refresh; going
  back is remembered; another database opens no list, and the first one finds its own again. On the real window, in
  French: the rail stays on *Lists*, and the list is still open after a visit to the settings.
