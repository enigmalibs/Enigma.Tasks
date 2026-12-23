# FEATURE-02E1 — Profiles, sharing and remote storage

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-02e1-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-23-feature-02e1-plus-3

## Objective

The groundwork under three requests of the same draft: lists can live in the remote PostgreSQL database as
well as in the local SQLite file, they belong to a named person, a list can be shared with another person,
and two people working on the same list never overwrite each other without a word. This item changes storage
and the two applications' reactions to it. The settings screens that expose it are FEATURE-3FE9, the backup
file is FEATURE-9720, the sharing commands are FEATURE-E350: build the four in that order.

## Context & constraints

- Today the remote database stores nothing. FEATURE-C091 saves and tests a connection
  (`IRemoteDatabaseService.GetConnectionStringAsync` was left "for the next feature to call"); FEATURE-7A44
  added `database/postgresql/create-database.sql`, which no code uses. Every list is read and written through
  `IListRepository` → `SqliteListRepository`.
- A save replaces a whole list (`UPDATE lists`, `DELETE FROM categories`, re-insert). With two writers the
  last one silently wins.
- **No migration.** The owner stated that the application is in use nowhere and that the local database may
  be replaced by a fresh one. Schema 1 files are set aside, never converted.
- **No PostgreSQL server** is available to the test suites or on the build machine, and none is added. What
  only a server can prove is listed in each completion record as a follow-up for the owner.
- The import of version 1's JSON files (`Storage/Legacy`, table `legacy_imports`) stays, and stays local.
- CODE-REVIEW-875C's password guarantees are untouched: this item reads the connection string through
  `IRemoteDatabaseService.GetConnectionStringAsync` and never keeps, logs or shows it.

**Rules for every phase**

- `dotnet build Enigma.Tasks.slnx` ends with zero warnings and zero errors (read the XAML warning count
  too: `AVLN` warnings are not promoted to errors). `dotnet test --solution Enigma.Tasks.slnx` passes.
- Every `using` at file scope, above the namespace. No MVVM source generators: `field` properties with
  `SetProperty(ref field, value)`, commands built in the constructor. XML documentation on public members.
- Core awaits with `ConfigureAwait(false)`; the applications do not. Every public async method ends with
  `CancellationToken cancellationToken = default`.
- A user-visible sentence is either returned by Core ready to show, in English, or a constant in the
  application's `Resources/Strings.cs` (Desktop also `Resources/Messages.cs` for formatted ones; Mobile
  keeps format strings in `Strings.cs`).
- The Android build is trimmed: no reflection, source-generated `System.Text.Json`, plain ADO.NET. No new
  package.
- No test opens the developer's real data folder, the keyring, or a network connection.
- A test double or fixture that stops compiling is updated in the same phase. `README.md`'s test count
  (`dotnet test … # 553 tests`) is set to the number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One repository or two? | One `SqlListRepository` over `System.Data.Common`, with one `IListDatabase` per engine | The SQL is portable; the SQLite tests then exercise the logic PostgreSQL runs, which no server here can test | A hand-copied `PostgresListRepository` (untested control flow) |
