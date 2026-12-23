# FEATURE-9720 — Back up and restore as JSON

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-9720-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-23-feature-02e1-plus-3

## Objective

Whichever database is in use, local or remote, the user can write every list and catalog to one JSON file
and add the content of such a file to the database in use. It is a backup, and it is also how lists move
from the local file to the remote database or back.

## Context & constraints

- Build after FEATURE-02E1 and FEATURE-3FE9: the commands live in the settings' **Database** section and
  use its `IDatabaseSwitcher` to flush and to read the lists again.
- One list can already be exported (JSON, Markdown) and imported, on both applications. That stays as it
  is: this item adds the whole-database file beside it.
- A list in the backup is written exactly as `ListJsonSerializer` writes a list file, so nothing new has
  to be validated: `ListJsonSerializer.Normalize(JsonElement)` reads each one.
- The stores already show what the current person may see: `IWorkspaceStore.LoadAsync` and
  `ICatalogStore.LoadAsync` are the source, `AddAsync` the destination.
- The desktop works with paths (`IFilePicker` returns a path, `AtomicFile` writes it); the phone works with
  streams (`IPickedFile.OpenReadAsync` / `OpenWriteAsync`). The service offers both, as `IWorkspaceStore`
  does.

**Rules for every phase**

- `dotnet build Enigma.Tasks.slnx` ends with zero warnings and zero errors, XAML warnings included.
  `dotnet test --solution Enigma.Tasks.slnx` passes.
- Every `using` at file scope. No MVVM source generators. XML documentation on public members. Core awaits
  with `ConfigureAwait(false)`, the applications do not. Public async methods end with
  `CancellationToken cancellationToken = default`.
- JSON is written with `Utf8JsonWriter` and read with `JsonDocument`: no reflection-based serializer, the
  Android build is trimmed.
- Every word on screen is a constant in the application's `Resources/Strings.cs` (Desktop: formatted ones
  in `Resources/Messages.cs`) or a sentence Core returns.
- No test writes outside a temporary folder. `README.md`'s test count is set to the number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What does "export things" cover? | Every list and every catalog the current person sees, in one file | Per-list export exists; a file per database is what a backup and a move between databases need | Choosing lists one by one (the list export does that) |
| File shape | `{ "format": "enigma-tasks-backup", "version": 1, "lists": [ … ], "catalogs": [ … ] }`, each entry a list file | Reuses the one format the applications and the *Listes* web app validate | A new per-item shape; a ZIP of list files (a dependency and a picker for nothing) |
| What does import do with what is already there? | It adds, always: nothing is replaced, nothing deleted | Cannot lose data; importing twice only gives duplicates one can delete | Replace everything (one wrong click empties a shared database); match by name |
| Identities | New ones for the lists; categories and items keep theirs | List identities belong to a database; the rest is the list's content | Keeping list identities (collides with the lists still there) |
| Sharing and owners | Not written. Imported lists belong to whoever imports | Names in one database mean nothing in another | Exporting members |
| A date in the file or its name | None: the file is the content and nothing else; the suggested name is `Enigma.Tasks backup.json` | Deterministic, testable, no clock to inject | `exportedAt`, dated names |
| A bad entry in the file | Nothing is imported; the message says which entry | All or nothing is the only outcome a user can reason about | Importing the good ones |
| Size bound | 16 MB | Four times the bound of a single list, and still refuses a video picked by mistake | No bound |
| Where are the commands? | In the Database section of the settings, on both applications | They are about the database, not about a list | The lists page's toolbar |

## Design

**The file**, UTF-8 without a byte-order mark, indented:

```json
{
  "format": "enigma-tasks-backup",
  "version": 1,
  "lists": [
    { "schemaVersion": 1, "name": "Groceries", "categories": [ { "id": "c1", "name": "Fruit", "items": [ { "id": "i1", "text": "Apples", "done": true } ] } ] }
  ],
  "catalogs": []
}
```

**Reading it**, in this order, each refusal a `ListValidationException` whose message is ready to show:

