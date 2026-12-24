# FEATURE-9720-PHASE01 — Backup file: everything in one JSON

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

Core can write every list and catalog of the database in use to one JSON file, and add such a file to the database in
use. Nothing is visible yet: the two applications only register the service.

## Files touched

- Created: Core `Backup/` (`BackupContent`, `BackupSummary`, `BackupFile`, `IBackupService`, `BackupService`),
  `Workspace/BoundedText.cs`; tests `BackupFileTests.cs`, `BackupServiceTests.cs`
- Modified: Core `Workspace/WorkspaceStore.cs`; both `ServiceCollectionExtensions.cs` and `CompositionRootTests.cs`;
  `README.md` (test count)

## Decisions taken at build time

- The version is checked before `lists` and `catalogs` are looked at, not after as in the plan's table. A newer version
  may hold something else than arrays there, and "written by a newer version" is then the useful sentence.
- A `version` that is not a number makes the file "not an Enigma.Tasks backup".
- The bounded read of an imported file moved out of `WorkspaceStore` into a helper both use, instead of a second copy.

## Deviations & follow-ups

- The acceptance `grep` for `JsonSerializer.Serialize` finds one line, `ListJsonSerializer.Serialize`: the list
  format's own writer, which the plan asks for. No reflection-based serializer is used.
- The bound of 16 MB is on reading only. A database that large would export a file that cannot be imported again.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 767 (Core 384, Desktop 172, Mobile 211), 766 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors. No fix cycle.
- New tests: the file as documented, character by character; every refusal with its code and sentence; a bad entry
  named by its position; export, import elsewhere and export again give the same bytes; importing twice; a bad list adds
  nothing; catalogs come back unticked; the size bound; a database that fails part-way.