| Who is the user in the local file? | A fixed profile, `Profiles.Local` (`Me`) | A file on one device has one user; a name there would hide lists when it changes | Asking for a name at first start |
| Who is the user in the remote database? | `RemoteDatabaseSettings.ProfileName`, saved with the connection | It is who you are *on that database*; one save, one removal | A separate `AppSettings` member |
| A password per profile? | No | Everybody who can connect can read and change every row with any SQL client; a password checked by the application would protect nothing | A hash column; PostgreSQL roles with row-level policies (out of proportion for three people) |
| Same names in different case | The same person: `users.name_key` is the trimmed, lower-cased name, unique | `anna` on the phone and `Anna` on the computer must meet | `COLLATE NOCASE` (SQLite only); `lower(name)` index (PostgreSQL only) |
| When is a user row created? | The first time that name reads its lists | "They appear once they have opened the application" is easy to explain | A sign-up screen |
| Rights on a shared list | Members read, edit and rename. Only the owner shares, stops sharing and deletes. A member's delete removes their membership | The smallest set that lets two people work on a list | Read-only members; transfer of ownership |
| Concurrent edits | `lists.version`: an update names the version it read; a stale one writes nothing | Never overwrites another person's change | Last writer wins; merging; per-item operations (a rewrite of the save pipeline) |
| Where is the version kept in memory? | On the `WorkspaceEntry`, shared with its snapshots | A stale entry kept by the interface after a reload must fail, not succeed with a fresh number | A dictionary by identity in the store |
| Old `tasks.db` (schema 1) | Renamed `tasks.v1.db` beside the new one, and said once | Fresh start as allowed, nothing deleted | Deleting it; a conversion script |
| PostgreSQL tables | Still created by the script, at schema 2. Missing or older tables are reported in a sentence | The owner asked for the script; the application user may not be allowed to create tables | Creating them from the application |
| Connections to PostgreSQL | Unpooled, one per operation | An idle pooled connection keeps a Neon compute awake and the password in memory | A pool |
| Writing many rows | Multi-row `INSERT … VALUES`, 200 rows per statement | A 100-item list is 4 round trips instead of 100 | One statement per row; `DbBatch` (SQLite's provider has none) |
| Staying fresh | Reload on a refused save; Refresh on demand; on the phone also when the application returns to the foreground with the remote database in use | Enough for a shared shopping list, no background traffic | Polling; `LISTEN/NOTIFY` |
| Catalogs | Owned like lists, never offered for sharing | Not asked | — |

## Design

**Schema 2**, identical in both engines but for the types (`TEXT`/`INTEGER` ↔ `text`/`integer`, `done`
`INTEGER CHECK (done IN (0, 1))` ↔ `boolean`) and for `legacy_imports`, which only SQLite has:

```sql
CREATE TABLE users (
    id       text NOT NULL PRIMARY KEY,
    name     text NOT NULL,
    name_key text NOT NULL UNIQUE
);

CREATE TABLE lists (
    id       text    NOT NULL PRIMARY KEY,
    kind     text    NOT NULL CHECK (kind IN ('list', 'catalog')),
    name     text    NOT NULL,
    owner_id text    NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    version  integer NOT NULL
);

CREATE INDEX ix_lists_owner ON lists (owner_id);

CREATE TABLE list_members (
    list_id text NOT NULL REFERENCES lists (id) ON DELETE CASCADE,
    user_id text NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    PRIMARY KEY (list_id, user_id)
);

CREATE INDEX ix_list_members_user ON list_members (user_id);
```

`categories`, `items` and `ix_items_category` are unchanged. `users` comes first: `lists` refers to it.

**Layers** after this item:

```
WorkspaceStore / CatalogStore
  └ IListRepository = ActiveListRepository        chooses by AppSettings.Database
       ├ SqlListRepository(SqliteDatabase)        the file, profile "Me"
       └ SqlListRepository(PostgresDatabase)      the server, profile RemoteDatabaseSettings.ProfileName
```

**Visible to a user**: a list they own, or one `list_members` gives them. In SQL, with `l` the list:
`(l.owner_id = @user OR EXISTS (SELECT 1 FROM list_members m WHERE m.list_id = l.id AND m.user_id = @user))`.

## PHASE01 — Schema 2: users, owners, sharing

**Status:** DONE
**Branch:** `feature/feature-02e1-phase01-schema-2`

The tables change; the repository only writes the two new columns. Nothing else behaves differently.

1. `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteDatabase.cs`:
   - Replace `Migrations` with `internal const int SchemaVersion = 2;` and `private const string Schema`,
     holding *Design*'s tables in SQLite types, then `categories`, `items`, `ix_items_category` and
     `legacy_imports` exactly as today. Rewrite the class and member comments: there is one script; a file
     at an earlier version is set aside, not converted.
   - `public string? SetAsidePath { get; private set; }`: where this run moved an earlier version's file.
   - `EnsureReady`, in this order, still under `_gate`: create the folder; read `user_version` on a
     connection of its own, disposed before anything else; a version above `SchemaVersion` → today's
     "written by a newer version" exception, reading up to `SchemaVersion`; a version from 1 to
     `SchemaVersion - 1` → `SetAsidePath = SetAside(version)`; then, as today, open, begin an immediate
     transaction, read the version again, and when it is 0 run `Schema` followed by
     `PRAGMA user_version = 2;`.
   - `private string SetAside(int version)`: moves the file to `<name>.v<version><extension>` in the same
     folder (`tasks.v1.db`), or `<name>.v<version>-2<extension>`, `-3` … up to `-99` when that name is taken.
     `IOException` or `UnauthorizedAccessException` →
     `ListStorageException($"The database \"{Path}\" was made by an earlier version and could not be set aside: {message}")`.
2. `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteListRepository.cs`, the least that keeps it working until
   PHASE02 replaces it: `Insert` first makes sure of the local user —
   `INSERT INTO users (id, name, name_key) VALUES ($id, 'Me', 'me') ON CONFLICT (name_key) DO NOTHING;`
   with a new `Guid.CreateVersion7()` identity, then `SELECT id FROM users WHERE name_key = 'me';` — and
   inserts the list with that `owner_id` and `version` 1.
3. `src/Enigma.Tasks.Core/Workspace/WorkspaceInitializer.cs`: a fifth constructor parameter,
   `SqliteDatabase database`. After the two imports, when `database.SetAsidePath` is not null, add
   `new WorkspaceProblem(setAsidePath, "This database was made by an earlier version of the application and is kept here. A new, empty one was started.")`
   to the problems returned. Update its XML comment and whatever constructs it (tests, fixtures).
4. `database/postgresql/create-database.sql`: schema version 2 in the first line; *Design*'s tables in
   their order, in the existing layout (one column per line, lower-case names, types `text`, `integer`,
   `boolean`), the two indexes, `INSERT INTO schema_version (version) VALUES (2);`, and
   `ENABLE ROW LEVEL SECURITY` for `users` and `list_members` too. Add to the header, after the paragraph
   on running it twice:

   ```
   -- A database that holds the tables of an earlier version is not converted. To start again from nothing,
   -- drop them first:
   --
   --     DROP TABLE IF EXISTS items, categories, list_members, lists, users, schema_version CASCADE;
   ```
5. Tests, in `tests/Enigma.Tasks.Core.UnitTests/`:
   - New `SqliteDatabaseTests.cs`: a new file ends at `user_version` 2 with a `users` table; a file made by
     hand with `PRAGMA user_version = 1;` and a table of its own is found again, with that table, as
     `tasks.v1.db`, while `tasks.db` is at 2 and `SetAsidePath` names the moved file; a second such file
     becomes `tasks.v1-2.db`; a file at version 3 is refused with `ListStorageException` and left as it is.
   - `PostgresCreationScriptTests`: also assert that the local columns contain `lists.owner_id`,
     `lists.version` and `list_members.user_id key 2`. The three existing tests pass unchanged in logic.
   - `WorkspaceInitializerTests`: a set-aside file is reported once, with its new path.

Acceptance:
- `sqlite3` on a database the tests created shows the six tables and `PRAGMA user_version` 2.
- `grep -c "ENABLE ROW LEVEL SECURITY" database/postgresql/create-database.sql` prints 6.
- `grep -n "Migrations" -r src` prints nothing.

## PHASE02 — One SQL repository for both engines

**Status:** DONE
**Branch:** `feature/feature-02e1-phase02-sql-repository`

Core only. The lists belong to a user; the local file still has one.

1. New `src/Enigma.Tasks.Core/Storage/Profiles.cs`, `public static class Profiles`:
   `public const string Local = "Me";`, `public const int MaxNameLength = 40;`,
   `public static string? Check(string? name)` — `Enter your name.` when null or white space,
   `A name can be 40 characters at most.` when the trimmed name is longer,
   `A name cannot contain line breaks or control characters.` when `char.IsControl` finds one, else `null`
   — and `public static string Key(string name)`: `name.Trim().ToLowerInvariant()`.
2. New `src/Enigma.Tasks.Core/Storage/IListDatabase.cs`:

   ```csharp
   public interface IListDatabase
   {
       /// The name of the person the lists are read and written for. Throws ListStorageException when none is chosen.
       string UserName { get; }

       /// Runs work on an open connection, closed when it completes. The engine's failures are ListStorageException.
       Task<T> UseAsync<T>(Func<DbConnection, CancellationToken, Task<T>> work, CancellationToken cancellationToken = default);
   }
   ```
3. `SqliteDatabase` implements it: constructor `(string path, string userName = Profiles.Local)`;
   `UseAsync` is today's `Use` inside `Task.Run`, awaiting `work` — SQLite's provider runs its `Async`
   methods synchronously, so the whole operation must leave the caller's thread. Delete `Use<T>`.
4. New `src/Enigma.Tasks.Core/Storage/Sql/SqlListRepository.cs`, `public sealed class SqlListRepository(IListDatabase database) : IListRepository`
   (a classic constructor with a null check, as the other classes have), written against `DbConnection`,
   `DbTransaction`, `DbCommand` and `DbDataReader` only. Parameters are named `@name`, created with
   `command.CreateParameter()`; values are `string`, `int` and `bool` (`done` is a `bool`, read with
   `GetBoolean`). Every operation is one `UseAsync`, one transaction, and starts with `EnsureUserAsync`.
   - `internal static string KindName(ListKind kind)`: moved from `SqliteListRepository`.
   - `internal static Task<int> ExecuteAsync(DbConnection connection, DbTransaction transaction, string sql, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)`.
   - `internal static Task<string> EnsureUserAsync(DbConnection connection, DbTransaction transaction, string name, CancellationToken cancellationToken)`:
     a `Profiles.Check` problem is thrown as `ListStorageException`; then
     `INSERT INTO users (id, name, name_key) VALUES (@id, @name, @key) ON CONFLICT (name_key) DO NOTHING;`
     (a new `Guid.CreateVersion7()`, the trimmed name, `Profiles.Key`) and
     `SELECT id FROM users WHERE name_key = @key;`.
   - `internal static Task InsertAsync(DbConnection connection, DbTransaction transaction, string id, ListKind kind, string ownerId, TaskList list, CancellationToken cancellationToken)`:
     `INSERT INTO lists (id, kind, name, owner_id, version) VALUES (@id, @kind, @name, @user, 1);`, then
     the content.
   - Content: categories, then items, each with multi-row statements of at most
     `private const int RowsPerStatement = 200` rows —
     `INSERT INTO categories (list_id, id, position, name) VALUES (@list, @id0, @position0, @name0), (@list, @id1, …)`
     and the same shape for `items (list_id, id, category_id, position, text, done)`.
   - `GetAllAsync`: a transaction begun with `IsolationLevel.RepeatableRead` (a snapshot in PostgreSQL;
     SQLite's provider raises it to its only level), then three reads, each filtered by `l.kind = @kind`
     and *Design*'s visibility: lists (`l.id, l.name`), categories ordered by `c.list_id, c.position`,
     items ordered by `i.list_id, i.category_id, i.position`. A category or an item whose parent was not
     read is skipped (`TryGetValue`), not an exception.
   - `UpdateAsync`: `UPDATE lists SET name = @name WHERE id = @id AND (owner_id = @user OR EXISTS (SELECT 1 FROM list_members m WHERE m.list_id = lists.id AND m.user_id = @user));`
     — no row → `false`, nothing written — then `DELETE FROM categories WHERE list_id = @id;` and the
     content, from `list.Snapshot()` taken before the method returns.
   - `DeleteAsync`: `DELETE FROM lists WHERE id = @id AND owner_id = @user;`.
5. `src/Enigma.Tasks.Core/Storage/Legacy/LegacyFileImporter.cs`: every `_database.Use(…)` becomes
   `await _database.UseAsync(…)`, `Import` becoming `async` and still started by `Task.Run`. A file is
   imported with `EnsureUserAsync(…, _database.UserName, …)`, `SqlListRepository.InsertAsync` and the
   `legacy_imports` row in one transaction, as today. `$name` parameters become `@name`.
6. Delete `Storage/Sqlite/SqliteListRepository.cs`. In both applications' `AddTasksCore`
   (`src/Enigma.Tasks.Desktop/DependencyInjection/ServiceCollectionExtensions.cs` and the Mobile one):
   `services.AddSingleton<IListRepository>(provider => new SqlListRepository(provider.GetRequiredService<SqliteDatabase>()));`.
7. Tests: `SqliteListRepositoryTests.cs` becomes `SqlListRepositoryTests.cs` (class renamed, same cases);
   `Infrastructure/TempDatabase.cs` returns `SqlListRepository` and gains
   `SqlListRepository OpenAs(string userName)` over the same file. New cases: Anna's list is not among
   Bob's; `ANNA` and ` anna ` are Anna; a blank name is a `ListStorageException` saying `Enter your name.`;
   a list of 450 items in 3 categories comes back whole and in order; `UpdateAsync` on another person's
   list returns `false` and leaves it as it was.

Acceptance:
- `grep -rn "SqliteListRepository\|Microsoft.Data.Sqlite" src/Enigma.Tasks.Core/Storage/Sql` prints nothing.
- `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and zero errors.

## PHASE03 — Sharing and versions in storage

**Status:** DONE
**Branch:** `feature/feature-02e1-phase03-sharing-versions`

Core only. The repository can share a list and refuses a stale save; the store turns that into an exception
the applications will act on in PHASE05.

1. New in `src/Enigma.Tasks.Core/Storage/`:
   - `sealed record ListSharing(bool IsOwner, string OwnerName, IReadOnlyList<string> Members)` with
     `bool IsShared => Members.Count > 0` and `static ListSharing Private { get; } = new(true, "", [])`.
   - `enum UpdateResult { Saved, Changed, Gone }`.
   - `enum ShareOutcome { Shared, AlreadyShared, UnknownUser, Self, NotOwner }` and
     `sealed record ShareResult(ShareOutcome Outcome, ListSharing? Sharing)`: `Sharing` is the list's
     sharing after the call for `Shared` and `AlreadyShared`, else `null`.
   - `ListStorageException` loses `sealed`. New
     `sealed class ListChangedElsewhereException(string message, bool isGone) : ListStorageException(message)`
     with `bool IsGone`.
   - `StoredList` becomes `(string Id, TaskList List, int Version, ListSharing Sharing)`.
2. `IListRepository` (rewrite its comments: "these four questions" no longer holds):
   - `Task<UpdateResult> UpdateAsync(string id, TaskList list, int version, CancellationToken cancellationToken = default)`.
   - `DeleteAsync`: the owner removes the list; a member removes their own membership; `true` when either
     removed something.
   - `Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)`.
   - `Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)`: `true` when
     the caller owns the list; every member is then removed.
3. `SqlListRepository`:
   - `GetAllAsync` also reads `l.version`, `l.owner_id` and the owner's name (`JOIN users o ON o.id = l.owner_id`),
     and, in a fourth read, the members' names
     (`SELECT m.list_id, u.name FROM list_members m JOIN users u ON u.id = m.user_id JOIN lists l ON l.id = m.list_id WHERE … ORDER BY m.list_id, u.name_key`).
     `IsOwner` is `owner_id == user`, compared in C#.
   - `UpdateAsync`: the `UPDATE` also sets `version = version + 1` and requires `version = @version`. No
     row → `SELECT COUNT(*) FROM lists l WHERE l.id = @id AND <visible>` (read with `Convert.ToInt64`):
     above zero is `Changed`, else `Gone`; nothing is written in either case.
   - `DeleteAsync`: the owner's `DELETE`; when it removed nothing,
     `DELETE FROM list_members WHERE list_id = @id AND user_id = @user;`.
   - `ShareAsync`: not the owner (or no such list) → `NotOwner`; no user with `Profiles.Key(userName)` →
     `UnknownUser`; the caller → `Self`;
     `INSERT INTO list_members (list_id, user_id) VALUES (@id, @member) ON CONFLICT (list_id, user_id) DO NOTHING;`
     — one row is `Shared`, none `AlreadyShared`.
   - `StopSharingAsync`: `DELETE FROM list_members WHERE list_id = @id AND EXISTS (SELECT 1 FROM lists WHERE lists.id = @id AND lists.owner_id = @user);`.
4. `src/Enigma.Tasks.Core/Workspace/WorkspaceEntry.cs`: the version, the sharing and "deleted here" live in
   a private nested `State` object so that a snapshot shares them with its entry:
   `public ListSharing Sharing { get; internal set; }` (starts `ListSharing.Private`),
   `internal int Version { get; set; }` (starts 1), `internal bool IsDeleted { get; set; }`, and
   `public WorkspaceEntry Snapshot()` — a new entry with `List.Snapshot()` and the *same* `State`.
   `SaveScheduler.Enqueue` uses `entry.Snapshot()`.
5. `WorkspaceStore`:
   - `LoadAsync` sets `Version` and `Sharing` from the stored list.
   - `SaveAsync`, inside a `SemaphoreSlim(1, 1)` of the store (a rename and a scheduled save of the same
     list must not both read the same version): a deleted entry → nothing; `Saved` → `Version++`;
     `Changed` → `throw new ListChangedElsewhereException($"Someone else changed \"{name}\" in the meantime, so your last change was not saved.", isGone: false)`;
     `Gone` → the same exception with `$"\"{name}\" is not there any more: it was deleted, or is no longer shared with you."` and `isGone: true`.
   - `DeleteAsync` sets `IsDeleted` once the repository has answered.
   - New, also on `IWorkspaceStore`: `Task<ShareResult> ShareAsync(WorkspaceEntry entry, string userName, CancellationToken cancellationToken = default)`,
     which sets `entry.Sharing` when the result carries one, and
     `Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)`,
     which on `true` sets `entry.Sharing = entry.Sharing with { Members = [] }`.
6. Tests. `SqlListRepositoryTests`: versions go 1, 2, 3 over two saves; a save with a stale version is
   `Changed` and the list is as the other writer left it; a save of a deleted list is `Gone`; the five
   share outcomes; a member reads and saves the list, and the owner then reads the member's change; a
   member's delete leaves the owner's list in place; the owner's delete removes it for the member; after
   `StopSharingAsync` the member no longer reads it; members come back ordered by name. `WorkspaceStoreTests`:
   a save after another store changed the list throws `ListChangedElsewhereException` and writes nothing;
   saving a snapshot then the entry itself both succeed; a save after `DeleteAsync` does nothing and
   throws nothing. Compare `Members` as sequences: a record compares its list by reference.

Acceptance: `grep -n "Task<bool> UpdateAsync" -r src` prints nothing; the suites pass.

## PHASE04 — PostgreSQL storage, database choice

**Status:** DONE
**Branch:** `feature/feature-02e1-phase04-postgres-storage`

The remote database becomes usable, chosen by a setting no screen writes yet (FEATURE-3FE9 does). With the
default, `Local`, nothing changes.

1. `src/Enigma.Tasks.Core/Settings/`: new `enum DatabaseKind { Local, Remote }`;
   `AppSettings.Database` (`DatabaseKind`, default `Local`);
   `RemoteDatabaseSettings.ProfileName` (`string`, default `""`): the name the person goes by on that
   database. `RemoteDatabaseService.SaveAsync` trims it and requires nothing of it: the forms do, in
   FEATURE-3FE9.
2. New `src/Enigma.Tasks.Core/Storage/Remote/PostgresDatabase.cs`, `public sealed class PostgresDatabase : IListDatabase`,
   constructor `(IRemoteDatabaseService remote)`:
   - `UserName`: `remote.Current?.ProfileName`; a `Profiles.Check` problem →
     `ListStorageException("Enter your name in the settings: it tells your lists from other people's in the remote database.")`.
   - `UseAsync`: `GetConnectionStringAsync` returning `null` →
     `ListStorageException("The remote database is not set up, or its password has to be entered again: see the settings.")`.
     Otherwise re-parse the string with `Pooling = false` (as `PostgresConnectionTester` does), open an
     `NpgsqlConnection`, check the schema, run `work`.
   - The schema check runs once per saved connection: remember the `RemoteDatabaseSettings` it passed for
     (records compare by value) and skip it while `remote.Current` equals that.
     `SELECT version FROM schema_version;` — a `PostgresException` with `SqlState`
     `PostgresErrorCodes.UndefinedTable`, or no row →
     `This database has no Enigma.Tasks tables yet. Run database/postgresql/create-database.sql on it, then try again.`;
     a version other than `SqliteDatabase.SchemaVersion` →
     `This database was prepared for another version of Enigma.Tasks (schema {found}; this one needs {needed}). Create it again with database/postgresql/create-database.sql.`
   - Failures: the caller's cancellation is rethrown; a `ListStorageException` passes as it is;
     `NpgsqlException`, `TimeoutException`, `SocketException`, `IOException` and `AuthenticationException`
     go to `internal static ListStorageException Translate(Exception exception)`, whose message is
     `PostgresConnectionTester.Describe(exception).Message` and whose inner exception is the original. No
     message contains the connection string.
3. New `src/Enigma.Tasks.Core/Storage/ActiveListRepository.cs`, `public sealed class ActiveListRepository : IListRepository`,
   constructor `(ISettingsService settings, IListRepository local, IListRepository remote)`: every method
   forwards to `remote` when `settings.Current.Database` is `Remote`, else to `local`, read at each call.
4. Both applications' `AddTasksCore`: `services.AddSingleton<PostgresDatabase>();`, then

   ```csharp
   services.AddKeyedSingleton<IListRepository>(DatabaseKind.Local,
       (provider, _) => new SqlListRepository(provider.GetRequiredService<SqliteDatabase>()));
   services.AddKeyedSingleton<IListRepository>(DatabaseKind.Remote,
       (provider, _) => new SqlListRepository(provider.GetRequiredService<PostgresDatabase>()));
   services.AddSingleton<IListRepository>(provider => new ActiveListRepository(
       provider.GetRequiredService<ISettingsService>(),
       provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Local),
       provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Remote)));
   ```

   and `IWorkspaceInitializer` through a factory that hands `WorkspaceInitializer` the **local** keyed
   repository: its question about an earlier version's folder is about this machine.
5. Tests, Core: new `ActiveListRepositoryTests` (two repositories over two temporary files; the setting
   decides which one a list lands in, at each call); new `PostgresDatabaseTests` (no saved connection →
   the "not set up" sentence; a saved connection without a name → the name sentence from `UserName`;
   `Translate` of a `SocketException`, of a `TimeoutException` and of
   `new PostgresException("x", "ERROR", "ERROR", PostgresErrorCodes.InvalidPassword)` gives
   `PostgresConnectionTester`'s sentences); `SettingsServiceTests`: `database` and the remote
   `profileName` survive a save and a load. Both `CompositionRootTests`: the container resolves
   `IListRepository` as `ActiveListRepository`.

Acceptance:
- With `"database": "Remote"` in a temporary `settings.json` and no saved connection, loading the lists
  fails with the "not set up" sentence instead of reading the local file (a test).
- `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and zero errors.
- The completion record lists, as a follow-up for the owner: reading and writing against a real server.

