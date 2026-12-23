# FEATURE-3FE9 — One Database section in settings

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-3fe9-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-23-feature-02e1-plus-3

## Objective

In the settings of both applications, one **Database** section replaces *Your lists* and *Remote database*:
a toggle chooses between the local file and the remote PostgreSQL database, the local side shows where the
file is and nothing else, and the remote side is a form somebody can fill in without knowing Npgsql — a
name, one connection string with `%password%` where the password goes, and the password.

## Context & constraints

- Build after FEATURE-02E1: it provides `AppSettings.Database`, `RemoteDatabaseSettings.ProfileName`,
  `ActiveListRepository`, `Profiles.Check` and the reactions to a failed read.
- Today: the desktop Settings page has a *Your lists* card (path, *Open the folder*) and a *Remote
  database* card (a masked paste box with *Fill in*, then host, port, database, user name, password,
  additional parameters). The phone has a *Your lists* section, a *Remote database* section and a
  separate Remote database page with the same form.
- The local file's place is already fixed (`AppPaths`: `Enigma.Tasks/tasks.db` on the desktop,
  `Enigma.MobileTasks/tasks.db` on the phone) and `SqliteDatabase` already creates the folder, the file and
  the tables on first use. Nothing to add there; a test in PHASE03 pins it.
- **The password is the only secret a connection string holds here.** The other one PostgreSQL knows,
  `SSL Password` (the passphrase of a client key), is refused and stays refused.
- FEATURE-C091 and CODE-REVIEW-875C stand: the password is never written to `settings.json`, is only sent
  to the host, port and user it was entered for, a pasted password does not stay readable on screen, and
  typed secrets are forgotten when the page is left.

**Rules for every phase**

- `dotnet build Enigma.Tasks.slnx` ends with zero warnings and zero errors, XAML warnings included.
  `dotnet test --solution Enigma.Tasks.slnx` passes.
- Every `using` at file scope. No MVVM source generators. XML documentation on public members. Core awaits
  with `ConfigureAwait(false)`, the applications do not. Public async methods end with
  `CancellationToken cancellationToken = default`.
- Every word on screen is a constant in the application's `Resources/Strings.cs` (Desktop: formatted ones
  in `Resources/Messages.cs`) or a sentence Core returns. A constant nothing uses any more is deleted.
- Brushes are `{DynamicResource Enigma…Brush}`; every `DataTemplate` and page root has `x:DataType`; every
  input has an `AutomationProperties.Name`.
- No test opens a network connection, the keyring or the developer's data folder: in tests the "remote"
  repository is a second `SqlListRepository` over another temporary SQLite file.
- `README.md`'s test count is set to the number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What is saved for a connection? | The same fields as today (`RemoteDatabaseSettings`). The connection string on screen is a *view* of them, written by `ToTemplate` and read by `TryParse` | Keeps every check FEATURE-C091 and CODE-REVIEW-875C built; `%password%` is never replaced in text | Saving the template text and substituting the password (breaks, or injects keys, on `;`, `=` or a quote) |
| What stands for the password? | `%password%`, as the draft wrote it | The owner's own wording | `{password}`, `****` |
| A string pasted with its real password | The password moves to the password box and the text becomes the template, at once | A password must not stay readable on screen, nor reach `settings.json` | A masked box (the string could not be read or edited, the point of the request) |
| A `postgresql://` address | Accepted in the same box and rewritten as `Key=Value;` | It is what Neon and Supabase hand out | A second box and a *Fill in* button |
| Is the box masked? | No | It holds no secret once the password has moved out | — |
| Toggle or two buttons? | A `ToggleSwitch`, off = local, on = remote | The draft asks for a bool toggle | Radio buttons |
| When does the toggle take effect? | Immediately: it writes `AppSettings.Database` and reads the lists again | A toggle that needs a second button is not a toggle | Validating first and springing back (the form to fix the connection would hide with it) |
| Remote chosen but unusable | The lists are emptied and one sentence says why; nothing is written anywhere | Showing the local lists while "remote" is on would send edits nowhere | Falling back to local silently |
| *Open the folder* | Removed, with `ISystemInterop` | The owner finds it poor; the path stays, selectable | Keeping the button |
| Where is the name asked? | In the remote form, required to save | It only means something on a shared database | A first-start prompt |
| Phone layout | The toggle and a summary on the Settings page; the form stays on its own page | A form with a keyboard needs the room | Everything inline |
| Pending edits at a switch | Written to the database in use until then, before the setting changes | Nothing typed is lost, and nothing lands in the wrong database | Dropping them |

