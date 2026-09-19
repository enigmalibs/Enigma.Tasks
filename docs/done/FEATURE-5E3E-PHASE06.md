# FEATURE-5E3E-PHASE06 — Lists page & file commands

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase06-lists-page`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The library page, and with it the reason this application exists: getting a list in or out is
now the operating system's own open and save dialogs, a folder you can point a backup at, and
files you can drop on the window — instead of a downloads folder and a file input.

- **`IListActions`** — one place for everything that adds, copies, renames, removes or exports a
  list, each ending with the workspace folder and `IActiveListService` in step and the user told
  what happened through the `InfoBar`. The library page, the window's file drop and (later) the
  keyboard shortcuts all go through it.
- **`IFilePicker`** — a small seam of this application's own over the control library's dialogs,
  because its convenient string-path overloads are extension methods a test cannot stand in for.
- **`Dialogs`** — confirm, prompt, paste, built from a label and one control, and checking for
  `DialogResult.Primary` and nothing else (Escape and a scrim click both yield `None`).
- **`ISystemInterop`** — "show me the folder", through `xdg-open` on Linux and the shell handler
  elsewhere.
- **The page** — a toolbar (import, paste, reveal folder, refresh, and the accented *Nouvelle
  liste*) and one card per list with its name, composition, progress bar, file name, an *Ouvrir*
  button and a ⋯ menu holding rename, duplicate, the two exports and delete.
- **File drop on the window** — `.json` or `.md` dropped anywhere on the window are imported, one
  notification for one file and one sentence for several.

## Files/modules touched

Created: `src/Enigma.Tasks.App/Services/{ISystemInterop,SystemInterop,IFilePicker,FilePicker,IListActions,ListActions,Dialogs}.cs`,
`src/Enigma.Tasks.App/Resources/Messages.cs`,
`src/Enigma.Tasks.App/ViewModels/Pages/ListCardViewModel.cs`,
`tests/Enigma.Tasks.App.UnitTests/Infrastructure/AppServiceDoubles.cs`,
`tests/Enigma.Tasks.App.UnitTests/Infrastructure/TestLists.cs`,
`tests/Enigma.Tasks.App.UnitTests/ListsPageViewModelTests.cs`,
`tests/Enigma.Tasks.App.UnitTests/Fixtures/liste-judith.{json,md}`.

Modified: `ViewModels/Pages/ListsPageViewModel.cs` (the commands), `Views/Pages/ListsPageView.axaml`
(toolbar and cards), `Views/MainWindow.axaml(.cs)` (drop handling),
`ViewModels/MainWindowViewModel.cs` (`ImportDroppedAsync`), `Resources/Strings.cs`,
`DependencyInjection/ServiceCollectionExtensions.cs`, `Infrastructure/TempApp.cs`,
`MainWindowViewModelTests.cs`, the App test csproj (Markdown fixtures), `docs/roadmap.md`,
`docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where do the file operations live? | An `IListActions` service, not the page | The page, the window's drop target and the shortcuts all do the same things and must keep the same two places in step |
| How is the picker made testable? | A narrow `IFilePicker` of our own over `IFileDialogService` | The library's string-path overloads are extension methods; without a seam the import and export logic could only be tested by hand |
| Dialogs as XAML views? | No — built in code by a `Dialogs` helper | Each is a label and one control; a view, a ViewModel and a registration each would be three files to say "type a name here" |
| Import: copy in, or open in place? | Copy into the workspace, as planned, and leave the source untouched | Asserted by a test: after importing, the source file is byte-identical to what it was |
| One notification per dropped file? | One for a single file, one sentence for several | A dropped folderful that half worked deserves a summary, not a stack of notifications |
| What does a cancelled dialog do? | Nothing at all, silently | A cancelled picker is not an event worth a notification |
| Where does the delete confirmation say what is at stake? | In the message: the list's name and how many items go with it | It is the only destructive action on the page |
| Which exceptions are caught? | `ListValidationException`, `IOException`, `UnauthorizedAccessException`, `NotSupportedException`, `InvalidOperationException` | A file operation is allowed to fail; a bug in this application is not on the list and still crashes |

## Deviations & follow-ups

- `IListActions` also exposes `WorkspacePath`, which the plan did not name. The page shows the
  folder it is working out of, and routing it through the action layer kept the page's
  constructor at four dependencies instead of five.
- `ISystemInterop` landed here rather than in Core, as PHASE04's completion doc anticipated.
- The Avalonia 12 drag-and-drop API is `DragEventArgs.DataTransfer` with
  `TryGetFiles()` — `e.Data.GetFiles()` is the Avalonia 11 spelling and no longer compiles. Worth
  knowing for the next app.
- `TextBox.Watermark` is obsolete in Avalonia 12; `PlaceholderText` is the replacement (caught by
  the zero-warning build).
- **Verified against the real application, not only headlessly**: launched with its data folder
  pointed at a throwaway directory holding `liste-judith.json`, the app started, read the
  workspace, remembered the list in `settings.json`, and shut down cleanly — and the list file
  was **byte-identical** afterwards (`diff` reports no change). A screenshot was not taken: the
  desktop session was locked, and the headless render tests already cover drawing.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 170, failed: 0** (20 new). The
  suite was green on its first full run for this phase; no fix cycle was used.
- Acceptance criteria: importing `liste-judith.json` adds a list of 8 categories / 94 items and
  leaves the source untouched ✔ · exporting it back and byte-comparing with the fixture passes ✔ ·
  a malformed file produces a readable French error and changes nothing ✔ · deleting asks first
  and only `DialogResult.Primary` proceeds ✔.
