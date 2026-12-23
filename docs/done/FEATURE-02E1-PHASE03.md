# FEATURE-02E1-PHASE03 — Sharing and versions in storage

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The repository can share a list, stop sharing it, and let a member leave it. Every save names the version it was
made from: one made from an older version writes nothing. The store turns such a refusal into a
`ListChangedElsewhereException`, which PHASE05 will act on. No screen shows any of this yet.

## Files touched

- Created, in `src/Enigma.Tasks.Core/Storage/`: `ListSharing.cs`, `UpdateResult.cs`, `ShareOutcome.cs`,
  `ShareResult.cs`, `ListChangedElsewhereException.cs`
- Modified: `Storage/IListRepository.cs`, `StoredList.cs`, `ListStorageException.cs`, `Sql/SqlListRepository.cs`;
  `Workspace/WorkspaceEntry.cs`, `WorkspaceStore.cs`, `IWorkspaceStore.cs`, `SaveScheduler.cs`;
  `SqlListRepositoryTests.cs`, `WorkspaceStoreTests.cs`, `RecordingWorkspaceStore.cs`; `README.md` (test count)

## Decisions taken at build time

- `SaveAsync` copies the list before it waits for its turn. Until now the copy was made at once; behind the
  semaphore it would have been made on another thread, while the interface was changing the list.
- A deletion takes its turn with the saves. Otherwise a save running at that moment would find the list gone and
  report that somebody else had deleted it.

## Deviations & follow-ups

- Until PHASE05, a refused save is reported like any failed save, and is refused again at each change.
- The documentation sweep found nothing stale but the test count.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 646 (Core 320, Desktop 142, Mobile 184), 645 passed, the same 1 skipped.
  No fix cycle.
- New tests, in the repository: versions over two saves; a stale save; eight saves of one version, of which one
  passes; the five outcomes of sharing; a member reading and saving; a member leaving; the owner deleting; sharing
  stopped; members in order. In the store: a change and a deletion made elsewhere; a snapshot, then its entry; ten
  saves at once; the sharing kept on the entry.
- `grep -rn "Task<bool> UpdateAsync" src --include=*.cs` prints nothing.
