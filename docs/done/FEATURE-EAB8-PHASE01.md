# FEATURE-EAB8-PHASE01 — Desktop: share a catalog, stop sharing, leave

**Run:** feature/2026-12-24-feature-eab8

## Summary

On the desktop, a catalog is shared like a list: *Share…*, *Stop sharing* and *Leave* in its menu, and a line on its
card that says who has it. The Catalogs page has a *Refresh* button. Where a catalog is chosen to pick from, somebody
else's says whose it is.

## Files touched

- Modified: `create-database.sql`, Core `SqliteDatabase.cs` (comments only); Desktop `Strings.cs`, `Messages.cs`,
  `ListCardViewModel.cs`, `CatalogCardViewModel.cs`, `CatalogsPageViewModel.cs`, `CatalogsPageView.axaml`,
  `PickItemsPageView.axaml`; tests `CatalogStoreTests.cs`, `CatalogsPageViewModelTests.cs`,
  `PickItemsPageViewModelTests.cs`, `ListsPageViewModelTests.cs`, `IconScaleTests.cs`; `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- In the selector, the name and the caption are in a grid rather than side by side, so that a long name is still cut
  with an ellipsis.
- The render check of the card and its menu is in `CatalogsPageViewModelTests`, which already draws that page.
- Documentation sweep: in the README, "every list in the database" became "everything in the database" in the paragraph
  about names not being passwords.

## Deviations & follow-ups

- `IconScaleTests` lists the icons of each page: the Catalogs page has one more. The plan had not foreseen it.
- Added to the plan's tests: a catalog that is open when its owner takes it back closes at the next refresh.
- Until PHASE02, the README's section speaks of catalogs without saying that the phone cannot share them yet.
- As the plan says, the question before an owner deletes something shared does not say that the others lose it too.
- Two people on a real PostgreSQL server: not tried, there is none here. The tests use two names over one SQLite file.

## Build/test evidence

- Baseline of the run, on the run branch before this phase: `dotnet build Enigma.Tasks.slnx` 0 warnings, 0 errors;
  808 tests (Core 384, Desktop 193, Mobile 231), 807 passed, 1 skipped (`DpapiSecretProtectorTests`, Windows only).
- Now: 0 warnings, 0 errors; 821 tests (Core 387, Desktop 203, Mobile 231), 820 passed, the same 1 skipped. The
  projects were run separately. One fix cycle: the icon count above.
- `git diff` on `create-database.sql` shows comment lines only, and `PostgresCreationScriptTests` passes untouched. The
  README no longer says that catalogs are not shared.
