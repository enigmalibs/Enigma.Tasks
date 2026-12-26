# CODE-REVIEW-D60E-PHASE35 — [Low] Register a remote user once

**Run:** review/2026-12-26-solution-review-fixes

## Summary

An operation on the remote database no longer starts by adding and reading the person it is for: the first one does,
and the repository remembers who they are for as long as the name and the connection stay the same. Fixes PERF-02.

## Files touched

- Created: `src/Enigma.Tasks.Core/Storage/UnknownUserException.cs`
- Modified, under `src/Enigma.Tasks.Core/Storage`: `IListDatabase.cs`, `Remote/PostgresDatabase.cs`,
  `Sqlite/SqliteDatabase.cs`, `Sql/SqlListRepository.cs`, `.Content.cs` and `.Sharing.cs`
- Created, tests: `KnownUserTests.cs`, `Infrastructure/TracedServer.cs`; modified: `PostgresDatabaseTests.cs`

## Decisions taken at build time

- The database says what an identity may be remembered for (`UserScope`): the saved connection for PostgreSQL, nothing
  for the local file, where asking costs no round trip.
- A database that was made again no longer knows the person. Reading lists now starts from their row, and adding one
  takes its owner from it, so either notices without a statement more; the person is registered and the operation
  starts over. The other operations find nothing to change, as they would for somebody just registered.
- An identity is remembered only once the operation is committed: a rollback takes the registration with it.
- The pool stays off. The reason was in the remarks of the class, and the line now points to it.

## Deviations & follow-ups

- There is no PostgreSQL server here: the two statements that changed ran on SQLite only. They use nothing but a left
  join and `INSERT … SELECT`, which both engines have. Worth one refresh and one new list on a real server before a
  release.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 503, Desktop 240 (1 skipped: Windows only), Mobile 327 = 1070; 0 failed.
- No fix cycle.
- Tests added: only the first operation asks, counted in the statements the engine ran; another name or server asks
  again; a database made again knows the person again, when reading and when adding; a registration that was rolled
  back is not remembered; the local file is always asked.
