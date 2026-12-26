# CODE-REVIEW-D60E-PHASE09 — [Medium] One list editor

**Run:** review/2026-12-26-solution-review-fixes

## Summary

Editing the open list, or the open catalog, is one class in the Core. Each application says what an edit did through
`IEditorMessages`, in its own words: the desktop's InfoBar names the shortcut, the phone's snackbar has the button. Third
and last part of SOLID-01.

## Files touched

- Created: Core `Services/IEditorMessages.cs`; desktop `Services/InfoBarEditorMessages.cs`; phone
  `Services/NotificationEditorMessages.cs`; Core tests `ListEditorTests.cs`, `Infrastructure/RecordingEditorMessages.cs`
- Moved to Core `Services/`: `IListEditor.cs`, `ListEditor.cs`, `ICatalogEditor.cs`, `CatalogEditor.cs`
- Deleted: the desktop's copies of those four; the phone's `ListEditorTests.cs`, merged into the Core's
- Modified: the three registrations; the desktop's `ChecklistPageViewModel.cs`; `using` directives in the files that name
  the editors; the test helpers; `README.md` (number of tests)

## Decisions taken at build time

- The messages receive what was removed, so that the desktop still tells a category from an item.
- The desktop's page now ticks and drops through the editor too. It called the model itself and scheduled the save beside
  it, which was the second way to do the same thing.
- `UndoLabel` and `ForgetUndo` are gone: nothing used them outside the editor.
- The two applications still differ on one point, as before: when a catalog's items are all in the list already, the
  phone says that none was added and the desktop says nothing.

## Deviations & follow-ups

- The interface has two events. The phone's page rebuilds on `StructureChanged`; the desktop's updates its own cards after
  each command, to keep the focus, and only listens to `ItemsAdded`, which comes from another page.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 456, Desktop 232 (1 skipped: Windows only), Mobile 316 = 1004; 0 failed. No fix cycle
  needed.
- New tests: every structural change announced once and saved, ticks, undo from the message, items picked twice, the
  catalog's own undo.
