# FEATURE-5E3E-PHASE09 — Drag & drop reordering

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase09-drag-drop`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

Rows and cards can now be dragged into place. A grip appears on every row and every card header
in edit mode; dragging it shows a line in the gap the thing would land in, and releasing commits
the move through the model's own slot arithmetic.

- **The gesture lives in the view and knows nothing about lists.** It captures the pointer, hit-
  tests what is underneath, and tells the page "over this row, on this side". Everything else —
  which gap that is, what it means to drop below your own position, whether the move is a no-op
  — stays in `MoveItemToSlot` / `MoveCategoryToSlot`, which is why every case here is tested
  without a pointer.
- **Drop targets**: another row (above or below it), a card's body (the row lands at the end of
  that category, empty categories included), and another card (above or below it) for a card
  drag.
- **Feedback**: the dragged row or card fades, and a 2 px accent line marks the gap.
- **Cancelling**: Escape, or losing the pointer, puts everything back exactly as it was — asserted
  by serialising the list before and after.
- **One save per drop**, through the same debounced scheduler as everything else.
- **The keyboard path is untouched and still the accessible one**: the move buttons from PHASE08
  do everything the grip does, and a test says so.

## Files/modules touched

Created: `src/Enigma.Tasks.App/ViewModels/Pages/DragOpacity.cs`.

Modified: `ViewModels/Pages/ChecklistPageViewModel.cs` (the drag model: `BeginDrag`, `DragOver`,
`Drop`, `CancelDrag`), `ViewModels/Pages/{CategoryCardViewModel,ItemRowViewModel}.cs` (drag and
drop-indicator state), `Views/Pages/ChecklistPageView.axaml(.cs)` (grips, indicators, the pointer
controller), `Themes/Styles.axaml` (grip and drop line), `Resources/Strings.cs`,
`tests/…/ChecklistPageViewModelTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Platform drag-and-drop, or pointer events? | Pointer events, captured on the page | The drag never leaves this window, so the platform's data-transfer machinery would buy nothing and cost a serialisation format. It is also what the web app does, for the same reason |
| Where does the gesture end and the model begin? | The view reports "this row, this side"; the model decides the rest | The slot convention is subtle — dropping below your own position has to account for the gap you leave behind — and it is already written and tested in the model |
| How is the drop position shown? | A 2 px accent line in the gap, plus a faded source | An insertion line is the one indicator that says *where it will land* rather than *what is under the pointer*; it needs no adorner layer, only two booleans per row |
| Dragging a card over a row? | Ignored | A card cannot land inside a category; the view walks up to the card, and the page refuses a row target outright |
| Does a drop write immediately? | It schedules one save, like every other change | Writing during the drag would put the disk in the middle of a gesture |
| Is the grip keyboard-reachable? | No, deliberately | It is a pointer affordance; the move buttons beside it are the keyboard and screen-reader path, and they are tested as such |

## Deviations & follow-ups

- The plan said "an Avalonia `DragDrop` operation with a typed payload". It is a captured-pointer
  drag instead, for the reason in the table above; the user-visible behaviour is the one the plan
  describes.
- Hit-testing uses `Visual.GetVisualsAt` (`Avalonia.VisualTree`). `InputHitTest` is not available
  on a `UserControl` in Avalonia 12.
- Auto-scrolling while dragging near the top or bottom edge of a long list is **not** implemented;
  the plan did not ask for it and the pointer can be released, the list scrolled, and the drag
  resumed. Worth adding if a list ever outgrows a screenful by a lot.
- No fix cycle was used.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx --no-incremental` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 206, failed: 0** (10 new).
- Acceptance criteria: the slot conversions are tested at ViewModel level for every case — same
  category above and below, into another category, onto a card, into an empty category, first and
  last positions, and a card drag ✔ · a cancelled drag leaves the serialised list identical ✔ ·
  the PHASE08 keyboard path still works and is still the accessible one ✔ · zero warnings ✔.