## Design

**The connection string box** (both applications). `PostgresConnectionString.ToTemplate(settings)` writes
`Host=…;Port=…;Database=…;Username=…;Password=%password%`, then the saved parameters;
`PostgresConnectionString.TryParse` reads it back, a password equal to `%password%` meaning "none given".
The view model keeps three boxes: `ProfileName`, `ConnectionText`, `Password`.

- *Reading the form*: `TryParse(ConnectionText)`; a failure is reported with its sentence. The connection is
  `import.Settings with { ProfileName = ProfileName.Trim() }`; the password is `import.Password` when the
  text held a real one, else the password box (empty meaning "the one already known", as today).
- *A password in the text*: when `ConnectionText` changes by more than one character (a paste, not a
  keystroke), parses, and is a URI or holds a real password, the view model sets `Password` to it when
  there is one, replaces `ConnectionText` with `ToTemplate(import.Settings)`, and shows
  `Messages.RemoteImported(import)` (Mobile: its existing equivalent) when that has something to say. A
  password typed character by character is left alone until *Test* or *Save* reads the form.
- *Save*: `Profiles.Check(ProfileName)` first, its sentence reported; then read the form, then
  `IRemoteDatabaseService.SaveAsync`. On success the boxes show what was saved (`Show`) and `Password` is
  emptied.
- *Leaving the page* (`ForgetTypedSecrets`): `Password` is emptied and the other two boxes show the saved
  connection again, which drops a string that was typed but not saved.

**The switch** (one small service per application, `IDatabaseSwitcher`):

```csharp
public interface IDatabaseSwitcher
{
    DatabaseKind Current { get; }                                                        // AppSettings.Database
    Task FlushAsync(CancellationToken cancellationToken = default);                      // lists, then catalogs
    Task<string?> ReloadAsync(CancellationToken cancellationToken = default);            // null, or why it failed
    Task<string?> UseAsync(DatabaseKind kind, CancellationToken cancellationToken = default);
}
```

`ReloadAsync` reads the lists then the catalogs; on `IOException` or `UnauthorizedAccessException` it empties
both and returns the message. `UseAsync` does nothing for the kind already in use; otherwise `FlushAsync`,
`settings.UpdateAsync(s => s with { Database = kind })`, `ReloadAsync`.

**The toggle**: `UseRemote` starts as `Current == Remote`. Changing it runs `UseAsync`; the task is kept in
`internal Task LastSwitch` for tests, as the phone's theme choice does with `LastChange`. A failure is
reported, except "remote chosen and no connection saved yet", where the form's status line already says
what to do. The toggle is disabled while the switch runs and stays where the user put it.

**Saving or removing the connection while the remote database is in use**: `FlushAsync` before, `ReloadAsync`
after, its sentence reported when it fails — except after a removal, where empty lists are the expected
result.

## PHASE01 — Connection string with %password%

**Status:** DONE
**Branch:** `feature/feature-3fe9-phase01-password-placeholder`

Core only: `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs` and its tests.

