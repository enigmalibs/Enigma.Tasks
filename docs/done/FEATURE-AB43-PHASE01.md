# FEATURE-AB43-PHASE01 — Catalogs page & editor

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

The desktop has catalogs: a Catalogs entry in the rail with a card each, and an editor for the open
one. They are in the same database as the lists, and in the same file format.

## Files touched

- Created: Desktop `Services/{IActiveCatalogService,ActiveCatalogService,ICatalogActions,CatalogActions,ICatalogEditor,CatalogEditor}.cs`,
  `ViewModels/Pages/{CatalogsPageViewModel,CatalogCardViewModel,CatalogEditorViewModel}.cs`,
  `Views/Pages/CatalogsPageView.axaml(.cs)`; `CatalogsPageViewModelTests.cs`
- Modified: the list services and checklist page they derive from, navigation, DI, `App.axaml.cs`,
  `MainWindowViewModel.cs`, `Resources/`; tests

## Decisions taken at build time

- The open catalog's editor takes the Catalogs page over, with a back arrow, instead of a page of its
  own: the rail lists places, and an open catalog is not one.
- The editor is the checklist page's view and ViewModel with `CanTick` off, so renaming, dragging and
  undo are the same code.
- The window's shortcuts (`Ctrl+N`, `Ctrl+O`, `Ctrl+S`) and files dropped on it still concern lists,
  whatever the page.
- The file dialogs' titles no longer say "list", since they serve both.
- `MainWindowViewModel` takes a sixth collaborator: catalogs are loaded, and their failed saves
  reported, where the lists' are.

## Deviations & follow-ups

- No *Paste* on the Catalogs page: paste a list, then save it as a catalog (PHASE03).
- README (freshness sweep): the test count.

## Build/test evidence

- 0 warnings; Core 173, Desktop 94 (+9), Mobile 165; 0 failed. Baseline: see `FEATURE-2B3B.md`.
- The page and the editor were rendered to images and looked at.
