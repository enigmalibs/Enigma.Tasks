# FEATURE-E6CB-PHASE01 — SQLite list repository

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

`IListRepository` — get all of a kind, insert, update, delete — and its SQLite implementation, in Core.
Nothing uses it yet; the applications move onto it in PHASE03.

## Files touched

- Created: `src/Enigma.Tasks.Core/Storage/` (`IListRepository`, `ListKind`, `StoredList`,
  `ListStorageException`, `Sqlite/SqliteDatabase`, `Sqlite/SqliteListRepository`);
  `tests/Enigma.Tasks.Core.UnitTests/SqliteListRepositoryTests.cs`, `Infrastructure/TempDatabase.cs`
- Modified: `Directory.Packages.props`, `Enigma.Tasks.Core.csproj`

## Decisions taken at build time

- Work runs on the thread pool inside the repository: SQLite's `Async` methods are synchronous.
- No connection pooling, so the file is not held open (locked, on Windows) between saves.
- The schema version is `PRAGMA user_version`; a newer one is refused before anything is written.
- `ListStorageException` derives from `IOException`, which both applications already report.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `FEATURE-2B3B.md`. Now 0 warnings; Core 141 (+10), Desktop 90; 0 failed.
