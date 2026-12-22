# FEATURE-AB43-PHASE02 — New list from a catalog

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

A pick page makes a list out of a catalog's items. It is reached from the Lists page's header and from
each card of the Catalogs page, which starts it on that catalog.

## Files touched

- Created: Desktop `Services/{IPickSession,PickSession}.cs`,
  `ViewModels/Pages/{PickItemsPageViewModel,PickCategoryViewModel,PickItemViewModel}.cs`,
  `Views/Pages/PickItemsPageView.axaml(.cs)`; `PickItemsPageViewModelTests.cs`
- Modified: navigation, DI, `IListActions`/`ListActions` (`AddAsync`), the Lists and Catalogs pages,
  `Themes/Styles.axaml`, `Resources/`, tests

## Decisions taken at build time

- One page with a catalog selector, where the phone has two pages: a window has the room.
- The page is not in the rail; no rail entry is selected while it shows. Leaving it by the rail keeps
  nothing, and the next visit starts afresh.
- The suggested name follows the catalog until another is typed.

## Deviations & follow-ups

- README (freshness sweep): the test count.

## Build/test evidence

- 0 warnings; Core 173, Desktop 101 (+7), Mobile 165; 0 failed. Baseline: see `FEATURE-2B3B.md`.
- One test drives the real navigation service in and out of the page twice; another clicks the drawn
  three-state box. The page was rendered to an image and looked at.
