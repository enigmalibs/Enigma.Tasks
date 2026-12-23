# FEATURE-02E1-PHASE01 — Schema 2: users, owners, sharing

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The local database and the PostgreSQL script move to schema version 2: `users`, `list_members`, and an owner and a
version on every list. A local file at version 1 is not converted: it is renamed `tasks.v1.db` beside the new one,
and the application says so once. The repository gives every list to the one local user, `Me`; nothing else changes.

## Files touched

- Created: `tests/Enigma.Tasks.Core.UnitTests/SqliteDatabaseTests.cs`
- Modified: `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteDatabase.cs`, `SqliteListRepository.cs`;
  `src/Enigma.Tasks.Core/Workspace/WorkspaceInitializer.cs`, `IWorkspaceInitializer.cs`, `WorkspaceProblem.cs`;
  `database/postgresql/create-database.sql`; `PostgresCreationScriptTests.cs`, `WorkspaceInitializerTests.cs`, both
  test projects' fixtures (`TempWorkspace.cs`, `TempApp.cs`); `README.md` (test count)

## Decisions taken at build time

- The 99th name is tried without looking first, so that the file system's own "already exists" is the error reported.

## Deviations & follow-ups

- A database set aside takes with it the record of which version 1.0 JSON files were imported. If their folder is
  still there, those files are imported again into the new database.
- Two instances started at the same instant over a version 1 file could both try to move it: the second reports a
  failure and works at its next start. Not handled: it takes a double start on the very first run after an update.
- PostgreSQL: the script was compared with the local schema as text, by the tests. It was not run: no server here.
- The documentation sweep found nothing stale but the test count.

## Build/test evidence

- Baseline of the run (`48476b6`: `8c00032` plus the claim commit's documents): solution 0 warnings, 0 errors;
  618 tests (Core 292, Desktop 142, Mobile 184), 617 passed, 1 skipped (DPAPI, Windows only);
  `dotnet build src/Enigma.Tasks.Android -c Release` 0 warnings, 0 errors.
- How the run executes the suites: `dotnet build Enigma.Tasks.slnx --no-incremental`, then the three test
  executables side by side, the phone's headless classes spread over five processes. The total is checked against
  the number of tests, so none is left out.
- This phase: 0 warnings, 0 errors; 623 tests (Core 297, Desktop 142, Mobile 184), 622 passed, the same 1 skipped.
  No fix cycle.
- New tests: a new file's version and six tables; a version 1 file set aside, a second one beside it, a version 3
  file refused and unchanged; the set-aside file reported once.
- `grep -c "ENABLE ROW LEVEL SECURITY"` on the script prints 6; no source file names `Migrations` any more.
