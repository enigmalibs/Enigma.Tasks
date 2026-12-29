# CODE-REVIEW-D60E-PHASE23 — [Low] Name the colours

**Run:** review/2026-12-26-solution-review-fixes

## Summary

White on the accent and the shadows are named once per application, in its theme, and the styles refer to them. Fixes
XAML-02.

## Files touched

- Created: `ThemeColourTests.cs` in the tests of both applications
- Modified: desktop `Themes/Styles.axaml`; phone `Themes/Theme.axaml`, `Themes/Styles.axaml`

## Decisions taken at build time

- The shadows are named whole (`RaisedRowShadow`, `RaisedShadow`, `DialogShadow`), and not only their colours: a style
  takes a shadow as one value, and a colour in it cannot be a reference.
- `Transparent` stays as it is. It is the absence of a colour, whatever the theme.
- The keys are the applications' own: the Enigma palette has none for text on the accent.
- The tests read what the styled controls get. A key that is not found leaves a control as it was, without a word.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 463, Desktop 234 (1 skipped: Windows only), Mobile 323 = 1020; 0 failed. Android Release:
  0 warnings, 0 errors. No fix cycle needed.
- The new tests passed over the literals first, then over the keys: what is painted is the same.