1. `public const string PasswordPlaceholder = "%password%";`
2. `public static string ToTemplate(RemoteDatabaseSettings settings)`: `""` when `Host` is blank. Otherwise
   an `NpgsqlConnectionStringBuilder` given `Host`, `Port`, `Database`, `Username` and
   `Password = PasswordPlaceholder`, its `ConnectionString`, then `";" + settings.Parameters` when there
   are any. The builder quotes the values; nothing is concatenated but the saved parameters.
3. `TryParse`, in `ReadUri` and in `ReadKeyValues`: a password equal to the placeholder
   (`StringComparison.OrdinalIgnoreCase`) gives `Password: null`.
4. `Check`, reworded for a single box:
   - `The connection string needs the server's host name: Host=…`
   - `The port must be a number between 1 and 65535.` (unchanged)
   - `The connection string needs the database's name: Database=…`
   - `The connection string needs the user name: Username=…`

   `CheckParameters`: `The connection string: ` + the builder's message;
   `The connection's other parameters cannot name the host, the database, the user name or the password a second time.`;
   `SSL Password cannot be used: it would be saved in clear.`
5. `PostgresConnectionStringTests`: `TryParse(ToTemplate(s))` gives `s` back (compare with
   `PasswordSaved` and `ProfileName` at their defaults) for a plain connection, for one with parameters
   (`SSL Mode=VerifyCA;Timeout=20`), for a non-default port and for a host that needs quoting; the template
   contains `Password=%password%` and never a real password; a template parses with `Password` null;
   `postgresql://u:%password%@h/d` parses with `Password` null; a real password is still returned;
   `SSL Password` is still named in `Ignored` and absent from the settings; a blank connection gives `""`.
   Update the tests that quote the old sentences, in Core and in both applications.

Acceptance: the suites pass; `grep -n "use the fields" -r src` prints nothing.

## PHASE02 — Desktop: connection string form

**Status:** DONE
**Branch:** `feature/feature-3fe9-phase02-desktop-connection-form`

The *Remote database* card keeps its place for one more phase; its content becomes *Design*'s form.

1. `src/Enigma.Tasks.Desktop/ViewModels/Pages/RemoteDatabaseViewModel.cs`: remove `Host`, `Port`,
   `Database`, `Username`, `Parameters`, `FillCommand`, `OnFill` and `Read`. Add `ProfileName`. Implement
   *Design*: the `ConnectionText` setter (a private flag stops it reacting to its own rewrite), reading
   the form, *Save*, `Show(settings)` (`ProfileName` and `ToTemplate`), `ForgetTypedSecrets`.
2. `Views/Pages/SettingsPageView.axaml`, inside the remote card, top to bottom: caption and box for
   `Strings.RemoteName` with `Strings.RemoteNameHint` under it; caption and box for
   `Strings.RemoteConnection` — not masked, `TextWrapping="Wrap"`, `AcceptsReturn="False"`,
   `PlaceholderText` `Strings.RemoteConnectionExample` — with `Strings.RemoteConnectionHint` under it;
   the password box as today; the status line; *Test connection*, *Save*, *Remove*.
3. `Resources/Strings.cs`: add
   - `RemoteName = "Your name"`
   - `RemoteNameHint = "Everyone who uses this database chooses a different name. Use the same one on your phone and your computer to find the same lists."`
   - `RemoteConnection = "Connection string"`
   - `RemoteConnectionExample = "Host=db.example.com;Database=tasks;Username=me;Password=%password%"`
   - `RemoteConnectionHint = "Leave %password% where the password goes: the password itself is typed below and kept by the system, never in this text. A postgresql:// address pasted here is rewritten this way."`

   Delete the constants of the removed boxes and of *Fill in*.
