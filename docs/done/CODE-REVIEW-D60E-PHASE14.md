# CODE-REVIEW-D60E-PHASE14 — [Medium] Desktop: one overview view

**Run:** review/2026-12-26-solution-review-fixes

## Summary

`OverviewPageView` shows the desktop's lists and catalogs. The lists page is that view; the catalogs page hosts it beside
the open catalog's editor, and went from 169 lines to 20. Second and last part of XAML-01.

## Files touched

- Created: `Views/Pages/OverviewPageView.axaml(.cs)` (desktop)
- Deleted: `Views/Pages/ListsPageView.axaml(.cs)`
- Modified: `Views/Pages/CatalogsPageView.axaml`; the six ViewModels of PHASE12; `ShellNavigation.cs`,
  `ServiceCollectionExtensions.cs`; desktop tests `ListsPageViewTests.cs`, `CatalogsPageViewModelTests.cs`,
  `CompositionRootTests.cs`, `IconScaleTests.cs`, `ShellRenderTests.cs`

## Decisions taken at build time

- The lists page has no view of its own: a wrapper around the shared one would say nothing more.
- As on the phone, the wording comes from the ViewModel, and a command that is `null` hides its button.

## Deviations & follow-ups

- A catalog's name starts 14 pixels further right, where a list's does. The place of the "open" bar is kept on both.
- `IconScaleTests` shows the pages without a ViewModel, so it counts the two buttons that a catalogs page hides.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 317 = 1005; 0 failed. No fix cycle
  needed.
- The catalogs page's render test now also checks that the two commands of the lists page are hidden.
- The shared views of PHASE13 and PHASE14 were rendered to pictures and looked at.
