# CODE-REVIEW-D60E-PHASE15 — [Medium] Split the checklist ViewModel

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The desktop's drag state is a class of its own, `ReorderDrag`, owned by `ChecklistPageViewModel`, which goes from 765 lines
to 580. The page changes a list only through `IListEditor`. Closes SOLID-04.

## Files touched

- Created: `ViewModels/Pages/ReorderDrag.cs` (desktop)
- Modified: `ChecklistPageViewModel.cs`, `CategoryCardViewModel.cs`, `ItemRowViewModel.cs`;
  `Views/Pages/ChecklistPageView.axaml.cs`; desktop tests `ChecklistPageViewModelTests.cs`; `README.md` (number of tests)

## Decisions taken at build time

- `ReorderDrag` knows the editor and the page's cards, and nothing of the open list: where a row or a card is, the cards
  say it already.
- The page builds it itself. It is the page's own state, like its cards, and not a service.
- It raises `Moved` when a drop changed something, and the page builds its cards again, as it did.

## Deviations & follow-ups

- Step 2 of the phase, ticking and dropping through `IListEditor`, was done in PHASE09.
- `BeginDragCommand` is gone from the cards and the rows. Nothing was bound to it: the view starts the drag itself.
- `ListOperations.Locate` is still called, to know whether a row can move up or down. That reads the list.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 317 = 1005; 0 failed. No fix cycle
  needed.
- No test was added: the eight drag tests drive the new class.
