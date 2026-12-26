# CODE-REVIEW-D60E-PHASE10 — [Medium] Phone: one overview ViewModel

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The Lists and Catalogs pages of the phone share `OverviewPageViewModel`, and their cards share `CardViewModel`. The four
classes were near-copies of 173 to 249 lines; what is left of them is 32 to 60 lines, the wording and what only one of the
two has. First part of SOLID-02.

## Files touched

- Created: `ViewModels/Pages/OverviewPageViewModel.cs`, `ViewModels/Pages/CardViewModel.cs` (phone)
- Modified: `ListsPageViewModel.cs`, `CatalogsPageViewModel.cs`, `ListCardViewModel.cs`, `CatalogCardViewModel.cs`,
  `CatalogChoiceViewModel.cs`, `CategoryCardViewModel.cs`, `ItemRowViewModel.cs`; `Views/Pages/ListsPage.axaml`,
  `Views/Pages/CatalogsPage.axaml`; `Resources/Strings.cs`; the phone tests that name the renamed members

## Decisions taken at build time

- What the two called differently has one name: `NewCommand`, and `DetailText` for "80 / 94" and "84 items".
- `Cards` holds `CardViewModel`, so that one view can show either page (PHASE13). Hence `CanTick`, the desktop's word for
  what separates a list from a catalog, and a `SaveAsCatalogCommand` that a catalog does not have.
- A card computes its progress when asked instead of storing it.
- The texts that were written several times with the same words are written once: `ActionsFor`, `DeleteTitle`, and the
  dialog that names a new list, which reads as the button that opens it.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 316 = 1004; 0 failed. No fix cycle
  needed.
- Android head: Release build, 0 warnings. It also covers PHASE08 and PHASE09, which moved the phone's services.
- No test was added: the existing ones cover both pages, in both languages.