## PHASE05 — Reload a list changed elsewhere

**Status:** DONE
**Branch:** `feature/feature-02e1-phase05-reload-on-conflict`

Both applications. A refused save reloads the lists and says why, instead of failing again on every change.

1. Desktop, `src/Enigma.Tasks.Desktop/`:
   - `Resources/Strings.cs`: `ChangedElsewhereTitle = "Changed elsewhere"`. `Resources/Messages.cs`:
     `Reloaded(string message)` → `{message} The lists were read again.`
   - `ViewModels/MainWindowViewModel.cs`, `OnSaveFailed`: still posted to the UI thread. When
     `e.Exception is ListChangedElsewhereException` and `sender is IActiveListService source`:
     `await source.ReloadAsync()` (an `IOException` there is ignored: the report follows anyway), then
     `ReportAsync(Strings.ChangedElsewhereTitle, Messages.Reloaded(e.Exception.Message), InfoBarSeverity.Warning)`.
     Any other failure is reported as today.
   - `Services/ListActions.cs`, `RenameAsync`: the same exception caught there reloads `_lists` and
     reports the same way, before the general `catch`.
2. Mobile, `src/Enigma.Tasks.Mobile/`:
   - `Resources/Strings.cs`: `ChangedElsewhere = "{0} The lists were read again."`
   - `Services/ActiveListService.cs`, `ReloadAsync`: remember `Current?.Id` before clearing, and open the
     entry of that identity afterwards — `Open(null)` when there is none. Rewrite the comment above it.
   - `ViewModels/ShellViewModel.cs`: a sixth constructor parameter, `INavigationService navigation`.
     `OnSaveFailed`, for `ListChangedElsewhereException`: note whether `source.Current` was set, reload,
     show `Strings.ChangedElsewhere` with the exception's message, and when something was open and nothing
     is now, `await navigation.ResetToAsync(ShellPage.Lists)`. Any other failure as today.
   - `Services/ListActions.cs`, `RenameAsync`: as on the desktop, through `INotificationService`.
