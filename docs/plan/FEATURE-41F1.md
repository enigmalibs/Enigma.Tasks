# FEATURE-41F1 — Import a file button

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-41f1-import-button`
**Run:** feature/2026-09-19-release-1-0-0

## Objective

Make the lists page's file-import command say what it does. The button currently carries an
open-folder glyph and the tooltip "Open a file…", which reads as *browse the workspace folder*
rather than *bring a file into my lists*. Rename it to "Import a file…" and give it an import
glyph.

## Context & constraints

- The button lives in `src/Enigma.Tasks.App/Views/Pages/ListsPageView.axaml`, bound to
  `ListsPageViewModel.ImportFileCommand` — the command is *already* named for importing; only the
  words and the glyph lag behind.
- Every user-visible word lives in `src/Enigma.Tasks.App/Resources/Strings.cs` (FEATURE-D52B). The
  two constants involved are `OpenFile` (the tooltip and accessible name) and `OpenFileTitle` (the
  title of the file-picker dialog, used by `Services/FilePicker.cs`).
- The same command is bound to `Ctrl+O` in `Views/MainWindow.axaml`; the README's keyboard table
  documents it as "Open a file and add it to your lists".
- Icons come from `Enigma.Icons.Avalonia`. The page uses the `<ei:Icon>` control with an explicit
  `Kind`, which is the library's recommended path (it follows the theme brush and maps the glyph
  view box). `PhosphorIcon.TrayArrowDown` exists in the shipped artwork set — verified against
  `Enigma.Icons.Phosphor` 1.0.0.
- `IconScaleTests` asserts the exact multiset of icon sizes each page declares; the toolbar button
  keeps `IconSizeMedium`, so that expectation is unchanged.

## Decisions

| Decision | Rationale |
|---|---|
| Glyph `TrayArrowDown` | A tray with an arrow coming into it is the conventional "import into the application" mark and stays legible at 20 px. |
| Wording "Import a file…" | House style gives every dialog-opening command a trailing ellipsis (`Paste a list…`, `Rename…`, `Export as JSON…`), as did the string being replaced. |
| Rename the constants, not just their values | `OpenFile` → `ImportFile`, `OpenFileTitle` → `ImportFileTitle` ("Import a list"). A tooltip saying *Import* that opens a dialog titled *Open* is the same confusion one step later. |
| A render test, not a ViewModel test | Nothing that exists today would fail if the glyph or the accessible name were wrong: the string is consumed only by XAML, and `Icon.Render` never throws. A headless resolve of the page is the only place this can be pinned. |

## Steps

1. `Resources/Strings.cs` — rename `OpenFile` → `ImportFile` with the value `"Import a file…"`,
   and `OpenFileTitle` → `ImportFileTitle` with the value `"Import a list"`. Update the XML doc
   comments to match.
2. `Services/FilePicker.cs` — follow the `ImportFileTitle` rename.
3. `Views/Pages/ListsPageView.axaml` — point `ToolTip.Tip` and `AutomationProperties.Name` at
   `Strings.ImportFile`, and change the icon `Kind` from `FolderOpen` to `TrayArrowDown`.
4. Add `tests/Enigma.Tasks.App.UnitTests/ListsPageViewTests.cs`: resolve `ListsPageView` on the
   headless platform, find the toolbar button whose accessible name is `Strings.ImportFile`, and
   assert its content is an `Icon` with `Kind == PhosphorIcon.TrayArrowDown`.
5. Documentation sweep: the README keyboard table's `Ctrl+O` row.

## Acceptance criteria

- The lists page's first toolbar button shows an import glyph, and both its tooltip and its
  accessible name read "Import a file…".
- The file-picker dialog opened by that button (and by `Ctrl+O`) is titled "Import a list".
- No occurrence of `Strings.OpenFile` / `Strings.OpenFileTitle` remains anywhere in the solution.
- `IconScaleTests.EveryIconOnAPageTakesAScaleSize` still passes unchanged for `ListsPageView`.
- The new test fails if either the glyph or the accessible name is changed back.
- `dotnet build Enigma.Tasks.slnx` is clean with zero warnings; the whole suite is green.

## Out of scope

- The `Ctrl+O` gesture itself, and any other command on the page.
- The drag-and-drop import path (it never showed this label).
- Re-wording the empty-state hint "Create a list, or open a file saved from the web app.", which
  describes the workspace rather than this button.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which import glyph? | `TrayArrowDown` | Conventional import mark; unambiguous at toolbar size. | `DownloadSimple` (reads as fetch-from-network), `ArrowSquareIn` (reads as enter/sign-in), `FileArrowDown` (reads as save). |
| Keep the ellipsis? | Yes — "Import a file…" | Every sibling command that opens a dialog carries one, and so did the replaced string. The draft's intent is the verb, not the punctuation. | "Import a file" exactly — breaks the local convention for one button. |
| Rename `OpenFileTitle` too? | Yes → `ImportFileTitle` = "Import a list" | Otherwise the button says *Import* and the dialog it opens says *Open*. | Leave the dialog title alone. |
| How to test a XAML-only change? | A headless render test asserting the glyph and the accessible name | `Icon.Render` never throws and an unresolved binding is silent, so nothing else would catch a regression. | No test (the change would be unpinned); a ViewModel test (cannot see XAML). |
