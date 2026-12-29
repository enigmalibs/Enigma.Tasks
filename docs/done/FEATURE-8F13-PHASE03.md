# FEATURE-8F13-PHASE03 — Work from the copy when offline

**Run:** feature/2026-12-28-offline-mode

## Summary

The remote database's lists can be read, changed, made and deleted without the server, once it gave them a first time.
Every change goes to the copy first, then to the server. The next read the server answers sends what is left, merged with
what others did. Two changes that cross while online are merged the same way, where the later one used to be refused.

## Files touched

- Created, under `src/Enigma.Tasks.Core/Storage`: `Offline/OfflineListRepository.cs`, `Offline/ServerSync.cs`,
  `Offline/ServerStatus.cs`, `ServerUnavailableException.cs`, `ListRefusedException.cs`; tests —
  `OfflineListRepositoryTests.cs`
- Modified, under `src/Enigma.Tasks.Core`: `Storage/Offline/ServerCopy.cs`, `CopiedList.cs`, `Storage/UpdateResult.cs`,
  `ListChangedElsewhereException.cs`, `Storage/Remote/PostgresDatabase.cs`, `Storage/Sqlite/SqliteDatabase.cs`,
  `Workspace/WorkspaceStore.cs`, `Services/Library.cs`, `Services/ConnectionEditor.cs`, `Resources/CoreText.cs`,
  `DependencyInjection/ServiceCollectionExtensions.cs`
- Modified: `App.axaml.cs` of both applications, `src/Enigma.Tasks.Android/Resources/xml/*.xml`, `README.md`; tests —
  `Infrastructure/TempCore.cs`, `Infrastructure/BreakableListRepository.cs`, both `TempApp.cs`, `ServerCopyTests.cs`,
  `BackupServiceTests.cs`, `KnownUserTests.cs`, `SqlListRepositoryTests.cs`, `PostgresDatabaseTests.cs`

## Decisions taken at build time

- The copy remembers the last 20 versions of a list, instead of the one before. After a merge the application still works
  from an older version for a moment, and so does a second window: each change is merged from the version it was made to.
- A change waits 2 seconds for the server, then goes on being sent by itself. The saves are written one after the other:
  with a weak network, each would have waited 15 seconds before the next one was even in the copy.
  `Library.FinishAsync` waits for them when the application is closed or left.
- A server that just failed is not asked again for 2 seconds, not 5: it is enough for the catalogs, read right after the
  lists, and *Try again* must not answer without having tried.
- The server is not talked to while the connection changes. A conversation in progress is cut short: the rest of it would
  have gone to the new database.
- Whatever is not an answer of the server may end by itself; an answer that refuses may not, unless it says that the
  server is busy, starting or stopping.
- `ListRefusedException` is for both engines: SQLite's constraints give it too.
- A list the server refuses stays on the device, and is reported each time it is saved, as before.

## Deviations & follow-ups

- The lists are read once per exchange, before anything is sent. The plan expected a second read.
- Until PHASE05 and PHASE06 nothing on screen says that the application is offline.
- There is no PostgreSQL server here: the statements are those that were there, but the failures of a real network were
  only made up. Worth a try with the server stopped, before a release.

## Build/test evidence

- Baseline: see `FEATURE-8F13-PHASE01.md`.
- 0 warnings, 0 errors. 1147 tests (Core 580, Desktop 240, Mobile 327), 1146 passed, 1 skipped (Windows only).
- Three fix cycles: a corrected connection was not asked at once; a list the stand-in already had was taken for a server
  that does not answer; three tests expected the exact type of an exception that has become more precise.
- Tests added: 24 — among them everything offline then sent, both sides merged, somebody faster, a list that is gone,
  answers that are lost, a refused content, another connection, a slow server, the status and its reasons.
