# FEATURE-5E3E-PHASE07 — Checklist page & progress

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase07-checklist-page`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The everyday surface is in: the open list with a header that says how far through it is, a card
per category, and a row per item with a box to tick. Ticking a row goes through
`ListOperations`, updates the category's count and the list's, and schedules the debounced save
— a tick is on disk within 400 ms, without the disk ever being in the middle of the
interaction.

- `ItemRowViewModel` — reads `Done` straight from the model rather than mirroring it, so "tick
  everything" changing a hundred rows at once cannot leave a row disagreeing with its list.
- `CategoryCardViewModel` — name, rows, count, progress bar, the "this one is finished" mark,
  per-category *Tout cocher* / *Tout décocher*, and a fold state that is **remembered per list**
  in the settings file.
- `ChecklistPageViewModel` — title, overall progress, whole-list check/uncheck (the command that
  makes a packing list reusable), and the three empty states: no list open, a list with no
  category, a category with no item.
- The card header is the fold control: on a list of eight categories the name is a far bigger
  target than the chevron beside it. A row's label is part of its hit area for the same reason.

## Files/modules touched

Created: `src/Enigma.Tasks.App/ViewModels/Pages/ItemRowViewModel.cs`,
`src/Enigma.Tasks.App/ViewModels/Pages/CategoryCardViewModel.cs`,
`tests/Enigma.Tasks.App.UnitTests/ChecklistPageViewModelTests.cs`.

Modified: `ViewModels/Pages/ChecklistPageViewModel.cs` (rewritten around the cards),
`Views/Pages/ChecklistPageView.axaml`, `Themes/Styles.axaml` (card header, checklist row),
`Resources/Strings.cs`, `tests/…/Infrastructure/TempApp.cs` (the serializer, so a test can read a
written file back), `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Does a row cache its ticked state? | No — it reads the model | "Tick everything" changes every item at once; a cached copy is a row that can disagree with the file |
| What folds a category? | Its whole header, as a button | The name is a much bigger target than a chevron, and the web app behaves the same way |
| Is the fold remembered? | Yes, per list, in the settings file | A packing list has eight cards; the two you are working through should still be open tomorrow |
| Is the fold written synchronously? | No — fire and forget | Folding a card must not wait for a file, the settings service serialises its own writes, and a fold that fails to persist is not worth interrupting anyone over |
| How is a finished category marked? | The count turns into a green check beside it | It is the thing that is read; colour alone would not survive a screenshot in greyscale or a colour-blind reader |
| What does a ticked row look like? | Its label steps back to the secondary foreground | What is left to do is what the page is for |
| Does the page know about files? | No | It calls `Touch()`; the scheduler and the store own everything else |

## Deviations & follow-ups

- The plan named `CategoryViewModel` / `ItemViewModel`; they are `CategoryCardViewModel` and
  `ItemRowViewModel`, matching `ListCardViewModel` from PHASE06.
- `CategoryCardViewModel` carries a `_built` flag so that restoring a fold while the page is
  being built is not written straight back to the settings file. The alternative — setting the
  backing field directly in the constructor — is not available under the house property style
  (`field` is only in scope inside the accessor).
- Two fix cycles were used, both on **my own assumptions about the reference list**, not on the
  code: "Dormir" starts at 5 of 13 ticked rather than 6, and "Habits" is *already* complete in
  the sample, which made it the wrong category to prove "the other cards are untouched" with. The
  file-content assertion was also rewritten to read the written file back through the serializer
  instead of matching its indentation.
- No line-ending action.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 180, failed: 0** (10 new).
- Acceptance criteria: the Judith list renders 8 cards and 94 rows ✔ · ticking a row updates the
  category count, the overall count and the file on disk after a flush, and raises nothing on the
  other cards ✔ · *Tout décocher* clears all 94 and `SetAllDone` reports what it changed ✔ ·
  toggle, both `SetAllDone` scopes, progress recomputation and fold persistence covered ✔.
