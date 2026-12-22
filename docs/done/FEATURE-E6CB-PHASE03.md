# FEATURE-E6CB-PHASE03 — Desktop on the database

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

The desktop keeps its lists in `tasks.db`. The first start after 1.0 imports the JSON files from the
folder in use, reopens the same list and keeps the same categories folded. A list is identified by an
id, not by a file.

## Files touched

- Created: `Workspace/IWorkspaceInitializer.cs`, `Workspace/WorkspaceInitializer.cs`, their tests
- Renamed: `Settings/SettingsLocation.cs` → `Settings/DataLocation.cs`
- Deleted: `Workspace/WorkspaceLoadResult.cs`
- Modified: Core `Workspace/`, `Settings/`, `Model/TaskList.cs`, `Storage/`; the desktop's services,
  Lists and Settings pages, strings and registrations; both test projects; `README.md`,
  `packaging/linux/uninstall.sh` (a comment)

## Decisions taken at build time

- `SaveScheduler` writes a snapshot taken on the interface's thread, one write at a time, and a flush
  waits for a write already under way. A database save lasts longer than a file write did, and the list
  goes on changing meanwhile.
- A chosen folder that is missing (an unmounted drive) is reported while there is no list, and retried
  at each start.
- `ListFileName.Unique` and the folder picker went with the files they served.

## Deviations & follow-ups

- Gone from the interface: *Change folder*, *Refresh*, the folder button and path on the Lists page,
  the file name on a card. Settings shows the database and opens its folder.
- A 1.0 user who shared a synced folder between two machines loses that; the README says so.
- The application does not quit on SIGTERM: the host catches it and the window stays. Not changed here.

## Build/test evidence

- 0 warnings; Core 145, Desktop 85; 0 failed (one fix cycle: the icon count of the Lists page).
- Tests of removed features (folder change, refresh, file naming) went with them; added: initializer (6),
  scheduler (1).
- The real application, started on a scratch 1.0 profile: 2 lists and 94 items imported, last list and
  folded category carried over, source file byte-identical.
