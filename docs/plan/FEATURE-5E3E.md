# FEATURE-5E3E — Avalonia desktop app for lists

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-09-19-avalonia-tasks-app

## Objective

A native Avalonia 12 desktop application — `Enigma.Tasks` — that does everything the
`Lists` web app does (reusable checklists organised in categories, ticked off and reset
for next time) and fixes the one thing a browser cannot do well: **files**. Opening,
saving, exporting and importing are native operations on real paths, and the app's own
storage is a folder of the very same JSON files.

**Hard requirement: 100 % compatibility with the web app's JSON.** A file written by
`Lists` opens unchanged here, and a file written here opens unchanged in `Lists` — down to
the bytes.

## Context & constraints

- The repository is empty: one `README.md`, one commit (`d40fe95`). No convention to
  inherit from the repo itself.
- **The reference app is `/home/jo/Dev/EnigmaLibs/Lists`** (plan `FEATURE-54ED`), read in
  full: `js/core.js` (model, `validate`, `normalize`, `toJSON`/`fromJSON`, the Markdown
  grammar), `js/library.js`, `js/storage.js`, `js/files.js`, and the French `STRINGS`
  table in `js/app.js`. Its behaviour is the specification for this app's model layer.
- **The reference sample is `/home/jo/Downloads/liste-judith.json`** — 8 categories,
  94 items, no BOM, LF line endings, 2-space indentation, no trailing newline, non-ASCII
  characters written literally (`Écharpe`, not `Écharpe`). It is committed as a test
  fixture.
- **The house Avalonia reference is the sibling `Enigma.GitClient`**: `.slnx`,
  `Directory.Build.props` / `Directory.Packages.props` (CPM), `global.json` (SDK pin +
  MTP), a Core library plus an App project, `ContainerPageFactory`, the headless-Avalonia
  test fixture, and the `Enigma.Avalonia.Desktop` + `Enigma.Icons.Avalonia` wiring. Its
  conventions are adopted rather than re-invented.
- Skills applied as authoritative: `dotnet-solution-setup`, `dotnet-solution-config`,
  `git-repo-hygiene`, `avalonia`, `communitytoolkit-mvvm`, `dotnet-di-design`,
  `dotnet-async`, `xunit-v3`, `enigma-avalonia-desktop`, `enigma-icons-avalonia`.
- .NET SDK 10.0.103 is installed; every required package
  (Avalonia 12.1.1, `Enigma.Avalonia.Desktop` 1.0.0, `Enigma.Icons.Avalonia` 1.0.0,
  `CommunityToolkit.Mvvm` 8.4.2, `xunit.v3` 4.0.1) is already in the local NuGet cache.

## Decisions

| Area | Decision |
|---|---|
| Solution | `Enigma.Tasks.slnx`, `src/Enigma.Tasks.Core` + `src/Enigma.Tasks.App`, `tests/*.UnitTests` |
| TFM | `net10.0` everywhere — Core is app-internal and never published to NuGet |
| UI stack | Avalonia 12.1.1 + `Enigma.Avalonia.Desktop` 1.0.0 + `Enigma.Icons.Avalonia` 1.0.0 |
| MVVM | `CommunityToolkit.Mvvm`, **no** source generators: `field` properties, get-only command properties |
| Storage | A **workspace folder of plain `.json` list files**, one file per list, in the app data folder |
| Autosave | Debounced (400 ms), atomic (temp file + replace), flushed on exit |
| JSON | Byte-identical to `JSON.stringify(list, null, 2)`: key order, 2 spaces, LF, no trailing newline, unescaped non-ASCII |
| Markdown | Import and export the `# Liste` / `## Catégorie` / `- [ ] élément` shape, forgiving on read |
| Language | French UI, every string in one `Strings` class |
| Navigation | `NavigationView` rail: Liste · Listes, footer Paramètres |
| Undo | Single level, `Ctrl+Z`, plus a `ContentDialog` confirmation before a destructive delete |
| Theme | Enigma Fluent dictionary, `Dark` at startup, System/Dark/Light preference persisted |
| Testing | xUnit v3 4.x on MTP; Core tested directly, App tested through ViewModels + a headless render smoke test |
| Out of the box | No installer, no sync, no network — see *Out of scope* |