3. Tests. Desktop `MainWindowViewModelTests`: a list changed through a second `SqlListRepository` over the
   same file, then touched and flushed in the application, is reloaded — the open entry is a new object
   holding the other writer's content — and one warning is reported. Mobile `ShellViewModelTests`: the
   same, the list still open afterwards; and when the other writer deleted the list, navigation was reset
   to `ShellPage.Lists`. Mobile `ActiveListServiceTests`: `ReloadAsync` keeps the open list open.

Acceptance: the suites pass; `grep -n "ListChangedElsewhereException" -r src/Enigma.Tasks.Desktop src/Enigma.Tasks.Mobile`
shows the four places above.

## PHASE06 — Refresh from the database

**Status:** TODO
**Branch:** `feature/feature-02e1-phase06-refresh`

Both applications. Reading the lists again is something the user can ask for, and the phone does by itself.

1. Both `IActiveListService` interfaces and `ActiveListService` classes:
   `Task RefreshAsync(CancellationToken cancellationToken = default)` — `FlushAsync`, then `ReloadAsync`.
   A failed read throws, the lists staying as they were.
2. Both `IListActions` and `ListActions` (so the catalog actions inherit it):
   `Task<bool> RefreshAsync(CancellationToken cancellationToken = default)` — the service's `RefreshAsync`;
   an `IOException` or `UnauthorizedAccessException` is reported (Desktop: `Strings.LoadFailedTitle` and the
   message, as an error; Mobile: `Strings.LoadFailed`) and gives `false`.
