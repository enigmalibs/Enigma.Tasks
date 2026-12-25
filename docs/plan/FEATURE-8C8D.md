# FEATURE-8C8D — Phone: add items in a popup

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-25-phone-tabs-french

## Objective

On the phone, whoever types always sees what they type. An item is added with a button, which opens a popup asking for
its name.

## Context & constraints

- Each category has a text box to add an item, at the end of its card: at the bottom of the screen, so often under the
  keyboard.
- The application draws edge to edge, and nothing in it handles the keyboard: the window is not resized,
  `IInsetsManager.SafeAreaPadding` does not count it, and only `TopLevel.InputPane` reports it.
- The dialog is centred in the whole window, so a popup alone could still be partly covered, in landscape above all.
- The other text boxes have the same problem: the Remote database form, and the name of a list made from a catalog.
- `IDialogService.PromptAsync` already asks for every other name.

**Rules for every phase**: the solution builds with zero warnings and its suite passes; `README.md`'s test count is the
number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where to handle the keyboard | Once, in `ShellView`, from `TopLevel.InputPane` | Every prompt and every page gets it | `windowSoftInputMode` in the manifest, which edge-to-edge windows ignore; a fix per page |
| The pages | They end where the keyboard starts, and the focused box is scrolled into view; the tab bar stays behind the keyboard | The bar above the keyboard would take the room the text needs | Lifting the bar too |
| The button | One per category, where the box was: in edit mode on a list, always on a catalog | The popup needs to know the category, and the everyday view stays a clean checklist | One button per page, which must ask for the category as well; showing it outside edit mode |
| Several items in a row | One popup per item | The request | A popup that stays open, which costs a tap when adding one |
| Its look | The outline button that adds a category, with its "+" | The same action, one level down | An icon alone |

## PHASE01 — Keep typed text above the keyboard

**Branch:** `feature/feature-8c8d-phase01-keyboard`
**Status:** DONE

1. `Views/KeyboardInsets.cs`: from the window's height, the safe area and the keyboard's rectangle, the margin of the
   overlay and that of the pages. No Avalonia state, so it is tested directly.
2. `ShellView` listens to `InputPane.StateChanged`, applies both, then scrolls the focused box into view.
3. `ShellTabbedPage` takes the pages' margin.
4. Tests: the arithmetic; the dialog and the last box of the Remote database form with a keyboard open, in portrait and
   in landscape.

**Acceptance criteria**: on the emulator, with the keyboard open, the prompt and each box of the Remote database page are
fully visible while typing. Closing the keyboard puts everything back.

## PHASE02 — A button and a popup to add an item

**Branch:** `feature/feature-8c8d-phase02-add-popup`
**Status:** TODO

1. `CategoryCardViewModel.AddItemCommand` asks for the name with `PromptAsync`, then adds the item. `QuickAddText` goes.
2. `ChecklistPage` and `CatalogPage`: the button replaces the box. `QuickAddFocus` and the `quickadd` style go.
3. `README.md`, where it describes the phone's edit mode, if it does.
4. Tests: a name adds the item to its category; cancelling, or an empty name, adds nothing; the button is only there in
   edit mode on a list, always on a catalog; the tests of the box go.

**Acceptance criteria**: no page has a text box to add an item; on the emulator an item is added from the last category
of a long list, and its name is visible while it is typed.

## Out of scope

- The desktop's quick-add box, which no keyboard covers.