4. Tests. `RemoteDatabaseViewModelTests`: a saved connection is shown as its template and its name; a URI
   with a password set in one go leaves the template in `ConnectionText` and the password in `Password`;
   the same text set one character at a time is left as typed, and *Save* still keeps the password out of
   the saved settings; *Save* without a name reports `Enter your name.` and saves nothing; *Save* then
   shows the template again with an empty password box; `ForgetTypedSecrets` restores the saved text.
   New `SettingsPageViewTests.cs` (headless, after `ListsPageViewTests.cs`): setting the connection box's
   `Text` to a URI with a password ends, once the dispatcher has run, with the template in the box. **If
   the box keeps the pasted text** — the binding ignoring a change made during its own write — make the
   rewrite with `Dispatcher.UIThread.Post` and let the view model tests run the dispatcher.
5. `README.md`, *Remote database*: the first bullet describes the name, the single connection string with
   `%password%`, and that a pasted `postgresql://` address is rewritten; the bullet on *Additional
   parameters* says they are written in the same string.

Acceptance: the suites pass; `grep -n "FillCommand\|RemoteFill" -r src/Enigma.Tasks.Desktop` prints nothing.

## PHASE03 — Desktop: one Database section

**Status:** DONE
**Branch:** `feature/feature-3fe9-phase03-desktop-database-section`

1. `src/Enigma.Tasks.Desktop/Services/`: `IActiveListService.ClearAsync(CancellationToken cancellationToken = default)`
   — no entries, `EntriesChanged`, `OpenAsync(null)`. New `IDatabaseSwitcher` and
   `DatabaseSwitcher(ISettingsService settings, IActiveListService lists, IActiveCatalogService catalogs)`
   as in *Design*, registered as a singleton.
2. Rename `RemoteDatabaseViewModel` to `DatabaseViewModel` (file, tests, registration), constructor
   `(IRemoteDatabaseService remote, IDatabaseSwitcher switcher, IInfoBarService infoBar, IContentDialogService dialogs)`.
   Add `UseRemote` and `LastSwitch`, and the flush and reload around *Save* and *Remove*, as in *Design*.
   Reports use `Strings.DatabaseHeader` as their title.
3. `SettingsPageViewModel`: constructor `(ISettingsService settings, DataLocation location, DatabaseViewModel database)`;
   `Remote` becomes `Database`; `RevealFolderCommand` and its handler go. Delete `Services/ISystemInterop.cs`,
   `Services/SystemInterop.cs`, their registration, and `RecordingSystemInterop` in the tests.
4. `Views/Pages/SettingsPageView.axaml`: the two cards become one `SettingsCardExpander`
   (`Header` `Strings.DatabaseHeader`, `Description` `Strings.DatabaseDescription`,
   `IconData="{ei:IconGeometry Database}"`, `IsExpanded="True"`) holding, in a `StackPanel`:
   - a `ToggleSwitch`, `IsChecked="{Binding Database.UseRemote, Mode=TwoWay}"`,
     `IsEnabled="{Binding Database.IsNotBusy}"`, `OffContent` `Strings.DatabaseLocal`, `OnContent`
     `Strings.DatabaseRemote`, `AutomationProperties.Name` `Strings.DatabaseToggle`;
   - shown when `!Database.UseRemote`: the path (`SelectableTextBlock`, `DatabasePath`) and
     `Strings.DatabaseLocalHint` as a caption;
   - shown when `Database.UseRemote`: PHASE02's form, `DataContext="{Binding Database}"`,
     `x:DataType="vm:DatabaseViewModel"`.
5. `Resources/Strings.cs`:
   - `DatabaseHeader = "Database"`
   - `DatabaseDescription = "Where your lists are kept: in a file on this computer, or in a PostgreSQL database that several devices and people can reach."`
   - `DatabaseToggle = "Use a remote database"`, `DatabaseLocal = "On this computer"`, `DatabaseRemote = "Remote (PostgreSQL)"`
   - `DatabaseLocalHint = "This file is created by itself when it is not there."`
   - `RemoteNotSetUp = "Not set up yet: enter your name, the connection string and the password, then save."`

   Delete `RevealFolder`, `RemoteHeader` and `RemoteDescription`.
