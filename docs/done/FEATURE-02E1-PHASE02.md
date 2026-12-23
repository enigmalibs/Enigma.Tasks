# FEATURE-02E1-PHASE02 — One SQL repository for both engines

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

`SqlListRepository` replaces `SqliteListRepository`: the same portable statements, written against
`System.Data.Common`, over an `IListDatabase` that opens the connection and names the person. Lists now belong to
that person, and nobody else reads, saves or deletes them. The local file still has one person, `Me`.

## Files touched

- Created: `src/Enigma.Tasks.Core/Storage/Profiles.cs`, `IListDatabase.cs`, `Sql/SqlListRepository.cs`
- Deleted: `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteListRepository.cs`
- Renamed: `SqliteListRepositoryTests.cs` to `SqlListRepositoryTests.cs`
- Modified: `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteDatabase.cs`, `Storage/Legacy/LegacyFileImporter.cs`; both
  applications' `ServiceCollectionExtensions.cs`; the Core and desktop test fixtures; `README.md` (test count)

## Decisions taken at build time

- The person's name is read inside the operation, once the database could be opened: a database that is not set up
  is reported before a missing name.
- Every operation goes through one private method that holds the connection, the transaction and the person, so
  none can forget one of them.

## Deviations & follow-ups

- Reading the lists now takes SQLite's write lock for a moment, since every operation makes sure of the person
  first. Two programs reading at once wait for each other, within the 5-second busy timeout.
- PostgreSQL runs these statements for the first time in PHASE04, and there without a server to test against.
- The documentation sweep found nothing stale but the test count.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 631 (Core 305, Desktop 142, Mobile 184), 630 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors. No fix cycle.
- New tests: each person's own lists; one person under several spellings; three names refused; another person's list
  neither saved nor deleted; 450 items in 3 categories, more than two statements' worth, whole and in order.
- `grep -rn "SqliteListRepository\|Microsoft.Data.Sqlite" src/Enigma.Tasks.Core/Storage/Sql` prints nothing.