## The data format (v1) — the compatibility contract

```json
{
  "schemaVersion": 1,
  "name": "Liste Judith",
  "categories": [
    { "id": "c-mtzxeu79-2-2lsj", "name": "Habits",
      "items": [ { "id": "i-mtzxeu79-3-9zk2", "text": "Bodys", "done": true } ] }
  ]
}
```

Reader rules, ported from `ListCore.validate` / `ListCore.normalize`:

- `schemaVersion` absent → accepted; greater than 1 → **refused** with a readable message;
  not a number, or < 1 → refused.
- `name` absent or blank → `Nouvelle liste`; must be a string when present.
- `categories` must be an array; each category needs a non-blank `name`; `items` may be
  absent but must be an array when present; each item needs non-blank `text`; `done` must
  be a boolean when present and defaults to `false`.
- `id` is optional everywhere — missing ids are generated, duplicate ids are regenerated.
- Text is trimmed on read and on write.
- Anything invalid throws a single readable (French) error and leaves the current state
  untouched.

Writer rules: `schemaVersion`, `name`, `categories` in that order; `id`, `name`, `items`
per category; `id`, `text`, `done` per item; two-space indent; `\n`; no trailing newline;
UTF-8 without BOM; non-ASCII characters not escaped.

Generated ids keep the web app's shape — `<prefix>-<base36 ms>-<base36 counter>-<base36
random>`, e.g. `i-mtzxeu79-3-9zk2` — so files written by either app are indistinguishable.

## PHASE01 — Solution bootstrap & shared config

**Status:** DONE

Every root artifact, in the order `dotnet-solution-setup`'s bootstrap checklist gives.

Steps:
1. `.gitignore`, `.gitattributes` from `git-repo-hygiene`; `.editorconfig`,
   `Directory.Build.props`, `Directory.Packages.props`, `global.json` from
   `dotnet-solution-config` (authors `Josué Clément`, year 2026; SDK 10.0.100 +
   `test.runner: Microsoft.Testing.Platform`).
2. `LICENSE.md` (MIT), empty `RELEASENOTES.md`; `README.md` already exists and is filled in
   PHASE10.
3. `Enigma.Tasks.slnx` with `/src/` and `/tests/` folders.
4. `src/Enigma.Tasks.Core/Enigma.Tasks.Core.csproj` (`net10.0`, library, XML docs on) and
   `tests/Enigma.Tasks.Core.UnitTests` (xUnit v3, MTP, `OutputType` Exe).
5. `Directory.Packages.props` carries the whole coupled Avalonia set plus the test packages
   from the start, so later phases add references without touching versions.
6. One smoke test proving the test project runs.

Acceptance criteria:
- `dotnet build Enigma.Tasks.slnx` succeeds with **zero warnings**.
- `dotnet test --solution Enigma.Tasks.slnx` runs and is green.
- No package version appears in any `.csproj` (CPM), and no `LangVersion` / `Nullable` /
  `ImplicitUsings` / `TreatWarningsAsErrors` outside `Directory.Build.props`.

## PHASE02 — Core model, validation & JSON compatibility

**Status:** DONE

The DOM-free heart, ported from `js/core.js`, plus the byte-exact serializer.

Steps:
1. Model: `TaskItem`, `TaskCategory`, `TaskList` (mutable classes with `Id`, `Name`/`Text`,
   `Done`, `Items`/`Categories`), `ListIdGenerator` producing web-shaped ids,
   `ListProgress` (`Done`, `Total`, `Ratio`).
2. `ListValidator` — `Validate(JsonElement|payload)` returning ordered
   `ListValidationError(Code, Path, Message)` values with the same codes as the web app
   (`not-object`, `bad-schema-version`, `schema-too-new`, `bad-name`, `categories-missing`,
   `category-not-object`, `category-name-missing`, `category-items-not-array`,
   `item-not-object`, `item-text-missing`, `item-done-not-boolean`) and the same French
   messages.
3. `ListJsonSerializer` — `Serialize(TaskList)` / `Deserialize(string)` honouring every
   reader and writer rule above; `ListValidationException` carries the error list.
4. `ListOperations` — add / rename / remove category and item, `Toggle`, `SetAllDone`
   (whole list or one category, returning the changed count), `MoveCategory`,
   `MoveCategoryBy`, `MoveItem` (within and across categories), `MoveItemBy` (hops into the
   neighbouring category at a bound), `MoveItemToSlot` / `MoveCategoryToSlot` (drop-slot
   convention), `Remove*` returning an undo descriptor and `Restore` putting it back,
   `Clone(list, withNewIds)`.
5. `tests/Enigma.Tasks.Core.UnitTests` — the `liste-judith.json` fixture is committed under
   `tests/Enigma.Tasks.Core.UnitTests/Fixtures/`.

Acceptance criteria:
- **Round trip is byte-exact**: `Serialize(Deserialize(fixture))` equals the fixture file's
  text exactly (ignoring only a trailing newline).
- The fixture parses to 8 categories with 18/13/6/13/4/18/14/8 items.
- Validation tests cover every error code above, including `schemaVersion: 2` refused and a
  payload with no `schemaVersion`, no ids and no `done` accepted and normalised.
- Mutation tests cover add/rename/remove/toggle/`SetAllDone`, move bounds (no-op at the
  edges), cross-category moves, the slot convention, undo/restore round trips and progress
  counting — at least 60 assertions.
- Zero warnings.

## PHASE03 — Markdown import/export

**Status:** DONE

Steps:
1. `MarkdownListSerializer.Parse` — `#` title, `##`+ categories, `-`/`*`/`+` bullets with
   optional `[ ]` / `[x]`, CRLF tolerated, prose ignored, items before the first heading
   land in `Sans catégorie`, nothing list-like at all throws the web app's message.
