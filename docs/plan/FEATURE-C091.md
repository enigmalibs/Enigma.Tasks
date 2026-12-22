# FEATURE-C091 — Remote database connection

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-c091-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-22-feature-c091

## Objective

Let both applications hold a connection to a remote PostgreSQL database (Neon first): enter it, keep its
password safely on Windows, Linux and Android, and prove it works with a connection test. The lists stay
in the local SQLite database; this is the groundwork a later feature stores them remotely with.

## Context & constraints

- `IListRepository` (FEATURE-E6CB) is engine-neutral and backed by SQLite. Nothing here changes it.
- Neon is PostgreSQL. Its dashboard hands out a URI
  (`postgresql://user:password@host/db?sslmode=require&channel_binding=require`); Npgsql, the .NET
  provider, reads only `Key=Value;` strings. "It is just a connection string" therefore holds for any
  PostgreSQL host, not for any engine, and the URI has to be converted.
- `settings.json` is plain text in a folder that gets backed up: no secret is ever written to it.
- Core is shared with a trimmed Android build, and has no logger and no UI dependency. The phone's UI
  (`Enigma.Tasks.Mobile`, net10.0) cannot call Android APIs; only the head (`Enigma.Tasks.Android`) can,
  and Avalonia constructs `Mobile.App` itself.
- No PostgreSQL server is available to the test suites, and none is added. No test may touch the
  developer's real keyring.
- Rules of this repository that apply to every phase: zero warnings (`TreatWarningsAsErrors`); every
  `using` at file scope above the namespace; package versions only in `Directory.Packages.props`; no MVVM
  source generators (`field` properties, commands built in the constructor); XML comments on public
  members; Core awaits with `ConfigureAwait(false)`, the applications do not; every public async method
  ends with `CancellationToken cancellationToken = default`; every word the user reads is in the
  application's `Strings` / `Messages`, or is a ready-to-show English sentence returned by Core.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where does "prepare what's needed to connect" stop? | At a saved, tested connection and one method, `IRemoteDatabaseService.GetConnectionStringAsync`, for the next feature to call | Storing lists remotely decides offline use, two devices editing one list, and where existing lists go; none of that is in the draft | A PostgreSQL `IListRepository` now (dead code, or a storage switch nobody specified); synchronisation |
