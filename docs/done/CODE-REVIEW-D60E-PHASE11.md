# CODE-REVIEW-D60E-PHASE11 — [Medium] Phone: one page ViewModel

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The phone's Checklist and catalog pages share `ListPageViewModel`: cards, folding, reordering, adding a category, renaming,
exporting. They were 299 and 223 lines and are 49 and 42; what is left says whether the items can be ticked, and gives the
wording. Second part of SOLID-02.

## Files touched

- Created: `ViewModels/Pages/ListPageViewModel.cs` (phone)
- Modified: `ChecklistPageViewModel.cs`, `CatalogPageViewModel.cs`; `Views/Pages/ChecklistPage.axaml`,
  `Views/Pages/CatalogPage.axaml`; phone tests `ChecklistPageViewModelTests.cs`, `CatalogPageViewModelTests.cs`,
  `FrenchRenderTests.cs`

## Decisions taken at build time

- `RenameListCommand` and `RenameCatalogCommand` are both `RenameCommand`, so that one view can bind to either page
  (PHASE13).
- `IListEditorPage` stays: the cards and rows still see only the part of the page they need.
- A catalog computes a progress that it does not show. It costs one count per change, and saves an override.

## Deviations & follow-ups

- `EditCommand` is gone. Only tests ran it; the button binds `IsEditing`. Its test now checks what `IsEditing` becomes when
  another list is opened.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 316 = 1004; 0 failed.
- One fix cycle, in a test: the new one expected edit mode to end when the same list is opened again, which was never so.
