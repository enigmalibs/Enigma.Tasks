# FEATURE-EAB8-PHASE02 — Phone: share a catalog, stop sharing, leave

**Run:** feature/2026-12-24-feature-eab8

## Summary

The phone does what the desktop does since PHASE01: *Share…*, *Stop sharing* and *Leave* in a catalog's menu, a line on
the card that says who has it, *Refresh* on the Catalogs page, and `Shared by Anna` where a catalog is chosen for a list.

## Files touched

- Modified: Mobile `Strings.cs`, `ListActions.cs`, `ListCardViewModel.cs`, `CatalogCardViewModel.cs`,
  `CatalogChoiceViewModel.cs`, `CatalogsPageViewModel.cs`, `CatalogsPage.axaml`, `ChooseCatalogPage.axaml`; tests
  `CatalogsPageViewModelTests.cs`, `NewListFromCatalogTests.cs`, `SharedListRenderTests.cs`,
  `ListsPageViewModelTests.cs`, `ListActionsTests.cs`; `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- *Refresh* is the last button of the Catalogs page's top bar, after *Import* and *+*. The plan said "first, as on the
  Lists page", but there it comes after those two: the order of the Lists page was kept.
- The render tests' reading of a caption and of a menu became two helpers, used for lists and for catalogs.
- Documentation sweep: the README's sentence on a list made from a shared catalog, written in PHASE01, now says that it
  is shared with nobody to begin with, since its owner may share it.

## Deviations & follow-ups

- The place of *Refresh*, above.
- As the plan says, two sentences were left alone: the question before a deletion does not say that the others lose a
  shared catalog too, and it says "removed from this phone" even for the remote database.
- **To try on two phones** with a real PostgreSQL server: sharing a catalog, changing it on both sides, stopping.

## Build/test evidence

- Baseline of the run: see `FEATURE-EAB8-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 829 (Core 387, Desktop 203, Mobile 239), 828 passed, the same 1 skipped. The
  projects were run separately. No fix cycle. `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors.
- New tests: sharing, stopping and leaving a catalog seen from both phones; an unknown name; a server that fails; the
  chooser with two catalogs of the same name; the card, its menu and the top bar in both themes, for the owner before
  and after sharing and for the other person; the chooser on screen.