3. Desktop:
   - `Strings.Refresh = "Refresh"`.
   - `MainWindowViewModel.RefreshCommand` (`AsyncRelayCommand`): the lists' then the catalogs'
     `RefreshAsync`, a failure reported like a failed start. `Views/MainWindow.axaml`: `<KeyBinding Gesture="F5" Command="{Binding RefreshCommand}" />`.
   - `ListsPageViewModel.RefreshCommand`: `_actions.RefreshAsync()` then `_catalogs.RefreshAsync()`.
     `Views/Pages/ListsPageView.axaml`: an icon button before *Import*, `ei:Icon Kind="ArrowsClockwise"`,
     with `ToolTip.Tip` and `AutomationProperties.Name` `Strings.Refresh`, styled like its neighbours.
4. Mobile:
   - `Strings.Refresh = "Refresh"`.
   - `ListsPageViewModel.RefreshCommand` → `_actions.RefreshAsync()`. `Views/Pages/ListsPage.axaml`: an
     icon button in the top bar, before the one that opens the catalogs, same classes, icon
     `ArrowsClockwise`, `AutomationProperties.Name` `Strings.Refresh`.
   - `ShellViewModel.RefreshAsync()`: nothing while `InitializeAsync` has not completed; else both
     services' `RefreshAsync`, a failure shown with `Strings.LoadFailed`, and the reset to
     `ShellPage.Lists` of PHASE05 when what was open is gone.
   - `App.axaml.cs`: beside `Deactivated`, subscribe to `Activated`. When `e.Kind` is
     `ActivationKind.Background` and the settings' `Database` is `Remote`, call `ShellViewModel.RefreshAsync()`
     inside a `try`/`catch` that lets nothing escape the `async void` handler.