| Found | Code | Message |
|---|---|---|
| More than 16 MB | `backup-too-large` | `This file is too large to be a backup (more than 16 MB).` |
| Not JSON | `backup-not-json` | `This file is not JSON.` |
| An object with `categories` and no `format` | `backup-is-a-list` | `This file is one list, not a backup: import it from the lists page.` |
| Anything else without `"format": "enigma-tasks-backup"`, or `lists` / `catalogs` present and not arrays | `backup-not-a-backup` | `This file is not an Enigma.Tasks backup.` |
| `version` above 1 | `backup-from-the-future` | `This backup was written by a newer version of the application.` |
| An entry `Normalize` refuses | the entry's own code, path `lists[2]` or `catalogs[0]` | `List 3 of the backup: ` (or `Catalog 1 of the backup: `) + the entry's message |

A missing `lists` or `catalogs` is an empty one. A missing `version` is 1.

## PHASE01 — Backup file: everything in one JSON

**Status:** DONE
**Branch:** `feature/feature-9720-phase01-backup-file`

Core, plus one registration in each application. Nothing is visible yet.

1. New folder `src/Enigma.Tasks.Core/Backup/`, namespace `Enigma.Tasks.Core.Backup`:
   - `public sealed record BackupContent(IReadOnlyList<TaskList> Lists, IReadOnlyList<TaskList> Catalogs)`.
   - `public sealed record BackupSummary(int Lists, int Catalogs)`.
   - `public static class BackupFile`: `Format = "enigma-tasks-backup"`, `Version = 1`,
     `MaxBytes = 16 * 1024 * 1024`, `SuggestedName = "Enigma.Tasks backup.json"`;
     `static string Write(BackupContent content)` — `Utf8JsonWriter`, indented, each list written with
     `JsonDocument.Parse(ListJsonSerializer.Serialize(list)).RootElement.WriteTo(writer)` so the whole file
     is indented alike; `static BackupContent Read(string text, ListJsonSerializer json)` — *Design*'s
     table.
   - `public interface IBackupService`:
     `Task<BackupSummary> ExportAsync(string destinationPath, CancellationToken cancellationToken = default)`,
     `Task<BackupSummary> ExportAsync(Stream destination, CancellationToken cancellationToken = default)`,
     `Task<BackupSummary> ImportAsync(string sourcePath, CancellationToken cancellationToken = default)`,
     `Task<BackupSummary> ImportAsync(Stream source, CancellationToken cancellationToken = default)`.
   - `public sealed class BackupService : IBackupService`, constructor
     `(IWorkspaceStore lists, ICatalogStore catalogs, ListJsonSerializer json)`.
     - Export: `LoadAsync` on both stores (their order, by name, is the file's order), `BackupFile.Write`,
       then `AtomicFile.WriteAsync` for a path, or the UTF-8 bytes and a flush for a stream. The summary
       counts what was written.
     - Import: read at most `MaxBytes` (the bounded loop of `WorkspaceStore.ReadBoundedAsync`, with this
       bound and *Design*'s first message), `BackupFile.Read` — the whole file is understood before
       anything is added — then `AddAsync` for each list, in order, then for each catalog. A storage
       failure part-way is thrown as it is; what was added before it stays.
2. Both applications' `AddTasksCore`: `services.AddSingleton<IBackupService, BackupService>();`.
3. Tests, `tests/Enigma.Tasks.Core.UnitTests/`: new `BackupFileTests.cs` — one case per row of *Design*'s
   table, the entry message naming the right position; a file without `lists` reads as none; `Write` then
   `Read` gives the same lists, ticks included. New `BackupServiceTests.cs`, over a temporary database — an
   empty database exports a valid file with two empty arrays; export, import into another empty database,
   export again: the two files are byte for byte the same; importing twice doubles the lists and changes
   none of the first; a file with one bad list adds nothing; catalogs come back as catalogs, unticked; the
   stream and the path variants write the same bytes. Both `CompositionRootTests`: the container resolves
   `IBackupService`.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors; `grep -rn "JsonSerializer\.\(Serialize\|Deserialize\)" src/Enigma.Tasks.Core/Backup` prints
nothing.

## PHASE02 — Desktop: export and import a backup

**Status:** TODO
**Branch:** `feature/feature-9720-phase02-desktop-backup`

1. `src/Enigma.Tasks.Desktop/Services/IFilePicker.cs` and `FilePicker.cs`:
   `Task<string?> PickBackupDestinationAsync(CancellationToken cancellationToken = default)` — a save
   dialog titled `Strings.BackupExportTitle`, JSON filter, `BackupFile.SuggestedName` suggested — and
   `Task<string?> PickBackupToOpenAsync(CancellationToken cancellationToken = default)` — an open dialog
   titled `Strings.BackupImportTitle`, JSON filter, one file. Written like the two existing methods. Update
   the picker double in the tests.
2. New `src/Enigma.Tasks.Desktop/ViewModels/Pages/BackupViewModel.cs`, `sealed`, on `ViewModelBase`,
   constructor `(IBackupService backup, IFilePicker picker, IDatabaseSwitcher switcher, IInfoBarService infoBar)`,
   registered as a singleton:
   - `ExportCommand`: `switcher.FlushAsync()` (the file must hold the last tick), pick — nothing picked,
     nothing done — `backup.ExportAsync(path)`, then a success report, `Messages.BackupExported`.
   - `ImportCommand`: pick, `backup.ImportAsync(path)`, `switcher.ReloadAsync()`, then a success report,
     `Messages.BackupImported`. When the import throws, the lists are still read again, so that whatever
     did arrive shows.
   - Both are disabled while either runs. `ListValidationException`, `IOException` and
     `UnauthorizedAccessException` are reported as errors, title `Strings.BackupTitle`, the exception's
     message. A sentence returned by `ReloadAsync` is reported as an error too.
3. `SettingsPageViewModel`: a fourth constructor parameter, `BackupViewModel backup`, exposed as `Backup`.
4. `Views/Pages/SettingsPageView.axaml`, in the Database card, under the local and remote panels: a
   one-pixel `Border` in `EnigmaBorderSubtleBrush`, `Strings.BackupHint` as a caption, and two buttons side
   by side bound to `Backup.ExportCommand` and `Backup.ImportCommand`, each an icon (`TrayArrowUp`,
   `TrayArrowDown`, `IconSizeSmall`) and a text, with `AutomationProperties.Name`.
5. `Resources/Strings.cs`:
   - `BackupTitle = "Backup"`, `BackupExport = "Export everything…"`, `BackupImport = "Import a backup…"`
   - `BackupExportTitle = "Export every list and catalog"`, `BackupImportTitle = "Import a backup"`
   - `BackupHint = "One JSON file holds every list and catalog of the database in use. Importing adds them to the database in use and replaces nothing — it is also how lists move between this computer and the remote database."`

   `Resources/Messages.cs`: `BackupExported(int lists, int catalogs, string fileName)` →
   `3 lists and 1 catalog written to "name.json".`; `BackupImported(int lists, int catalogs)` →
   `3 lists and 1 catalog added.` — singular and plural as `Messages.Composition` does.
6. `README.md`: in the Database account, a paragraph *Backing up, and moving between databases* (export
   everything, switch the toggle, import); in *The file format*, a third subsection *Backup — every list
   in one file* showing *Design*'s example and saying that each entry is a list file. *Where your lists
   live*'s advice to copy `tasks.db` now also names the export. `RELEASENOTES.md`, 3.0.0, *New Features*:
   one bullet.
7. Tests: new `BackupViewModelTests.cs` — the export lands at the picked path and holds an edit that was
   still pending; a dismissed dialog does nothing and reports nothing; an import adds the cards and
   reports the counts; a file that is one list reports *Design*'s sentence and adds nothing; both commands
   are disabled while one runs. `SettingsPageViewTests`: both buttons are there, by automation name.

Acceptance: the suites pass; the two buttons are inside the Database card (read the markup).

## PHASE03 — Phone: export and import a backup

**Status:** TODO
**Branch:** `feature/feature-9720-phase03-phone-backup`

`Enigma.Tasks.Mobile` only.

1. New `src/Enigma.Tasks.Mobile/ViewModels/Pages/BackupViewModel.cs`, `sealed`, on `ObservableObject`,
   constructor `(IBackupService backup, IFilePicker picker, IDatabaseSwitcher switcher, INotificationService notifications)`,
   registered as a singleton:
   - `ExportCommand`: `switcher.FlushAsync()`, `picker.PickSaveTargetAsync(BackupFile.SuggestedName)` —
     nothing picked, nothing done — the stream of `OpenWriteAsync`, `backup.ExportAsync(stream)`, then
     `Strings.BackupExported` with the two counts.
   - `ImportCommand`: `picker.PickFilesToOpenAsync()`; each picked file in turn through `OpenReadAsync`
     and `backup.ImportAsync(stream)`, the counts summed; `switcher.ReloadAsync()`; then
     `Strings.BackupImported`. A file that is refused stops the import there:
     `Strings.BackupRefused` with its name and the message, after the reload.
   - Every `IPickedFile` and stream is disposed. `IsBusy` disables both commands.
2. `SettingsPageViewModel`: a fifth constructor parameter, `BackupViewModel backup`, exposed as `Backup`.
3. `Views/Pages/SettingsPage.axaml`: in the Database section, a second card under the first:
   `Strings.BackupHint` as a caption, then two `Button Classes="outline"`, stretched, bound to
   `Backup.ExportCommand` and `Backup.ImportCommand`.
4. `Resources/Strings.cs`: `BackupExport = "Export everything"`, `BackupImport = "Import a backup"`,
   `BackupHint` as on the desktop with "this phone" for "this computer",
   `BackupExported = "{0} lists and {1} catalogs exported."`,
   `BackupImported = "{0} lists and {1} catalogs added."`,
   `BackupRefused = "{0} could not be imported: {1}"`.
5. `README.md`, *On Android*: one bullet. `RELEASENOTES.md`: PHASE02's bullet names the phone too.
6. Tests: new `BackupViewModelTests.cs`, with `FakeFilePicker` — the export writes the file the picker
   handed out; nothing picked does nothing; an import of two files adds both and reports the sum; a file
   that is one list reports `BackupRefused` with *Design*'s sentence. A render test shows the settings
   page with the backup card in both themes.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors.

## Out of scope

- Restoring in the sense of replacing what is there; merging or recognising duplicates.
- Automatic or scheduled backups; encrypting the file.
- Markdown for the whole database; reading a backup through the lists page's *Import*.
- Writing owners, members or list identities to the file.
- Copying from one database to the other in one step, without a file.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authentication/authorization | The file is clear text holding the lists and nothing else: no name, no connection, no password. It holds what the current person sees, shared lists included |
| Input validation & abuse cases | 16 MB bound before parsing; every entry through the existing list validation; all or nothing |
| Performance & scalability targets | One read of each store to export; one insert per list to import, each a few statements. Fine for hundreds of lists |
| Concurrency | Pending edits are flushed before an export; the two commands exclude each other |
| Error handling & resilience | A refused file adds nothing. A storage failure part-way keeps what was added, and the lists are read again so it shows |
| UX edge cases | Dismissed picker, empty database, a list file picked by mistake, a file from a newer version, importing twice |
| Accessibility & internationalization | Automation names on the buttons; counts worded for one and for several on the desktop. English only |
| Observability | None added |
| Data migration & compatibility | `version` in the file, and a refusal of newer ones, leave room for a later shape. The list format itself is unchanged |
| Deployment & operations | Nothing to deploy. The README presents the file as the way to back up a remote database |
| Licensing & third-party dependencies | None added |
| Testing | File and service in Core with a byte-for-byte round trip; view models in both applications; render test on the phone |
| Documentation | README (Database account, file format, Android) and release notes in PHASE02 and PHASE03 |