| "Not important which one, we work with a connection string?" | PostgreSQL, through Npgsql. Any PostgreSQL host works (Neon, Supabase, self-hosted) | A connection string is provider-specific, and so is the SQL a repository will run | An engine-agnostic ADO.NET factory (still one SQL dialect per engine) |
| Npgsql version | 10.0.4, referenced by Core | The 10.x line is the one built for .NET 10, like the other 10.0.x packages; 11.x follows .NET 11 | 11.0.0; a separate project for it |
| Where is the password kept? | In the operating system's own protected storage, per platform (next three rows); never in `settings.json`, a log or a message | The settings folder is copied, synced and backed up as plain text | An obfuscated or `0600` file; an application master password |
| Windows | DPAPI, current user (`ProtectedData`), the blob in `<data folder>/secrets/` | Managed API, two calls, nothing to get wrong on a machine that cannot run Windows tests | Credential Manager through P/Invoke (same protection, hand-written interop) |
| Linux | The Secret Service keyring (GNOME Keyring, KWallet) through the `secret-tool` command, the secret on its standard input | Real keyring, unlock prompts included; a mistake is an error message, where a mistake in libsecret P/Invoke is a crash | libsecret P/Invoke; the D-Bus protocol by hand |
| Android | An AES-256-GCM key in the Android Keystore encrypts the password; the blob is in private storage | The key never leaves the Keystore; API 23+, and the app's floor is 24 | `EncryptedSharedPreferences` (deprecated by Google); MAUI `SecureStorage` (needs MAUI) |
| No protected storage (macOS, Linux without `secret-tool` or a keyring) | The password is kept in memory until the application closes, and asked again next time; the page says so | Never a plain file as a silent fallback | A plain file; refusing to save the connection |
| "User/password fields, then a template for the final string?" | Fields for host, port, database, user name and password, plus a free *Additional parameters* field in Npgsql syntax; `NpgsqlConnectionStringBuilder` assembles them | A `{password}` substituted into text breaks, or injects keys, as soon as it contains `;`, `=` or a quote; the builder quotes. The parameters field keeps the template's flexibility | Text substitution; one raw connection-string box holding the password |
| Neon's URI | A *Fill in* box: paste a `postgresql://` URI or a `Key=Value;` string and the fields are filled | It is what the dashboard copies; typing a Neon host name on a phone is not reasonable | Fields only |
| TLS | `SSL Mode=VerifyFull` by default; a pasted `sslmode=require` is not carried over (Npgsql's `Require` does not check the certificate) | The password must not go to a server that is not the one named; Neon's certificates are publicly trusted | Npgsql's default `Prefer`; `Require` |
| A saved password after the host, port or user name changed | Not reused: the password is asked again | A saved secret is never sent to a different server | Reuse whatever is stored |
| Where are host, port, database and user name kept? | `settings.json`, as `remoteDatabase`, with a `passwordSaved` flag | Per-device preferences; the flag lets the page say "saved" without opening the keyring at start-up | In the keyring too; in the database |
| How many connections? | One | One application, one database | Named profiles |
| How does the Android head give its password store to the shared UI? | A static `Mobile.App.PlatformServices` callback set in `MainApplication.CustomizeAppBuilder`, passed to `ConfigureServices` as a parameter | Avalonia constructs `App`; a value set before the builder is used is the only seam that cannot be ordered wrongly. A deliberate exception to "no statics", limited to this hand-over | Reflection; an `AfterSetup` callback on the instance |
| Where in the interface? | Desktop: an expander card on the Settings page. Phone: a page of its own, opened from Settings | A form of seven fields does not fit a phone's settings list | A dialog; a rail entry |
| Connection test and pooling | The test connection is opened unpooled | An idle pooled connection keeps a Neon compute awake | Default pooling |
| Kerberos (GSS) negotiation | Disabled by default | Never used here; Npgsql 10 otherwise tries to load a library that Android and many Linux machines lack | Leave `Prefer` |
| Removing the connection | Asks first | It deletes a password the user would have to find again | No question |

## Design

| Where | What |
|---|---|
| `Core/Settings` | `RemoteDatabaseSettings`, `AppSettings.RemoteDatabase`, `DataLocation.SecretsPath` |
| `Core/Storage/Remote` | `PostgresConnectionString`, `PostgresConnectionImport`, `IRemoteConnectionTester`, `PostgresConnectionTester`, `RemoteConnectionFailure`, `RemoteConnectionResult`, `RemoteSaveResult`, `IRemoteDatabaseService`, `RemoteDatabaseService` |
| `Core/Security` | `ISecretStore`, `ISecretProtector`, `FileSecretStore`, `NoSecretStore`, `SecretStoreException` |
| `Desktop/Services/Secrets` | `DpapiSecretProtector`, `SecretToolSecretStore`, `ICommandRunner`, `ProcessCommandRunner`, `DesktopSecretStore` |
| `Android` | `AndroidKeystoreProtector` |

**How the connection string is built** (`PostgresConnectionString.Build`), later steps winning:
defaults (`SslMode = VerifyFull`, `GssEncryptionMode = Disable`, `ApplicationName = "Enigma.Tasks"`) →
the *Additional parameters* text → host, port, database, user name → the password. Every value goes
through `NpgsqlConnectionStringBuilder`.

**The password rule**, shared by Save and Test: an empty password box means "the one already known",
which is allowed only while host (ignoring case), port and user name equal the saved connection's.

## PHASE01 — Connection settings & string builder

**Status:** DONE
**Branch:** `feature/feature-c091-phase01-connection-settings`

Core only; neither application changes.

1. `Directory.Packages.props`: add `<PackageVersion Include="Npgsql" Version="10.0.4" />` to the *Storage*
   group and name it in that group's comment. `src/Enigma.Tasks.Core/Enigma.Tasks.Core.csproj`:
   `<PackageReference Include="Npgsql" />`.
2. New `src/Enigma.Tasks.Core/Settings/RemoteDatabaseSettings.cs`: `public sealed record` with
   `public const int DefaultPort = 5432` and init properties `string Host` (`""`), `int Port`
   (`DefaultPort`), `string Database` (`""`), `string Username` (`""`), `string? Parameters`,
   `bool PasswordSaved`. It has no password member.
3. `Settings/AppSettings.cs`: `public RemoteDatabaseSettings? RemoteDatabase { get; init; }`; `null` means
   not set up. `SettingsJsonContext` is unchanged (the type is reached through `AppSettings`).
4. New `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionImport.cs`:
   `public sealed record PostgresConnectionImport(RemoteDatabaseSettings Settings, string? Password, IReadOnlyList<string> Ignored)`.
5. New `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs`, a `public static class`:
   - `string? Check(RemoteDatabaseSettings settings)` returns the first problem, or `null`:
     host blank or containing white space → `Enter the server's host name.`; port outside 1–65535 →
     `The port must be a number between 1 and 65535.`; database blank → `Enter the database name.`; user
     name blank → `Enter the user name.`; `Parameters` that `new NpgsqlConnectionStringBuilder(Parameters)`
     refuses (`ArgumentException`, `FormatException`) → `Additional parameters: ` + its message;
     `Parameters` whose parsed `Host`, `Database`, `Username`, `Password` or `Passfile` is not `null` →
     `Additional parameters cannot set the host, the database, the user name or the password: use the fields.`
   - `string Build(RemoteDatabaseSettings settings, string password)`: `ArgumentException` when `Check`
     is not `null`. Take the `ConnectionString` of a builder holding only the three defaults (*Design*),
     append `";" + Parameters`, parse the result into a new builder (later keys win; the second
     acceptance point proves it), then set `Host`, `Port`, `Database`, `Username`, and `Password` unless
     it is empty. Return its `ConnectionString`.
   - `bool TryParse(string? text, out PostgresConnectionImport? import, out string? problem)`: trims;
     blank or not understood → `false` with `This is not a connection string this application understands.`
     Text starting with `postgres://` or `postgresql://` (any case) is a URI, read with `System.Uri`:
     user name and password are the two halves of `UserInfo` split at the first `:`, each through
     `Uri.UnescapeDataString`; host is `Host`; port is `Port`, `DefaultPort` when it is `-1`; database is
     the unescaped path without its leading `/`. Query parameters, unescaped, map as below; the extras
     are set as typed properties on an `NpgsqlConnectionStringBuilder` whose `ConnectionString` becomes
     `Parameters` (`null` when empty). A value the property refuses is treated as unknown.

     | URI parameter | Becomes |
     |---|---|
     | `sslmode=require`, `sslmode=verify-full` | nothing: the default is at least as strict |
     | `sslmode=verify-ca`, `disable`, `allow`, `prefer` | `SslMode` `VerifyCA`, `Disable`, `Allow`, `Prefer` |
     | `channel_binding` | `ChannelBinding` |
     | `options` | `Options` |
     | `application_name` | `ApplicationName` |
     | `connect_timeout` | `Timeout` |
     | anything else | dropped; its name is added to `Ignored` |

     Any other text is parsed by `new NpgsqlConnectionStringBuilder(text)`; a failure, or no `Host`, is
     "not understood". `Host`, `Port`, `Database`, `Username` and `Password` are read, then removed
     together with `Passfile`; what is left of `ConnectionString` becomes `Parameters`.
6. Tests: new `tests/Enigma.Tasks.Core.UnitTests/PostgresConnectionStringTests.cs`; additions to
   `SettingsServiceTests.cs`.

Acceptance (`dotnet build Enigma.Tasks.slnx` with zero warnings and `dotnet test --solution Enigma.Tasks.slnx`
green, here and in every phase):

- The password `p;a'ss="w=d` survives: `new NpgsqlConnectionStringBuilder(Build(…)).Password` equals it.
- A built string has `SslMode.VerifyFull`, `GssEncryptionMode.Disable` and application name
  `Enigma.Tasks`; `Parameters = "SSL Mode=Require;Timeout=5"` changes both values; the four fields win
  over anything.
- `Check` returns each sentence above for its case, including `Password=x`, `host=evil`, `User Id=bob`,
  `Passfile=/x` and `NotAKeyword=1` in `Parameters`.
- `postgresql://alex:p%40ss%3Bword@ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech/neondb?sslmode=require&channel_binding=require`
  gives that host, port 5432, `neondb`, `alex`, password `p@ss;word`, `Parameters` setting channel binding
  to `Require` and no SSL mode, nothing ignored. `postgres://u@h:6543/d?sslmode=disable&foo=bar` gives
  port 6543, no password, SSL mode `Disable`, `Ignored == ["foo"]`.
  `Host=h;Port=6543;Database=d;Username=u;Password=p;Timeout=5` gives the fields, password `p`, and
  `Parameters` holding only the timeout. `hello` and blank text are refused.
- `RemoteDatabase` survives `UpdateAsync` then a new `SettingsService.LoadAsync`; a file without the key
  loads with `null`; the written file contains `"passwordSaved"` and no `"password":`.

## PHASE02 — Secret store, service & connection test

**Status:** DONE
**Branch:** `feature/feature-c091-phase02-secrets-and-test`

Core, plus three registrations in each application. Nothing is visible yet.

1. New in `src/Enigma.Tasks.Core/Security/`:
   - `ISecretStore`: `bool IsPersistent { get; }` (does a secret survive a restart), `Task<string?> ReadAsync(string name, …)`
     (`null` when absent), `Task WriteAsync(string name, string secret, …)`, `Task DeleteAsync(string name, …)`
     (absent is not an error). Failures are `SecretStoreException`.
   - `SecretStoreException : IOException`, sealed, `(string message, Exception? innerException = null)`,
     the message ready to show.
   - `NoSecretStore`: `IsPersistent` is `false`, reads return `null`, writes and deletes do nothing.
   - `ISecretProtector`: `byte[] Protect(byte[] secret)`; `byte[]? Unprotect(byte[] blob)`, `null` when
     the blob can no longer be opened.
   - `FileSecretStore(string folder, ISecretProtector protector)`, sealed, `IsPersistent` is `true`. A
     secret is UTF-8, protected, in `<folder>/<name>.bin`. A name not matching `^[a-z0-9-]{1,64}$` is an
     `ArgumentException`. Work runs in `Task.Run`, as `SqliteListRepository` does. Writing: create the
     folder, write `<name>.bin.tmp`, then `File.Move(…, overwrite: true)`; when
     `!OperatingSystem.IsWindows()` the folder is created `0700` and the file set to `0600`
     (`File.SetUnixFileMode`). A missing file, or `Unprotect` returning `null`, reads as `null`.
     `IOException` and `UnauthorizedAccessException` become `SecretStoreException`.
2. `Settings/DataLocation.cs`: computed `public string SecretsPath`, the folder `secrets` beside
   `SettingsPath`, so a temporary installation keeps its secrets in its own folder.
3. New in `src/Enigma.Tasks.Core/Storage/Remote/`:
   - `enum RemoteConnectionFailure { None, InvalidSettings, PasswordRequired, Unreachable, TimedOut, NotSecure, Rejected, DatabaseNotFound, Other }`.
   - `sealed record RemoteConnectionResult(RemoteConnectionFailure Failure, string Message)` with
     `bool Succeeded => Failure == RemoteConnectionFailure.None`.
   - `sealed record RemoteSaveResult(bool Saved, bool PasswordRemembered, string? Message)`: not saved →
     `Message` is the problem; saved but not remembered → `Message` says why.
   - `IRemoteConnectionTester`: `Task<RemoteConnectionResult> TestAsync(string connectionString, …)`.
   - `PostgresConnectionTester`: re-parses the string with `Pooling = false`, opens an
     `NpgsqlConnection`, and answers `Connected to PostgreSQL {connection.PostgreSqlVersion}.` A
     cancellation asked for by the caller is rethrown; `NpgsqlException`, `TimeoutException`,
     `SocketException`, `IOException`, `AuthenticationException` and `ArgumentException` go to
     `internal static RemoteConnectionResult Describe(Exception exception)`, first match over the
     exception and its inner ones:

     | Found | Failure | Message |
     |---|---|---|
     | `PostgresException`, `SqlState` `28P01` or `28000` | `Rejected` | `The server refused this user name or password.` |
     | `PostgresException`, `SqlState` `3D000` | `DatabaseNotFound` | `The server has no database of that name.` |
     | another `PostgresException` | `Other` | `The server answered: ` + `MessageText` |
     | `AuthenticationException` | `NotSecure` | `The connection could not be secured: ` + its message |
     | `TimeoutException` | `TimedOut` | `The server did not answer in time.` |
     | `SocketException` | `Unreachable` | `The server could not be reached. Check the host name, the port and the network.` |
     | anything else | `Other` | `The connection failed: ` + its message |

     The SQLSTATE part is `internal static RemoteConnectionFailure Classify(string sqlState)`, so a test
     needs no `PostgresException`. No message ever contains the connection string.
   - `IRemoteDatabaseService` and `RemoteDatabaseService(ISettingsService settings, ISecretStore secrets, IRemoteConnectionTester tester)`,
     with `public const string PasswordSecretName = "remote-database-password"`. A copy of the password
     for this session is kept in a field read and written under a `Lock`.
     - `RemoteDatabaseSettings? Current` is `settings.Current.RemoteDatabase`; `bool RemembersPasswords`
       is `secrets.IsPersistent`.
     - Resolving a password from what was typed: not empty → it. Otherwise, by the password rule
       (*Design*): a different or absent saved connection → `Enter the password for this server.`; the
       session copy; else, when `Current.PasswordSaved`, `secrets.ReadAsync`, where `null` or a
       `SecretStoreException` → `The saved password could not be read back. Enter it again.`; else
       `Enter the password for this server.`
     - `SaveAsync(RemoteDatabaseSettings settings, string? password, …)`: a `Check` problem or an
       unresolved password → not saved. A typed password is written to the store **first**: not
       persistent → not remembered, `This system has nowhere safe to keep the password. It will be asked again after a restart.`;
       `SecretStoreException` → not remembered, `The password could not be kept: {message} It will be asked again after a restart.`
       Nothing typed → `PasswordSaved` stays as it was. Then the settings are updated with
       `settings with { PasswordSaved = remembered }`, and the session copy is set.
     - `TestAsync(RemoteDatabaseSettings settings, string? password, …)`: `InvalidSettings` with the
       `Check` sentence, `PasswordRequired` with the resolver's, else the tester's answer over `Build`.
       It writes nothing.
     - `RemoveAsync(…)`: sets `RemoteDatabase` to `null`, clears the session copy, then deletes the
       secret; a `SecretStoreException` from that last step is left to the caller.
     - `GetConnectionStringAsync(…)`: `null` when there is no connection or no password can be had (the
       session copy, else the store when `PasswordSaved`; a store failure is `null`); else `Build`.
4. Both `AddTasksCore()` (`src/Enigma.Tasks.Desktop/DependencyInjection/ServiceCollectionExtensions.cs`
   and the Mobile one): singletons `ISecretStore` → `NoSecretStore`, `IRemoteConnectionTester` →
   `PostgresConnectionTester`, `IRemoteDatabaseService` → `RemoteDatabaseService`.
5. Tests in `tests/Enigma.Tasks.Core.UnitTests/`: `FileSecretStoreTests.cs`, `RemoteDatabaseServiceTests.cs`,
   `PostgresConnectionTesterTests.cs`; doubles in `Infrastructure/`: `ReversingProtector` (reverses the
   bytes; can be told to fail), `RecordingSecretStore` (in memory; `IsPersistent` and a failing write can
   be set), `ScriptedConnectionTester` (records the string it is given). Both `CompositionRootTests`
   resolve the three services.

Acceptance:

- `FileSecretStore`: a secret with accents and `;'"=` round-trips through a new instance over the same
  folder; the file does not contain the secret's UTF-8 bytes; a failing `Unprotect` reads as `null`;
  delete then read is `null`; `../x` and `A` are refused; on Linux the file's mode is `0600`.
- Service: save then `GetConnectionStringAsync` on a **new** service over the same settings and store
  returns a string with the password; the settings file holds `"passwordSaved": true` and not the
  password; an empty password with the same host, port and user saves and keeps the secret; an empty
  password after a host change is refused and nothing is written; a store whose write fails still saves,
  with `PasswordRemembered == false`, `PasswordSaved == false` and the session able to test; a
  non-persistent store likewise; remove clears settings and secret.
- Tester: a connection to `127.0.0.1` on a port just freed by a `TcpListener` (`SSL Mode=Disable`,
  `Timeout=3`) is `Unreachable`, and its message contains neither the password nor the string; a
  cancelled token throws `OperationCanceledException`; `Describe` and `Classify` return each row above.

## PHASE03 — Desktop password stores

**Status:** DONE
**Branch:** `feature/feature-c091-phase03-desktop-password-stores`

1. `Directory.Packages.props`: a new group, commented as Windows password protection (DPAPI), with
   `<PackageVersion Include="System.Security.Cryptography.ProtectedData" Version="10.0.16" />`;
   `src/Enigma.Tasks.Desktop/Enigma.Tasks.Desktop.csproj` references it.
2. New in `src/Enigma.Tasks.Desktop/Services/Secrets/`:
   - `DpapiSecretProtector : ISecretProtector`, sealed, `[SupportedOSPlatform("windows")]`:
     `ProtectedData.Protect(secret, Entropy, DataProtectionScope.CurrentUser)` with `Entropy` the UTF-8
     bytes of `Enigma.Tasks`; `Unprotect` returns `null` on `CryptographicException`.
   - `ICommandRunner`: `Task<CommandResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string? standardInput, CancellationToken cancellationToken = default)`;
     `sealed record CommandResult(int ExitCode, string StandardOutput, string StandardError)`.
   - `ProcessCommandRunner`: `ProcessStartInfo(fileName, arguments)` with the three streams redirected,
     `UseShellExecute = false`, `CreateNoWindow = true`; writes the input and closes it, reads both
     outputs while waiting with `WaitForExitAsync`; on cancellation kills the process tree and rethrows.
   - `SecretToolSecretStore(ICommandRunner runner) : ISecretStore`, sealed, `IsPersistent` is `true`.
     Same name rule as `FileSecretStore`. Each call is bounded at 60 seconds (a locked keyring shows its
     own unlock prompt).

     | Call | `secret-tool` arguments | Outcome |
     |---|---|---|
     | Write | `store`, `--label=Enigma.Tasks: <name>`, `service`, `enigma-tasks`, `secret`, `<name>`; the secret on standard input, no newline added | exit 0 |
     | Read | `lookup`, `service`, `enigma-tasks`, `secret`, `<name>` | exit 0 → standard output minus one trailing `\n`; exit 1 with nothing on standard error → `null` |
     | Delete | `clear`, `service`, `enigma-tasks`, `secret`, `<name>` | exit 0 |

     Any other exit is a `SecretStoreException` carrying the first line of standard error. A
     `Win32Exception` from the runner (the command is missing) becomes
     `secret-tool is not installed (package libsecret, or libsecret-tools on Debian and Ubuntu).`; the
     time limit becomes `The keyring did not answer.` The secret is never an argument.
   - `DesktopSecretStore`, static: `ISecretStore Create(DataLocation location, ICommandRunner runner)` →
     Windows: `new FileSecretStore(location.SecretsPath, new DpapiSecretProtector())`; Linux:
     `new SecretToolSecretStore(runner)`; otherwise `new NoSecretStore()`. `OperatingSystem.IsWindows()`
     and `IsLinux()` guard the branches (CA1416).
3. Desktop `AddTasksCore()`: `ICommandRunner` → `ProcessCommandRunner`; `ISecretStore` through
   `DesktopSecretStore.Create`, replacing PHASE02's `NoSecretStore`.
4. Tests in `tests/Enigma.Tasks.Desktop.UnitTests/`: `SecretToolSecretStoreTests.cs` over a
   `ScriptedCommandRunner` (added to `Infrastructure/AppServiceDoubles.cs`); `DpapiSecretProtectorTests.cs`,
   whose body runs inside `if (OperatingSystem.IsWindows()) { … } else { Assert.Skip("Windows only."); }`;
   `CompositionRootTests`: `ISecretStore` resolves, and is a `SecretToolSecretStore` on Linux.

Acceptance:

- The scripted runner sees exactly the argument lists above, and the secret only as standard input; each
  outcome of the table, the missing command and the time limit give the value or exception stated.
- No test starts `secret-tool`.
- By hand on Linux, recorded in the completion document: after PHASE04, a saved password is listed by
  `secret-tool lookup service enigma-tasks secret remote-database-password`.

## PHASE04 — Desktop settings card

**Status:** DONE
**Branch:** `feature/feature-c091-phase04-desktop-settings-card`

1. New `src/Enigma.Tasks.Desktop/ViewModels/Pages/RemoteDatabaseViewModel.cs : ViewModelBase`,
   constructor `(IRemoteDatabaseService remote, IInfoBarService infoBar, IContentDialogService dialogs)`,
   registered as a singleton in `AddTasksApp()`.
   - String properties `ConnectionText`, `Host`, `Port`, `Database`, `Username`, `Password`,
     `Parameters`, filled from `remote.Current` in the constructor (`Port` as text, the password never).
   - `bool IsConfigured`; `string StatusText`: `Strings.RemoteNotSetUp`, or
     `Messages.RemoteSaved(username, host, database)` followed by `Strings.RemotePasswordKept` or
     `Strings.RemotePasswordNotKept`; `string PasswordPlaceholder`: `Strings.RemotePasswordKeep` when
     `Current?.PasswordSaved`, else empty.
   - `FillCommand`: `PostgresConnectionString.TryParse(ConnectionText, …)`; success fills the six
     fields, **clears `ConnectionText`**, and reports any `Ignored` names as a warning; failure reports
     the problem.
   - `TestCommand` and `SaveCommand` build a `RemoteDatabaseSettings` from the fields (trimmed; a port
     that `int.TryParse` with `NumberStyles.None` and the invariant culture refuses is `0`, which `Check`
     reports) and call the service. `IsBusy` is set around them, and every command is disabled while
     busy. A successful save clears `Password` and refreshes the status.
   - `RemoveCommand`, enabled when configured: `Dialogs.ConfirmAsync`, then `RemoveAsync` and empty
     fields; a `SecretStoreException` is reported as a warning.
   - Outcomes go to the InfoBar as `ListActions.ReportAsync` does: success for a passed test or a save;
     warning for a save whose password is not remembered; error otherwise.
2. `SettingsPageViewModel`: a fourth constructor parameter `RemoteDatabaseViewModel remote`, exposed as
   `Remote`.
3. `Views/Pages/SettingsPageView.axaml`: a `SettingsCardExpander` between the database card and the
   format card, `IconData="{ei:IconGeometry PlugsConnected}"`, collapsed. Its content is a `StackPanel`
   with `DataContext="{Binding Remote}"` and `x:DataType="vm:RemoteDatabaseViewModel"`: the paste box
   with the *Fill in* button; labelled `TextBox`es for the six fields (the password with
   `PasswordChar="•"` and `PlaceholderText="{Binding PasswordPlaceholder}"`); the status line as a
   caption; *Test connection*, *Save*, *Remove*. Every box and button has an `AutomationProperties.Name`;
   brushes are `{DynamicResource Enigma…Brush}`.
4. `Resources/Strings.cs`, a new *remote database* block, and `Resources/Messages.cs`:

   | Key | Text |
   |---|---|
   | `RemoteHeader` | `Remote database` |
   | `RemoteDescription` | `A connection to a PostgreSQL server such as Neon. Your lists stay in the local database for now: this saves and tests the connection.` |
   | `RemotePasteHint` | `postgresql://user:password@host/database` |
   | `RemoteFill` | `Fill in` |
   | `RemoteHost`, `RemotePort`, `RemoteDatabaseName`, `RemoteUsername`, `RemotePassword`, `RemoteParameters` | `Host`, `Port`, `Database`, `User name`, `Password`, `Additional parameters` |
   | `RemoteParametersHint` | `Timeout=15;Channel Binding=Require` |
   | `RemotePasswordKeep` | `Saved. Leave empty to keep it.` |
   | `RemoteTest`, `RemoteSave`, `RemoveRemote` | `Test connection`, `Save`, `Remove` |
   | `RemoteTestTitle`, `RemoteSavedTitle`, `RemoteFailedTitle` | `Connection test`, `Connection saved`, `Connection not saved` |
   | `RemoteNotSetUp` | `Not set up.` |
   | `RemotePasswordKept` | `The password is kept in this system's protected storage.` |
   | `RemotePasswordNotKept` | `The password is not kept: it is asked again after a restart.` |
   | `RemoteRemoveTitle` | `Remove the connection?` |
   | `RemoteRemoveMessage` | `The saved connection and its password are deleted from this computer. The database itself is not touched.` |
   | `Messages.RemoteSaved(username, host, database)` | `{username}@{host}/{database}.` |
   | `Messages.RemoteIgnored(names)` | `Not carried over: {names joined with ", "}.` |

5. `README.md`: a *Remote database* part in the desktop section (what it does and does not do yet; the
   fields; pasting Neon's string; where the password is kept on Windows and Linux, and that Linux needs
   `secret-tool`; `VerifyFull`); the test count. `RELEASENOTES.md`, 3.0.0: a *New Features* entry, and
   `Npgsql` 10.0.4 and `System.Security.Cryptography.ProtectedData` 10.0.16 under *Dependencies*.
6. Tests: `tests/Enigma.Tasks.Desktop.UnitTests/RemoteDatabaseViewModelTests.cs` (headless collection).
   `Infrastructure/TempApp.cs` gains `Secrets` (an in-memory `ISecretStore` double), `Tester` (scripted)
   and `Remote` (`RemoteDatabaseService` over them); `SettingsPageViewModelTests` passes the new
   parameter; `CompositionRootTests` resolves `RemoteDatabaseViewModel`.

Acceptance:

- Filling from the Neon URI of PHASE01 fills the six fields and empties the paste box.
- Save writes the settings and the secret, empties the password box, and shows a success bar; with a
  non-persistent store it shows a warning bar and the "not kept" status.
- Save with an unchanged host and an empty password keeps the secret; after a host change it shows
  `Enter the password for this server.` and writes nothing.
- A scripted passing test shows a success bar with the tester's sentence, a failing one an error bar.
- Remove asks: dismissed changes nothing; confirmed clears settings, secret and fields.
- A view model built over saved settings shows them, with an empty password box.
- By hand, recorded in the completion document: against a Neon database, paste, *Fill in*, *Test
  connection* answers `Connected to PostgreSQL …`; after a restart the test passes without retyping.

## PHASE05 — Phone remote database page

**Status:** TODO
**Branch:** `feature/feature-c091-phase05-phone-page`

`Enigma.Tasks.Mobile` only; it builds and tests without the Android workload.

1. `App.axaml.cs`: `public static Action<IServiceCollection>? PlatformServices { get; set; }`, documented
   as what the platform head adds to the container, set before Avalonia starts.
   `ConfigureServices(IServiceCollection services, Action<IServiceCollection>? platform = null)` calls
   `platform?.Invoke(services)` last, so its registrations win; `BuildHost()` passes `PlatformServices`.
2. `Navigation/ShellPage.cs`: `RemoteDatabase`; `Navigation/ContainerPageFactory.cs`: its case.
3. New `ViewModels/Pages/RemoteDatabasePageViewModel.cs : ObservableObject`, constructor
   `(IRemoteDatabaseService remote, INotificationService notifications, IDialogService dialogs, INavigationService navigation)`.
   The same properties, commands and rules as the desktop's `RemoteDatabaseViewModel`, plus
   `bool IsBusy`. Outcomes go to `notifications.Show`. A successful save shows `Strings.RemoteSaved` (or
   the result's message when the password is not remembered) and goes back; remove asks with
   `dialogs.ConfirmAsync(…, destructive: true)`, then goes back. Like every page view model it is a
   singleton: the fields are read from `remote.Current` once, in the constructor, and are in step with
   the settings after every save and removal, which are the only writers.
4. New `Views/Pages/RemoteDatabasePage.axaml` and `.axaml.cs`, a `ContentPage` like `SettingsPage`: a
   scrolling column of cards (the paste box with *Fill in*; the six fields; the status caption; *Test
   connection* as `Button.outline`, *Save* as `Button.accent`, *Remove* as `Button.flat`).
   `TextInputOptions.ContentType` is `Url` for the paste box and the host, `Digits` for the port,
   `Password` for the password (with `PasswordChar="•"`). `Themes/Styles.axaml`: a `TextBox.field` style
   with `MinHeight="{StaticResource TouchTargetSize}"` and centred content. Every field and button has
   an `AutomationProperties.Name`.
5. `ViewModels/Pages/SettingsPageViewModel.cs`: a fourth parameter `INavigationService navigation`, a
   fifth collaborator being avoided by reading the summary from the settings it already has:
   `string RemoteSummary` (`Strings.RemoteNotSetUp`, or `{username}@{host}/{database}`), raised from
   `ISettingsService.Changed` through `Dispatcher.UIThread.Post`; `AsyncRelayCommand RemoteDatabaseCommand`
   pushes `ShellPage.RemoteDatabase`. `Views/Pages/SettingsPage.axaml`: a *Remote database* section
   between *Your lists* and *About*, a card with the summary, `Strings.RemoteHint` as a caption and a
   `Button.outline` *Set up*.
6. `Resources/Strings.cs`: the desktop's texts of PHASE04 where they apply, with `RemoteSection`
   `Remote database`, `RemoteOpen` `Set up`, `RemoteSaved` `Connection saved.`, `RemoteHint`
   `A PostgreSQL server such as Neon. Your lists stay on the phone for now: this saves and tests the connection.`,
   `RemotePasswordKept` `The password is kept by the phone's secure storage.`, and
   `RemoteRemoveMessage` ending `…are deleted from this phone. The database itself is not touched.`
7. `DependencyInjection/ServiceCollectionExtensions.cs`, `AddTasksMobile()`: `RemoteDatabasePageViewModel`
   singleton, `RemoteDatabasePage` transient.
8. Tests in `tests/Enigma.Tasks.Mobile.UnitTests/`: `RemoteDatabasePageViewModelTests.cs` (a `TempApp`
   whose `configure` replaces `ISecretStore`, `IRemoteConnectionTester` and the navigation);
   `RemoteDatabaseRenderTests.cs`, after `CatalogRenderTests.cs`; additions to
   `SettingsPageViewModelTests.cs` and `CompositionRootTests.cs`.

Acceptance:

- The PHASE04 behaviours hold for the page's view model, reported through the notification service; a
  successful save and a confirmed removal each go back once.
- With the default registration (`NoSecretStore`), a save succeeds and its message says the password
  will be asked again.
- `ConfigureServices(services, platform)` with a platform callback registering another `ISecretStore`
  resolves that one; `IPageFactory.Create(ShellPage.RemoteDatabase)` returns the page bound to its view
  model.
- The page renders headlessly with its seven boxes and four buttons.
- *Set up* on the Settings page pushes `ShellPage.RemoteDatabase`; the summary follows a save.

## PHASE06 — Android Keystore & network permission

**Status:** TODO
**Branch:** `feature/feature-c091-phase06-android-keystore`

The head is not built by the solution: build it explicitly (`README.md`, *Building it*).

1. New `src/Enigma.Tasks.Android/AndroidKeystoreProtector.cs : ISecretProtector`, sealed. Key: alias
   `enigma-tasks-secrets` in the `AndroidKeyStore` provider, AES 256, created on first use under a lock
   with `KeyGenParameterSpec.Builder(alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)`,
   `SetBlockModes(KeyProperties.BlockModeGcm)`, `SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)`,
   `SetKeySize(256)`; no user-authentication requirement, so the application reads it without a prompt.
   `Protect`: `Cipher.GetInstance("AES/GCM/NoPadding")`, `Init(CipherMode.EncryptMode, key)`, and the
   blob is the cipher's 12-byte IV followed by `DoFinal(secret)`. `Unprotect`: `null` for a blob of 12
   bytes or fewer or a missing key; `Init(CipherMode.DecryptMode, key, new GCMParameterSpec(128, iv))`;
   `Java.Security.GeneralSecurityException` → `null`. That is what a blob restored by Android's backup
   onto another phone meets: the key did not travel, and the password is asked again.
2. `MainApplication.CustomizeAppBuilder`, before the builder is returned:
   `Mobile.App.PlatformServices = services => services.AddSingleton<ISecretStore>(provider => new FileSecretStore(provider.GetRequiredService<DataLocation>().SecretsPath, new AndroidKeystoreProtector()));`
3. `Properties/AndroidManifest.xml`: `<uses-permission android:name="android.permission.INTERNET" />`, and
   the comment now says that this is the one permission, granted at installation without a question, and
   used only for the remote database.
4. `README.md`, *On Android*: the "no permission is asked for" sentence, the remote database page, where
   the password is kept, and that a restored backup asks for it again. `RELEASENOTES.md`, 3.0.0: the
   phone's part of the feature and the permission. `docs/RELEASE-ANDROID.md`: the permission, where it
   describes the package.

Acceptance:

- `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and zero errors.
- `grep -c android.permission.INTERNET src/Enigma.Tasks.Android/obj/Release/net10.0-android/android/AndroidManifest.xml`
  prints at least 1.
- The solution still builds and tests green.
- By hand on a phone or emulator, recorded in the completion document as run or not run: paste the Neon
  string, *Fill in*, *Test connection* passes; after a force-stop the test passes without retyping.
  If the trimmed build fails at run time inside Npgsql, add `<TrimmerRootAssembly Include="Npgsql" />` to
  the Android project and record it; do not suppress warnings.

## Out of scope

A PostgreSQL `IListRepository` and its schema; choosing where the lists live; synchronisation, offline
use and conflicts between devices; several named connections; a macOS Keychain store; a biometric
prompt; client certificates and servers that take no password; an iOS head.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security, authentication | The password is only in DPAPI, the keyring or the Keystore, and in memory; never in settings, logs or messages. `VerifyFull` by default. A saved password is never sent to another host, port or user. The pasted string is cleared once read |
| Input validation, abuse | `PostgresConnectionString.Check`; the builder quotes every value; the parameters field cannot carry host, user or password; secret names are `[a-z0-9-]` only |
| Performance | One unpooled round trip per test; nothing runs at start-up, and the keyring is not opened until a password is needed |
| Concurrency | Singleton service: the session password under a lock, settings through `ISettingsService`'s own gate; commands disabled while one runs |
| Error handling | 15-second connection time limit (Npgsql's default); every failure has a kind and a sentence; a failing keyring degrades to "not remembered" and never blocks a save |
| UX edge cases | Not set up, saved, saved but not remembered, busy, offline; an empty password box keeps the saved one |
| Accessibility, i18n | An accessible name on every field and button; English only, in `Strings` and `Messages` |
| Observability | No logging added: every outcome is shown, Core has no logger, and nothing secret can be logged by accident |
| Data migration | `settings.json` gains an optional `remoteDatabase` object; older files load unchanged. No database change |
| Deployment | Android gains the `INTERNET` permission (no prompt). Linux needs `secret-tool` for a remembered password. Installer unchanged |
| Licensing | Npgsql (PostgreSQL License), System.Security.Cryptography.ProtectedData (MIT); `secret-tool` (LGPL) is run, not linked |
| Testing | Fakes for the store, the tester and the process runner; one real-socket test for a refused connection; the DPAPI test is skipped off Windows; no PostgreSQL server and no real keyring in the suites; the Android head by build and by hand |
| Documentation | README and RELEASENOTES in PHASE04 and PHASE06; RELEASE-ANDROID.md in PHASE06 |