2. `MarkdownListSerializer.Write` — the canonical `# Liste` / blank / `## Catégorie` /
   blank / `- [ ] item` / blank shape, `\n` separated.
3. `ListTextReader.Parse(text)` — dispatches on the first non-blank character: `{` means
   JSON, anything else Markdown (the web app's `ListFiles.parse`).

Acceptance criteria:
- `Parse(judithMarkdown)` yields the same 8 categories and item counts as the JSON fixture.
- `Write(Parse(md))` reproduces the canonical Markdown exactly, and a second round trip is
  idempotent.
- Tolerance tests: CRLF, `*`/`+` bullets, missing checkbox, `###` headings, prose lines,
  items before any heading.
- Zero warnings.

## PHASE04 — File-backed workspace store & settings

**Status:** DONE

Steps:
1. `IWorkspaceStore` / `WorkspaceStore` over a folder: `LoadAllAsync`, `CreateAsync`,
   `SaveAsync`, `DeleteAsync`, `RenameAsync`, `DuplicateAsync`, `ImportAsync(path)`,
   `ExportAsync(list, path, format)`, `RevealFolder`. One `.json` file per list, in the
   exact PHASE02 format.
2. File naming: accent-folded kebab-case of the list name (`Liste Judith` →
   `liste-judith.json`, the web app's `suggestName`), de-duplicated with a `-2`, `-3` suffix;
   renaming a list renames its file.
3. Atomic writes — write `<name>.json.tmp`, then replace — so a crash never truncates a list.
4. `SaveScheduler` — debounced (400 ms) per list, coalescing a burst of edits into one write,
   with `FlushAsync` called on exit.
5. Unreadable files are **quarantined, never overwritten**: kept where they are, reported
   through the result object, and excluded from the workspace.
6. `ISettingsService` / `SettingsService` — `settings.json` beside the workspace:
   `Theme` (System/Dark/Light), `WorkspacePath`, `LastListId`, `EditMode`. Defaults when the
   file is missing or corrupt; saved atomically; `Changed` event.
7. Tests run against a temporary directory: round trips, naming and collisions, atomic
   replace, debounce coalescing, corrupt file quarantined, settings defaults and round trip.

Acceptance criteria:
- A workspace written by the store is a folder of files each byte-identical to what the web
  app would export for that list.
- A corrupt `.json` in the folder leaves the other lists loadable and is reported once.
- Every public async API takes a `CancellationToken` and propagates it.
- Zero warnings; all tests green.

## PHASE05 — App shell: host, DI, theme, navigation

**Status:** DONE

Steps:
1. `src/Enigma.Tasks.App` — Avalonia `WinExe`, `net10.0`, compiled bindings on,
   `InternalsVisibleTo` the App test project, `AvaloniaResource Include="Assets/**"`.
2. `Program.cs` (classic desktop lifetime, `WithInterFont`, `WithDeveloperTools` in Debug),
   `App.axaml` (FluentTheme + `ResourceInclude` of
   `avares://Enigma.Avalonia.Desktop/Themes/Fluent.axaml`, then the app's own
   `Styles.axaml`), `App.axaml.cs` as the composition root: build and **start** the host,
   resolve `MainWindow`, register the three overlay hosts and the two storage providers,
   apply the persisted theme before the window is shown, flush the save scheduler on exit.
3. `AddEnigmaDesktopServices()` (the six library services, written here — the package ships
   none) and `AddTasksApp()` (window, pages transient, page ViewModels singleton, Core
   services).
4. `MainWindow.axaml` — root `Panel`, a `NavigationView` rail (Liste · Listes, footer
   Paramètres), a `ContentControl` for the page, and, as the last children, `ContentDialog`
   / `Overlay` / `InfoBar` hosts. Window background
   `{DynamicResource EnigmaBackgroundBrush}`.
5. `ContainerPageFactory`, `IShellNavigation` / `ShellNavigation` (rail definition, `GoTo`,
   `Start`), `ViewModelBase`, `PageViewModelBase`, `Strings` (the French table),
   `IActiveListService` — the one place that holds the list currently being edited and
   raises the events the pages observe.
6. `Assets/app.ico` generated from the Phosphor `ListChecks` glyph, wired through
   `<ApplicationIcon>` and `Window.Icon`.
7. Headless test infrastructure (`HeadlessAvaloniaFixture`, collection definition) plus:
   `BuildAvaloniaApp` smoke test, a composition-root test resolving every registered
   service, and a render test showing the window paints.

Acceptance criteria:
- The app builds with **zero warnings, `AVLN*` included** (the warning count is read, not
  assumed).
- The composition-root test resolves `MainWindow`, `MainWindowViewModel` and every page
  ViewModel without throwing.
- A headless render of `MainWindow` produces a frame and the rail shows three items.
- Nothing in the App project constructs a service with `new`.

## PHASE06 — Lists page & file commands

**Status:** DONE

The library view — and the whole point of the rewrite: file actions that behave like a
desktop app.

Steps:
1. `ListsPageView` / `ListsPageViewModel` — one card per list in the workspace with its
   name, category and item counts and a progress bar; selecting one opens it in the
   checklist page.
2. Commands: `NewList`, `OpenList`, `Duplicate`, `Rename`, `Delete` (confirmation through
   `ContentDialog`), `Refresh`, `RevealWorkspaceFolder`.
3. File commands through `IFileDialogService`: **Importer un fichier…**
   (`.json`/`.md`/`.markdown`/`.txt`, copied into the workspace),
   **Exporter en JSON…**, **Exporter en Markdown…**, **Coller une liste…** (a
   `ContentDialog` with a `TextBox`, parsed by `ListTextReader`).
4. Drag and drop of `.json` / `.md` files **onto the window** imports them.
5. Every outcome — imported, exported, failed — is reported through `IInfoBarService` with
   the right `InfoBarSeverity`; a cancelled picker is silent.
6. Tests: ViewModel-level, with fake `IFileDialogService` / `IContentDialogService` /
   `IInfoBarService` doubles and a temporary workspace.

Acceptance criteria:
- Importing `liste-judith.json` adds a list of 8 categories / 94 items to the workspace and
  leaves the source file untouched.
- Exporting that list and byte-comparing with the fixture passes.
- A malformed file produces a readable French error in the InfoBar and changes nothing.
- Deleting a non-empty list asks first, and only `DialogResult.Primary` proceeds.

## PHASE07 — Checklist page & progress

**Status:** DONE

Steps:
1. `ChecklistPageView` / `ChecklistPageViewModel` — header (list name, overall progress bar
   and `done / total`), one card per category with its own count and a collapse chevron, one
   row per item with a checkbox and its label.
2. `CategoryViewModel` / `ItemViewModel` wrapping the Core model, raising only what changed
   so ticking one row does not rebuild the page.
3. A finished category is marked as such (accent border + `EnigmaSuccessBrush` count).
4. Per-category and whole-list **Tout cocher / Tout décocher**.
5. Collapsed state is remembered per list in the settings file.
6. Empty states: no list open, and a list with no category.
7. Every change goes through `ListOperations` and triggers the debounced autosave.

Acceptance criteria:
- Loading the Judith list renders 8 category cards and 94 rows.
- Ticking a row updates the category count, the overall count and the file on disk (after a
  flush), and nothing else re-renders.
- `Tout décocher` on the list clears all 94 and reports the number changed.
- Tests cover the toggle, both `SetAllDone` scopes, progress recomputation and collapse
  persistence.

## PHASE08 — Edit mode & undo

**Status:** DONE

Steps:
1. An edit-mode toggle in the page header (pencil icon, `Ctrl+E`, persisted) that reveals
   the structural controls and leaves the everyday view clean.
2. Add / rename / delete a category; add / rename / delete an item; inline rename committed
   with Enter, cancelled with Escape; a quick-add box per category that keeps focus for the
   next item.
3. Move up / move down buttons on every item and category, disabled at the bounds, with an
   item hopping into the neighbouring category at the top or bottom (the `MoveItemBy`
   semantics).
4. Deleting a category that still holds items, or a list, asks through `ContentDialog`
   first.
5. Single-level undo: `UndoCommand` (`Ctrl+Z`, toolbar button) restoring the last delete
   from its undo descriptor, with an InfoBar saying what was deleted.
6. Renaming the list itself, from the header.

Acceptance criteria:
- Add 3 items, rename one, delete one, undo → the list is identical to the original
  (asserted over the model).
- Move buttons produce exactly the same result as the equivalent `ListOperations` call,
  bounds included.
- Deleting a non-empty category without confirming changes nothing.
- Tests cover every command, including the disabled states.

## PHASE09 — Drag & drop reordering

**Status:** DONE

Steps:
1. A drag handle on each item row and each category card (visible in edit mode), starting an
   Avalonia `DragDrop` operation with a typed payload.
2. Drop targets: between rows within a category, onto another category (an item changes
   category), and between category cards.
3. A drop indicator line while dragging, and the original order restored when the drag is
   cancelled with Escape.
4. Dropping is expressed in slot indices and committed through `MoveItemToSlot` /
   `MoveCategoryToSlot`, so the gesture layer holds no ordering logic.
5. Autosave fires once per completed drop, never during the drag.

Acceptance criteria:
- The slot conversions are unit-tested at ViewModel level for every case: same category
  above/below, into another category, first and last positions, and a category card.
- A cancelled drag leaves the model untouched.
- Keyboard reordering from PHASE08 still works and is still the accessible path.
- Zero warnings.

## PHASE10 — Settings page, theme & README

**Status:** TODO

Steps:
1. `SettingsPageView` / `SettingsPageViewModel` built from `SettingsCard` /
   `SettingsCardExpander`: theme (System / Dark / Light, applied immediately), workspace
   folder (shown, changeable through `IFolderDialogService`, with the lists reloaded after
   the change), open the workspace folder, and an "À propos" card with the version and the
   JSON format.
2. `README.md` — what the app is, how to run it, where lists live, the JSON and Markdown
   formats, the compatibility guarantee with the `Lists` web app, the keyboard shortcuts,
   and how to run the tests.
3. Final pass: every keyboard shortcut wired on the window, `AutomationProperties.Name` on
   every icon-only button, and the French strings all sourced from `Strings`.

Acceptance criteria:
- Switching the theme re-colours the whole window with no restart, and the choice survives
  one.
- Changing the workspace folder reloads the lists from the new location and persists.
- `README.md` documents the format precisely enough to write a compatible file by hand.
- The full suite is green and the whole solution builds with zero warnings.

## Out of scope

- Any server, account, cloud sync or network access of any kind.
- Installer / packaging (MSI, MSIX, AppImage, Flatpak) and publishing — a separate work item
  for `dotnet-release`.
- A mobile or browser build; the web app already covers the phone.
- Due dates, reminders, notifications, tags, sub-tasks, attachments, multi-user editing.
- Undo history beyond a single level.
- Migrating the browser's `localStorage` library automatically — the web app exports files,
  and importing them is one click here.
- Changing the JSON schema, in any way, for any reason.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What replaces `localStorage`? | A workspace folder of plain `.json` list files | The storage format *is* the interchange format, which is exactly the complaint being fixed; the folder can be put in a synced drive | A single container file (re-introduces import/export), SQLite (overkill, breaks compatibility) |
| One file per list, or one file for the library? | One file per list | A list is what the user sends, opens and backs up; a library file would need its own format the web app cannot read | The web app's `liste.library` shape, which is storage-only |
| Open a file in place, or import it? | Import a copy into the workspace, export to write elsewhere | Matches the web app's semantics, keeps one storage location, and avoids a document-dirty model for a checklist that autosaves | Full document model with per-file dirty state and Save/Save As |
| How compatible is "100 %"? | Byte-identical output, asserted against the committed sample | A testable contract instead of an intention; it also proves key order and escaping | Field-level equality only (would silently drift on escaping and indentation) |
| Generated id shape? | The web app's `p-<b36 time>-<b36 counter>-<b36 random>` | Files written by either app stay indistinguishable | GUIDs (valid but visibly foreign in a shared file) |
| Markdown support? | Kept, import and export | It is the format these lists are written in by hand, and the parser is small and already specified | JSON only |
| UI language? | French, one `Strings` class | The content, the household and the source app are French; one edit switches it | English UI, a runtime language switcher (no second language asked for) |
| MVVM style? | `CommunityToolkit.Mvvm` without source generators | House rule (`communitytoolkit-mvvm`) | `[ObservableProperty]` / `[RelayCommand]`, ReactiveUI |
| Undo surface? | `Ctrl+Z` command + InfoBar message, confirmation dialog before destructive deletes | Enigma's `InfoBar` has no action button, and `Ctrl+Z` is what a desktop user reaches for | A toast with an "Annuler" button (needs a control the library does not ship) |
| Reordering? | Move buttons + keyboard first (PHASE08), drag & drop after (PHASE09) | The accessible path lands first and the gesture layer holds no ordering logic | Drag & drop only (unusable by keyboard, untestable) |
| Page layout? | A rail with Liste · Listes and a Paramètres footer | Two working surfaces plus preferences is exactly what the app has; a ribbon or docking would be furniture | Ribbon, DockingHost, a single page with a list switcher |
| Theme default? | `Dark` at startup, System/Dark/Light preference persisted | `Enigma.Avalonia.Desktop` defines Dark and Light dictionaries only, so `Default` on an unresolvable platform leaves the window unpainted — the sibling app hit exactly this | `RequestedThemeVariant="Default"` |
| Test strategy? | Core tested directly and thoroughly; App tested at ViewModel level plus a render smoke test | The value is in the model and the file layer; pixel-level UI tests are slow and brittle | Full UI automation, no App tests at all |
| Where does `Enigma.Tasks.Core` live? | Its own `net10.0` library, app-internal | Keeps the model DOM-free and unit-testable, mirrors `Enigma.GitClient` | Everything in the App project, or a NuGet-published `netstandard2.0` library nobody consumes |
| Packaging? | Out of scope | Not asked for, and `dotnet-release` owns it as its own work item | Ship a WixSharp MSI profile in this run |
