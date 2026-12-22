# FEATURE-5E3E-PHASE08 — Edit mode & undo

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase08-edit-mode`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The list can now be built, not only ticked off. A pencil toggle (`Ctrl+E`, remembered between
runs) reveals the structural controls and leaves the everyday view clean — a packing list is
read far more often than it is restructured, and ninety rows carrying five buttons each is not a
list anyone can read.

- **`IListEditor`** — the structural half of the model, in one service: add, rename, remove and
  move for both categories and items, each scheduling a save, with the last deletion kept for
  undo. Splitting it out is what keeps the page's constructor at five dependencies.
- **Inline renaming** — clicking the rename control turns the row or the card heading into a
  box: Enter commits, Escape cancels, losing focus commits, and the box takes focus with the old
  text selected.
- **A quick-add box per category** — Enter adds and keeps the focus, so a category can be filled
  in one go without touching the pointer.
- **Move up / move down** on every row and card, disabled at the ends, with a row at the top or
  bottom of a category hopping into the neighbouring one — which is what lets two buttons move a
  row anywhere in the list, and what makes reordering work without a pointer at all.
- **Undo** — one level, deletions only (`Ctrl+Z`, and a toolbar button), with a notification that
  names what went and says how to get it back. Deleting a category that still holds items asks
  first.
- **Renaming the list** from its own header, which renames its file too.

## Files/modules touched

Created: `src/Enigma.Tasks.App/Services/IListEditor.cs`, `src/Enigma.Tasks.App/Services/ListEditor.cs`.

Modified: `ViewModels/Pages/{ChecklistPageViewModel,CategoryCardViewModel,ItemRowViewModel}.cs`,
`Views/Pages/ChecklistPageView.axaml(.cs)`, `Themes/Styles.axaml` (the edit-mode toggle),
`Resources/Strings.cs`, `Resources/Messages.cs`,
`DependencyInjection/ServiceCollectionExtensions.cs`,
`tests/…/Infrastructure/TempApp.cs`, `tests/…/ChecklistPageViewModelTests.cs` (rewritten around a
headless context), `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where does structural editing live? | An `IListEditor` service | The page already needed five collaborators; the editor also gives undo a single owner |
| How deep is undo? | One level, deletions only | Deleting is the one gesture that destroys something the screen no longer shows. Renames and moves are visible and as easy to undo by hand. A full stack would be a second model of the list to keep in step |
| What happens to the undo when another list is opened? | It is forgotten | An undo descriptor holds a category or an item belonging to one list; restoring it into another would be nonsense |
| Rename inline or through a dialog? | Inline, as the plan asked | Renaming several rows in a row through a dialog is four clicks each; in place it is type, Enter, type |
| What commits an inline rename? | Enter, and losing focus. Escape cancels | Clicking elsewhere means "I am done here", which is what the web app does too |
| Who focuses the rename box? | The view, on `AttachedToVisualTree` | Focus is a view concern; a ViewModel that focused a control would be a ViewModel that knows about controls |
| Does adding a category prompt for a name? | No — it is added and immediately renamed in place | A category called "Nouvelle catégorie" is never what anyone wanted, and renaming it is the next thing they would do |
| What happens to the page after a move? | It rebuilds | A move can take a row into another card; rebuilding is correct by construction, and moves are rare enough that it costs nothing |
| Is edit mode remembered? | Yes | Someone who is building a list is usually still building it next time |

## Deviations & follow-ups

- The checklist test class was rewritten to run inside the headless collection: deleting and
  undoing raise real notifications and dialogs, which are controls. Note for later — inside the
  fixture's own thread, `TestContext.Current` does not flow, so those tests pass no cancellation
  tokens.
- `VisualTreeAttachmentEventArgs` lives in the root `Avalonia` namespace, not in
  `Avalonia.VisualTree`.
- The plan's acceptance test is implemented literally as
  `AddRenameDeleteThenUndo_LeavesTheListAsItWas`: it adds three items, renames one, deletes one,
  undoes, then removes the three and asserts the serialised list is **identical to the original
  text** — which also proves an edit round trip does not perturb the file format.
- No fix cycle was used: the suite was green on its first full run for this phase.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx --no-incremental` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 196, failed: 0** (16 new).
- Acceptance criteria: add 3 / rename / delete / undo leaves the list identical ✔ · the move
  buttons match the model's own rules, bounds and category-hopping included ✔ · deleting a
  non-empty category without confirming changes nothing ✔ · every command covered, disabled
  states included ✔.