5. `README.md`: *Keyboard* gains `F5`; one sentence in *Using it on the desktop* and one in *On Android*
   (the lists are read again on *Refresh*, and on the phone when the application comes back to the
   foreground while the remote database is in use). `RELEASENOTES.md`, *Breaking Changes*: the sentence
   saying *Refresh* is gone no longer names it.
6. Tests: `RefreshAsync` writes a pending change before reading (both `ActiveListServiceTests`); a list
   added through a second repository appears after the desktop's `RefreshCommand`; a failed refresh
   (the file replaced by a folder of the same name) reports and leaves the cards in place; the phone's
   `ShellViewModel.RefreshAsync` before initialisation does nothing.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors; F5 appears in `README.md`'s keyboard table.

## Out of scope

- Converting a schema 1 database, local or remote. Creating the PostgreSQL tables from the application.
- Working offline against the remote database: no cache, no queue. An unreachable server is an error
  message; the local database is one toggle away.
- Polling, live updates, merging two people's edits.
- Profile passwords, PostgreSQL roles per person, row-level policies.
- Sharing catalogs; read-only members; changing a list's owner; deleting a user.
- Connection pooling. Removing the import of version 1's files.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authentication/authorization | Names identify, they do not authenticate: stated in the README by FEATURE-E350. Every statement is parameterised. Row-level security stays on with no policy, so only the tables' owner — the role everybody connects as — reads them |
| Input validation & abuse cases | `Profiles.Check` on every name before it reaches SQL; identities are generated, never typed |
| Performance & scalability targets | A remote save of a 100-item list is one connection and about six statements. Sized for a handful of people and lists of a few hundred items |
| Concurrency | `lists.version`; the store's semaphore; snapshots share their entry's version; the SQLite file keeps its 5-second busy timeout |
| Error handling & resilience | Every engine failure is a `ListStorageException` with a sentence. Npgsql's default timeouts (15 s to connect, 30 s per command) apply unless the connection's parameters say otherwise. No retry: the next change, or Refresh, tries again |
| UX edge cases | Not set up, no tables, wrong schema, unreachable, refused save, list gone: one sentence each. A failed refresh leaves what is on screen |
| Accessibility & internationalization | The two new buttons have automation names and tooltips. English only, as the applications are |
| Observability | None added: Core has no logger, and the applications report to the user |
| Data migration & compatibility | None, by the owner's decision. Schema 1 files are set aside. The JSON and Markdown formats are untouched |
| Deployment & operations | A remote database made with the earlier script must be dropped and created again; the script's header gives the statement |
| Licensing & third-party dependencies | None added: Npgsql and Microsoft.Data.Sqlite are already referenced |
| Testing | SQLite-backed tests cover the shared repository, sharing and versions; PostgreSQL-only code is covered where no server is needed, the rest is a named follow-up |
| Documentation | Script header in PHASE01; README and release notes in PHASE06. The remote database's own documentation is rewritten by FEATURE-3FE9, when a screen exposes it |