6. Tests. Give the desktop `TempApp` a second temporary SQLite file standing in for the server, behind an
   `ActiveListRepository`, and a repository double that always throws `ListStorageException`.
   New `DatabaseSwitcherTests`: a pending edit is written to the database in use before the switch; the
   lists shown afterwards are the other file's; a failing remote empties the lists and returns the
   sentence; switching to the kind in use does nothing. `DatabaseViewModelTests` (renamed): turning the
   toggle on with nothing saved writes `Remote`, empties the lists and reports nothing; with a failing
   remote it reports once; turning it off brings the local lists back; *Save* while remote is in use
   reloads. `SettingsPageViewModelTests`: the reveal test goes. A Core or desktop test pins the local
   promise: with no file at the configured path, reading the lists creates the folder and the file with
   the tables. `CompositionRootTests`: the container builds `SettingsPageViewModel`.
7. `README.md`: *Where your lists live* and *Remote database* are rewritten as one account of the
   **Database** section — the toggle, the fixed place of the local file and that it is created when
   missing, the remote form, the script to run first (`database/postgresql/create-database.sql`, and the
   drop statement in its header for a database made with an earlier script), that everybody uses the same
   connection string and a different name, that an unreachable server shows empty lists and a message
   while the local file is untouched, and the password paragraphs as they are. Remove "That is all it does
   for now" and "The applications do not use them yet". `RELEASENOTES.md`, 3.0.0: the two bullets about
   the connection and the script say that lists can be kept in the remote database, chosen in *Settings*.

Acceptance: the suites pass; `grep -rn "ISystemInterop\|RevealFolder\|\"Your lists\"" src tests` prints
nothing; the Settings page has one card between *Theme* and *Format* (read the markup).

## PHASE04 — Phone: connection string form

**Status:** DONE
**Branch:** `feature/feature-3fe9-phase04-phone-connection-form`

`Enigma.Tasks.Mobile` only: PHASE02 on the Remote database page.

1. `ViewModels/Pages/RemoteDatabasePageViewModel.cs`: the same removals and additions as PHASE02 step 1.
   `Summarise` stays.
2. `Views/Pages/RemoteDatabasePage.axaml`: one card with the name (`TextInputOptions.AutoCapitalization="False"`
   is **not** set: a name is capitalised), its hint, the connection string
   (`TextBox Classes="field"`, `TextWrapping="Wrap"`, not masked, `TextInputOptions.ContentType="Url"`,
   `TextInputOptions.AutoCapitalization="False"`), its hint, and the password as today. The paste card and
   the six fields go. The status line and the three buttons stay.
3. `Resources/Strings.cs`: the five constants of PHASE02 step 3, the hint saying "kept by the phone's
   secure storage" instead of "kept by the system"; delete those of the removed boxes and of *Fill in*.
4. Tests: `RemoteDatabasePageViewModelTests` as PHASE02 step 4's view model cases;
   `RemoteDatabaseRenderTests` renders the new page in both themes and checks the three boxes by their
   automation names.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors; `grep -n "FillCommand\|RemoteFill" -r src/Enigma.Tasks.Mobile` prints nothing.

## PHASE05 — Phone: one Database section

**Status:** TODO
**Branch:** `feature/feature-3fe9-phase05-phone-database-section`

`Enigma.Tasks.Mobile` only: PHASE03 on the phone.

1. `Services/`: `IActiveListService.Clear()` — no entries, `EntriesChanged`, `Open(null)`. New
   `IDatabaseSwitcher` and `DatabaseSwitcher(ISettingsService settings, IActiveListService lists, IActiveCatalogService catalogs)`,
   registered as a singleton in `AddTasksMobile`.
