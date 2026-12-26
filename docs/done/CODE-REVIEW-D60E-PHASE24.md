# CODE-REVIEW-D60E-PHASE24 — [Low] Find the tab strip once

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The phone's root page takes its tab bar from the templates when they are applied, where it searched everything on screen at
each move of the keyboard. Fixes XAML-03.

## Files touched

- Modified: phone `Navigation/ShellTabbedPage.cs`; phone tests `ShellTabsRenderTests.cs`

## Decisions taken at build time

- A part that is not found is no crash: the pages then make no room for the bar, as before. The new test is what fails.

## Deviations & follow-ups

- The plan had the bar in the page's own template. It is in that of the tab control inside, so it is found in two steps:
  the control in `OnApplyTemplate`, the bar when the control's template is applied.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 463, Desktop 234 (1 skipped: Windows only), Mobile 324 = 1021; 0 failed. Android Release:
  0 warnings, 0 errors. No fix cycle needed.
- Test added: `TheBar_IsFoundInTheTemplates`. `KeyboardRenderTests` cover the room for the bar and the keyboard.
