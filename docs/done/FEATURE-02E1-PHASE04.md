# FEATURE-02E1-PHASE04 — PostgreSQL storage, database choice

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The lists can be read from and written to the remote PostgreSQL database: `PostgresDatabase` opens the saved
connection for the shared repository, and `ActiveListRepository` picks the local or the remote one from
`AppSettings.Database` at each call. No screen changes that setting yet, and its default, `Local`, changes nothing.

## Files touched

- Created: `src/Enigma.Tasks.Core/Settings/DatabaseKind.cs`, `Storage/ActiveListRepository.cs`,
  `Storage/Remote/PostgresDatabase.cs`; `ActiveListRepositoryTests.cs`, `PostgresDatabaseTests.cs`
- Modified: `Settings/AppSettings.cs`, `RemoteDatabaseSettings.cs`, `Storage/Remote/RemoteDatabaseService.cs`; both
  applications' `ServiceCollectionExtensions.cs` and `CompositionRootTests.cs`; `SettingsServiceTests.cs`,
  `RemoteDatabaseServiceTests.cs`; `README.md` (test count)

## Decisions taken at build time

- Saved parameters that Npgsql accepts one by one but not together, such as `Multiplexing=true` without a pool,
  are a storage failure with a sentence. The plan's list of exceptions would have let them end the application.
- The version check is a method of its own, so its two sentences are tested without a server.

## Deviations & follow-ups

- **For the owner, on a real server; nothing below was run, there is none here:** run the schema 2 script on an
  empty database; create, change, tick, rename and delete lists and catalogs; open a database without the tables,
  then one made with the earlier script; stop the server while the application runs.
- PostgreSQL refuses the character U+0000, which SQLite stores. A list that holds one, which only an imported JSON
  file could bring, is refused with the server's own message.
- The documentation sweep found nothing stale but the test count: the README still says that the connection is only
  saved and tested, which holds until FEATURE-3FE9 adds the switch.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 659 (Core 332, Desktop 142, Mobile 185), 658 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`, a full rebuild: 0 warnings, 0 errors.
- One fix cycle: three calls in a new test lacked the test's cancellation token, which an analyzer refuses.
- New tests: the setting decides where each operation goes; nothing saved, a password to enter again and a missing
  name each have their sentence; engine failures get the connection test's sentences, never the password; the
  versions of the tables; the setting and the name survive a restart. On the phone's real container, `Remote` with
  nothing saved is an error and not the local lists.
