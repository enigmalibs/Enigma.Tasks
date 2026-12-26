# FEATURE-DBFB-PHASE03 — Hold and drag categories and items

**Run:** feature/2026-12-26-phone-drag-reorder

## Summary

In a catalog, and in a list while it is being edited, a category is held and dragged by its heading, and an item by its
row, also into another category. The cards fold to their headings while a category moves, and open again where it was
dropped. Out of edit mode a list is as before.

## Files touched

- Created: tests — `tests/Enigma.Tasks.Mobile.UnitTests/ReorderCategoriesRenderTests.cs`,
  `Infrastructure/ReorderExtensions.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `Views/ReorderArea.cs`, `Views/Pages/ChecklistPage.axaml`, `CatalogPage.axaml`,
  `Themes/Styles.axaml`, `ViewModels/IReorderTarget.cs`, `ViewModels/Pages/CategoryCardViewModel.cs`,
  `ChecklistPageViewModel.cs`, `CatalogPageViewModel.cs`, `Services/IListEditor.cs`, `ListEditor.cs`; tests —
  `ReorderRenderTests.cs`; `README.md`

## Decisions taken at build time

- The held heading stays exactly where it was while the cards fold. The folded page can be too short for that, so it is
  made longer for the time of the drag. Without it, a category that was held and let go moved: a test found that.
- Letting go without moving anything, or losing the finger, scrolls the page back to where it was.
- The caret of a card says what it is, folded or not, and does not change while it makes room. Nothing is written to the
  settings.
- The whole of a folded card stands for the end of its category.
- Documentation sweep: *On Android* in the README, and its test count.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `FEATURE-DBFB-PHASE01.md`.
- 0 warnings, 0 errors. 955 tests (Core 400, Desktop 231, Mobile 324), 954 passed, 1 skipped (Windows only). The whole
  suite passed at its first run; the failure told above, and an assertion that was too strict, came from running the new
  tests alone before it.
- Emulator (Pixel 6, API 36, Release build), on the 94-item reference list: the last category to the top in one gesture;
  an item within its category and into another one; out of edit mode, a row held and released changed its tick; an item
  of a catalog moved. The database held the same afterwards.
