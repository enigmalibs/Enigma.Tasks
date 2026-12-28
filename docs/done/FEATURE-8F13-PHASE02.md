# FEATURE-8F13-PHASE02 — Keep a copy of the remote lists

**Run:** feature/2026-12-28-offline-mode

## Summary

`ServerCopy` keeps the remote database's lists in a file of its own, `remote.db`: each one as it is here and as the
server last had it. It knows what has yet to be sent, and loses nothing of what changes while something is on its way.
Nothing uses it yet.

## Files touched

- Created, under `src/Enigma.Tasks.Core/Storage/Offline`: `ServerCopy.cs`, `CopiedList.cs`, `KeptList.cs`,
  `KeptSharing.cs`, `ServerCopyJsonContext.cs`; tests — `tests/Enigma.Tasks.Core.UnitTests/ServerCopyTests.cs`
- Modified, under `src/Enigma.Tasks.Core`: `Settings/DataLocation.cs`, `Storage/UpdateResult.cs`,
  `Storage/Sqlite/SqliteDatabase.cs`, `Storage/Sql/SqlListRepository.Statements.cs`,
  `Storage/Remote/PostgresConnectionString.cs`; `README.md` (test count)

## Decisions taken at build time

- What was in a list before its last change is kept too. A change made to it is merged instead of refused: the server's
  lists can arrive between a tick and its save.
- `UpdateResult.Merged` came with it, a phase early.
- A search path among the connection's parameters is part of whose copy it is: it leads to other tables. The other
  parameters and the user name are not.
- A deleted list always waits for the server to be told, also when it was never sent: an answer may have been lost.
- A list the server gives starts at the server's version, and counts by itself from there.

## Deviations & follow-ups

- What was never sent for a connection that is not used any more stays in the file. It goes when that connection is used
  again.
- A damaged `remote.db` is an error message that names the file, as for `tasks.db`; it is not replaced.

## Build/test evidence

- Baseline: see `FEATURE-8F13-PHASE01.md`.
- 0 warnings, 0 errors. 1123 tests (Core 556, Desktop 240, Mobile 327), 1122 passed, 1 skipped (Windows only). No fix
  cycle.
- Tests added, over a real file: 17 — nothing before the first whole read, a list as it was after a restart, pending
  until settled, received without touching what is pending, a change during a sending, one person's lists unseen by
  another, forgetting, twenty saves at once.
