# CODE-REVIEW-D60E-PHASE22 — [Low] Register what services create

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The catalogs' save scheduler and the desktop's page factory come from the container, where a service created them itself.
Fixes SOLID-07.

## Files touched

- Created: desktop `Navigation/IPageFactory.cs`; Core tests `CompositionTests.cs`
- Modified: Core `Services/ActiveCatalogService.cs`, the registrations; desktop `Navigation/ContainerPageFactory.cs`,
  `ShellNavigation.cs`, the registrations; Core tests `Infrastructure/TempCore.cs`; desktop tests
  `Infrastructure/TempApp.cs`

## Decisions taken at build time

- The key is `ListKind.Catalog`, which the storage already tells the two kinds apart with. The lists' scheduler stays the
  one without a key.
- `ShellNavigation` no longer takes the whole container: the page factory also builds the one page that is not in the
  rail.
- The desktop's `IPageFactory` is an interface, like the phone's. They stay two, since the pages are of different types.

## Deviations & follow-ups

- The catalogs' scheduler now goes by the injected clock too, which PHASE17 had left open.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 463, Desktop 232 (1 skipped: Windows only), Mobile 318 = 1013; 0 failed. No fix cycle
  needed.
- Tests added: a changed catalog is written as a catalog by a scheduler of its own; the container disposes of both.
