# CODE-REVIEW-D60E-PHASE13 — [Medium] Phone: one view per role

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The phone has two views where it had four near-copies: `OverviewPage` for every list and every catalog, `ListPage` for the
one that is open. What only one of the two shows is hidden on the other by a binding. First part of XAML-01.

## Files touched

- Created: `Views/Pages/OverviewPage.axaml(.cs)`, `Views/Pages/ListPage.axaml(.cs)` (phone)
- Deleted: `Views/Pages/ListsPage`, `CatalogsPage`, `ChecklistPage`, `CatalogPage` (`.axaml`, `.axaml.cs`)
- Modified: the six page ViewModels of PHASE10 and PHASE11, `CategoryCardViewModel.cs`, `IListEditorPage.cs`;
  `ContainerPageFactory.cs`, `ServiceCollectionExtensions.cs`, `Resources/Strings.cs`; the phone's render tests

## Decisions taken at build time

- The wording comes from the ViewModel (`Title`, `NewLabel`, `EmptyHint`…), as does the icon of the empty state.
- "+" is two buttons, of which one shows: a button that has a flyout always opens it, and a new catalog has nothing to ask.
- A row holds both the tick box and the plain text, and hides one. A hidden control is not laid out, and no template is
  built for it.
- `CategoryCardViewModel` has one `DetailText`, "3 / 18" or "18", instead of a text and a count.

## Deviations & follow-ups

- A shared catalog's card has 10 pixels between its name and "Shared with…", like a list's card. It had 6.
- The tests tell the pages apart by their ViewModel, since the view no longer says which one it is.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 317 = 1005; 0 failed. No fix cycle
  needed.
- Android head: Release build, 0 warnings.
- New test: the menus of a catalog, of its page and of its categories offer nothing about ticks or other catalogs.
