# FEATURE-DBFB-PHASE02 — Hold and drag lists and catalogs

**Run:** feature/2026-12-26-phone-drag-reorder

## Summary

A list or a catalog that is held for as long as a long press takes is lifted, follows the finger, and goes where the line
shows. The page scrolls while the finger is near its top or its bottom. Taps, swipes and the ⋮ button are as before.

## Files touched

- Created: `src/Enigma.Tasks.Mobile/` — `Views/HoldDragRecognizer.cs`, `Views/ReorderArea.cs`,
  `ViewModels/IReorderTarget.cs`; tests — `tests/Enigma.Tasks.Mobile.UnitTests/ReorderRenderTests.cs`,
  `Infrastructure/Finger.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `ViewModels/Pages/ListsPageViewModel.cs`, `CatalogsPageViewModel.cs`,
  `Views/Pages/ListsPage.axaml`, `CatalogsPage.axaml`, `Themes/Styles.axaml`; `README.md`

## Decisions taken at build time

- An `ItemsControl` clips what leaves its bounds, which hid a card dragged past the last one. Seen on the emulator; inside
  a `ReorderArea` they no longer clip, and the page's scroller still does.
- The page only starts to scroll once the finger went 8 pixels towards the edge, so that a card lifted there stays put.
- The gaps are measured once, as the card is lifted. If the lists are read again during a drag, a drop can at worst be one
  place off, or do nothing when the list itself was replaced.
- The tests wait in a dispatcher frame: the pump of the headless fixture fires no timer, and a long press is one.
- Documentation sweep: *On Android* in the README, and its test count.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `FEATURE-DBFB-PHASE01.md`.
- 0 warnings, 0 errors. 942 tests (Core 400, Desktop 231, Mobile 311), 941 passed, 1 skipped (Windows only). No fix cycle
  on the suite.
- Emulator (Pixel 6, API 36, Release build): a list dragged up, and another from the top to the end of a list longer than
  the screen; the order kept after the application was stopped and started; a catalog dragged to the top; a swipe
  scrolled and a tap opened a list.
