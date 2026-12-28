# CODE-REVIEW-D60E-PHASE31 — [Low] One headless test fixture

**Run:** review/2026-12-26-solution-review-fixes

## Summary

What starts the headless platform, and runs a test's work on its thread, is in `tests/Shared` once, for whichever
application it is given. The two UI test projects keep one line each and the definition of their collection. Fixes
TEST-05.

## Files touched

- Created: `tests/Shared/HeadlessAvaloniaFixture.cs`
- Modified, tests: `Infrastructure/HeadlessAvaloniaFixture.cs` and the project file of both UI test projects; the
  phone's `RemoteDatabaseRenderTests.cs`
- Modified: `src/Enigma.Tasks.Mobile/Resources/Strings.cs`

## Decisions taken at build time

- A generic base class: the class each project derives from it keeps its name, so no other test file changes.
- The shared part loads Inter, as PHASE29 did for the desktop. The phone's test project references
  `Avalonia.Fonts.Inter` for it, a package the solution already uses at the version it already has; the application's
  own project still does not, since the font belongs to its head.

## Deviations & follow-ups

- Not in the plan: measured in its own font, the phone's "Nouvelle liste depuis un catalogue" was cut off on a narrow
  phone. It is "Liste depuis un catalogue" now.
- `RemoteDatabaseRenderTests` took a box higher than 48 pixels for one that wraps. Two lines of Inter fit in 48, so it
  counts the lines, and checks that the box has room for them.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 484, Desktop 238 (1 skipped: Windows only), Mobile 327 = 1049; 0 failed.
- No fix cycle: the two texts above were found and settled class by class, before the first full run.