2. `ViewModels/Pages/SettingsPageViewModel.cs`: constructor
   `(ISettingsService settings, INavigationService navigation, IDatabaseSwitcher switcher, INotificationService notifications)`.
   `StorageSummary` goes, with the two list services. Add `UseRemote`, `LastSwitch` and `IsSwitching`, as
   in *Design*; a failure is shown through `notifications`. `RemoteSummary` and `RemoteDatabaseCommand`
   stay.
3. `ViewModels/Pages/RemoteDatabasePageViewModel.cs`: a fifth constructor parameter, `IDatabaseSwitcher`,
   for the flush and reload around *Save* and *Remove* while the remote database is in use.
4. `Views/Pages/SettingsPage.axaml`: the *Your lists* and *Remote database* sections become one, titled
   `Strings.DatabaseSection`, one card: the `ToggleSwitch` (as PHASE03, `IsEnabled="{Binding !IsSwitching}"`);
   shown when local, `Strings.DatabaseLocalHint`; shown when remote, `RemoteSummary`, `Strings.RemoteHint`
   and the *Set up* button.
5. `Resources/Strings.cs`:
   - `DatabaseSection = "Database"`, `DatabaseToggle = "Use a remote database"`,
     `DatabaseLocal = "On this phone"`, `DatabaseRemote = "Remote (PostgreSQL)"`
   - `DatabaseLocalHint = "Your lists are in this app's private storage on the phone. Uninstalling the app deletes them: export what you want to keep."`
   - `RemoteHint = "Your lists are in a PostgreSQL database you set up, shared between your devices and with the people who use the same one."`
   - `RemoteNotSetUp = "Not set up yet."`

   Delete `StorageSection`, `StorageSummary`, `StorageHint` and `RemoteSection`.
6. Tests: the phone's `TempApp` gets the stand-in remote file as the desktop's did. New
   `DatabaseSwitcherTests` (the four cases of PHASE03). `SettingsPageViewModelTests`: the toggle cases of
   PHASE03; the storage summary tests go. `ShellRenderTests` or a new settings render test: the page
   renders in both themes with the toggle off and on.
7. `README.md`, *On Android*: the bullet about the remote database describes the toggle and the page, and
   refers to the desktop's account for the rest. `RELEASENOTES.md`: nothing more than PHASE03 wrote, unless
   it named the desktop only.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors; `grep -n "StorageSummary\|StorageSection" -r src tests` prints nothing.

## Out of scope

- Creating the PostgreSQL tables from the application, or offering to.
- Editing the remote connection while staying on the local database: turn the toggle on to see the form.
- Several saved connections; a per-device choice of local file; moving the local file.
- Copying lists from one database to the other at the switch: FEATURE-9720's backup file does it on demand.
- Remembering the open list per database: after a switch the first list opens.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authentication/authorization | The password leaves the visible box as soon as it is pasted, never reaches `settings.json`, and is still bound to its host, port, user and SSL mode. `SSL Password` stays refused |
| Input validation & abuse cases | The string is parsed by Npgsql's own builder; the name by `Profiles.Check`; a string that does not parse is reported, nothing saved |
| Performance & scalability targets | A switch is one flush and one read. No target beyond that |
| Concurrency | The toggle is disabled while a switch runs; pending saves are flushed before the setting changes |
| Error handling & resilience | An unusable remote database empties the lists and says why; the local file is never touched by a failed switch |
| UX edge cases | Remote on and nothing saved (status line, no error); save without a name; a typed-in password; leaving the page mid-edit |
| Accessibility & internationalization | Automation names on the toggle and the three boxes; captions above each box. English only |
| Observability | None added |
| Data migration & compatibility | `settings.json` gains `database` and `remoteDatabase.profileName`; a file without them reads as local and nameless. No field is removed |
| Deployment & operations | The README tells to run the creation script before turning the toggle on |
| Licensing & third-party dependencies | None added |
| Testing | View model, switcher and headless render tests; the remote side is a second SQLite file in tests |
| Documentation | README in PHASE02, PHASE03 and PHASE05; release notes in PHASE03 |
