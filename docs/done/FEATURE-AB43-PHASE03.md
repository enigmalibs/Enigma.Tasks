# FEATURE-AB43-PHASE03 — Save as & add from a catalog

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

*Save as catalog* in a list's ⋮ menu copies it into a catalog without its ticks. *Add from a catalog…*
on the open list opens the pick page on that list. The desktop now does with catalogs what the phone
does.

## Files touched

- Modified: Desktop `Services/` (`ICatalogActions`, `CatalogActions`, `IListEditor`, `ListEditor`,
  `CatalogEditor`, `IPickSession`, `PickSession`, `ListActions`), the pick page's ViewModels and view,
  the checklist and Lists pages, `Resources/`; `README.md`, `RELEASENOTES.md`; tests

## Decisions taken at build time

- Items the list already holds are ticked, locked and captioned, and left out of the counts and of the
  category's box.
- The items go to the list the picking started from, even if a file dropped on the window opened
  another one meanwhile.
- The catalog stays closed after *Save as catalog*: the message says where it went, and the user stays
  on the Lists page.

## Deviations & follow-ups

- Adding from a catalog cannot be undone with `Ctrl+Z`, which only ever restores a deletion.
- README and release notes describe the feature, as planned; the README's test count follows.

## Build/test evidence

- 0 warnings; Core 173, Desktop 104 (+3), Mobile 165 = 442; 0 failed. Baseline: see `FEATURE-2B3B.md`.
- The pick page and the list after adding were rendered to images and looked at. The real application
  started on an empty scratch profile and created its database.
