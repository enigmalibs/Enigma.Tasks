# CODE-REVIEW-D60E-PHASE12 — [Medium] Desktop: one overview ViewModel

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The desktop's lists and catalogs pages share `OverviewPageViewModel`, and their cards share `CardViewModel`, as on the phone.
The four classes went from 311, 240, 151 and 104 lines to 125, 79, 31 and 27. Third and last part of SOLID-02.

## Files touched

- Created: `ViewModels/Pages/OverviewPageViewModel.cs`, `ViewModels/Pages/CardViewModel.cs` (desktop)
- Modified: `ListsPageViewModel.cs`, `CatalogsPageViewModel.cs`, `ListCardViewModel.cs`, `CatalogCardViewModel.cs`;
  `Views/Pages/ListsPageView.axaml`, `Views/Pages/CatalogsPageView.axaml`; desktop tests `ListsPageViewModelTests.cs`,
  `CatalogsPageViewModelTests.cs`, `FrenchRenderTests.cs`

## Decisions taken at build time

- The names are the phone's: `NewCommand`, `CanTick`, `SaveAsCatalogCommand`. A command that only one kind of card has is
  `null` on the other, so that one view can hide its button (PHASE14).
- When the open catalog is closed, its card is refreshed instead of all the cards being built again: `Refresh` re-reads
  the composition, which is what the rebuild was for.
- The bases are not shared between the two applications. Their dialogs, their navigation and what they can export differ.

## Deviations & follow-ups

- The lists page still takes six services: PHASE16.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 316 = 1004; 0 failed. No fix cycle
  needed.
- No test was added: the existing ones cover both pages, in both languages.
