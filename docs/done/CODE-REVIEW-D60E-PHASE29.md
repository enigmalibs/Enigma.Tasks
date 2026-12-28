# CODE-REVIEW-D60E-PHASE29 — [Low] No vacuous Assert.All

**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every `Assert.All` passes `throwIfEmpty: true`: a selector that matches nothing any more fails its test instead of
passing it without a check. Fixes TEST-03. The full run also failed on a text that is cut off in French, which is
corrected here with the reason it had gone unseen (see *Deviations*).

## Files touched

- Modified, tests: 18 files for `throwIfEmpty`, 3 of the Core, 4 of the desktop and 11 of the phone; the desktop's
  `Infrastructure/HeadlessAvaloniaFixture.cs` and `FrenchRenderTests.cs`
- Modified: `src/Enigma.Tasks.Desktop/Resources/Strings.cs`

## Decisions taken at build time

- The nested calls have it too: a category without items is as empty as a page without categories.
- The pick page is titled "Nouvelle liste" in French: the words of the button that leads there, and the catalog is
  named right below. The English title fits and stays.

## Deviations & follow-ups

- No test had been passing on an empty collection.
- Not in the plan: the desktop's tests did not load Inter, the application's font. They measured the texts in a font
  of the machine, in a weight that depended on what an earlier test had drawn, so `FrenchRenderTests` passed or failed
  with the order of the tests; the `DialogsTests` of PHASE28 made it fail. The fixture now loads the font.
- In that font "Liste depuis un catalogue" was cut off in the smallest window, in the application too. The test now
  also looks at the page once items are picked, when the title has the least room.
- The phone's tests do not load the font either: see PHASE31, which shares the fixture.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 484, Desktop 238 (1 skipped: Windows only), Mobile 327 = 1049; 0 failed.
- One fix cycle: the first full run failed on `FrenchRenderTests.WithAListAndACatalog_EveryPage_IsInFrench_AndFits`.
  With the font and the new title it passes alone, after `DialogsTests`, and in the whole suite.
- No `Assert.All` without it is left in `tests/`: 32 calls were changed, the others had it.
