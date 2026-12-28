# CODE-REVIEW-D60E-PHASE25 — [Low] No raw system error texts

**Run:** review/2026-12-26-solution-review-fixes

## Summary

A failure is told in the application's own words and in its language. What the applications throw themselves reads as
before; what the system or a library says is replaced by a sentence by kind, and stays in the log. Fixes EXC-04.

## Files touched

- Modified, Core: `Diagnostics/ExceptionExtensions.cs` (`Explanation`), `Resources/CoreText.cs`; `ListJsonSerializer.cs`,
  `SettingsService.cs`, `SettingsNotSavedException.cs`, `FileSecretStore.cs`, `ISecretProtector.cs`, `DatabaseSwitcher.cs`,
  `BackgroundTasks.cs`, `LegacyFileImporter.cs`, `SqliteDatabase.cs`, `PostgresConnectionTester.cs`,
  `PostgresConnectionString.cs`
- Modified, desktop: `ListActions.cs`, `MainWindowViewModel.cs`, `BackupViewModel.cs`, `DatabaseViewModel.cs`
- Modified, phone: `App.axaml.cs`, `ListActions.cs`, `ShellViewModel.cs`, `BackupViewModel.cs`,
  `RemoteDatabasePageViewModel.cs`, `Resources/Strings.cs`; Android `AndroidKeystoreProtector.cs`
- Modified, Core tests: `ExceptionExtensionsTests.cs`, `BackgroundTasksTests.cs`, `ListJsonSerializerTests.cs`,
  `PostgresConnectionStringTests.cs`, `PostgresConnectionTesterTests.cs`, `SettingsServiceTests.cs`,
  `SqlListRepositoryTests.cs`

## Decisions taken at build time

- One property, `exception.Explanation`, beside `IsExpected`: every place that catches a failure to report it uses both.
- JSON that cannot be read is told by its line, which helps whoever wrote the file by hand.
- A connection parameter that Npgsql refuses is still named: the parameters are tried one at a time.
- The Keystore throws a `SecretStoreException`, whose message is for the user. A `CryptographicException` is the system's.

## Deviations & follow-ups

- "The server answered: …" still quotes PostgreSQL. It says whose words they are, and they come in the server's language.
- The first line `secret-tool` writes is still shown when it fails: it is a program's answer, not an exception's.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 478, Desktop 234 (1 skipped: Windows only), Mobile 324 = 1036; 0 failed. Android Release:
  0 warnings, 0 errors.
- Three fix cycles, all for tests that expected the system's words or had no sample for a number's type. The second one
  changed nothing: its edit was refused, as the text to replace is there twice.
- Tests added: each kind of failure and its sentence; what is ours is passed on; a database that cannot be opened.
