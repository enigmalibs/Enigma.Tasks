# CODE-REVIEW-D60E-PHASE34 — [Low] Update collections in place

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The desktop's cards and rows follow their lists in place, as the phone's do: a move, a drop, an undo or a refresh keeps
the ViewModels of what is still there, with their controls, their focus and a rename that is not finished. Fixes
PERF-01.

## Files touched

- Moved: `src/Enigma.Tasks.Mobile/ViewModels/ObservableCollectionExtensions.cs` to
  `src/Enigma.Tasks.Core/Services/ObservableCollectionExtensions.cs`
- Modified, desktop, under `ViewModels/Pages`: `OverviewPageViewModel.cs`, `ListsPageViewModel.cs`,
  `CatalogsPageViewModel.cs`, `ChecklistPageViewModel.cs`, `CategoryCardViewModel.cs`, `PickItemsPageViewModel.cs`
- Modified, phone, under `ViewModels/Pages`: the `using` of the three ViewModels that call it
- Created: `tests/Enigma.Tasks.Core.UnitTests/ObservableCollectionExtensionsTests.cs`
- Modified, tests: `ChecklistPageViewModelTests.cs`, `ListsPageViewModelTests.cs` of the desktop

## Decisions taken at build time

- `SyncWith` first removes what is gone. It used to push it to the end, moving every row behind it by one place; the
  phone gains from it when an item is deleted.
- What is still there is what is the same object, as on the phone. A list somebody else has changed is read into new
  objects, so its cards are new.
- `Rebuild` is called `Sync`, as on the phone, and is private to the checklist page: only a test called it.

## Deviations & follow-ups

- `PickItemsPageViewModel` does not use `SyncWith`. Each visit and each catalog starts with nothing picked, so there
  is nothing to keep: the page now replaces its cards as a whole, which tells the view once instead of once per card.
- The phone's pick page still clears and refills its cards. The review does not name it.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 496, Desktop 240 (1 skipped: Windows only), Mobile 327 = 1063; 0 failed.
- No fix cycle.
- Tests added: what each kind of change does to a collection, change by change; a move, a drop and an undo keep the
  other cards and rows; an unfinished rename survives a refresh and a move.
- `FoldingACard_IsRememberedForThatList` opens the list again: a kept card would remember its fold by itself.
