# FEATURE-E6CB — SQLite repository instead of files

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-e6cb-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-22-android-sqlite-catalogs

## Objective

Keep the lists and the catalogs in a database reached through a repository, instead of one JSON file
per list — in Core, so both applications share it.

## Context & constraints

- `IWorkspaceStore` is what the applications use; behind it, `WorkspaceStore` reads and writes files.
  The store keeps its role (create, import, duplicate, rename, export); only persistence moves, behind
  a new `IListRepository` that knows nothing of SQLite.
- The Android Release build is trimmed: no reflection-based mapper. Plain ADO.NET.
- Users have lists in JSON files today, on the desktop (possibly in a chosen folder) and on the phone.
- JSON and Markdown stay the import/export formats, byte for byte.
- `SaveScheduler` can still hold a write for a list that has just been deleted: an update must never
  bring a deleted list back.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| "Later I will use SQLite… Postgres… (do not plan it now)": which engine now? | SQLite now; Postgres/Neon not designed for beyond an engine-neutral interface | "Use a database repository instead of json files for both apps" is asked for now and needs an engine; SQLite is the one named for local data | An interface still backed by JSON files; a second engine |
| Access | `Microsoft.Data.Sqlite`, hand-written SQL | WorkTracker's provider; trimming-safe | Dapper (reflection emit), EF Core |
| Shape | `lists` / `categories` / `items`, UUID v7 list ids, a `kind` column for catalogs | Queryable and portable; ids within a list are already unique | One JSON document per row |
| Saving | The whole list in one transaction, update-only | Lists are a few hundred rows; simple and atomic; a deleted list stays deleted | Row-level diffing |
| Settings | Stay in `settings.json` | Per-device preferences, read before the window exists | In the database |
| Existing JSON files | Imported once, in place, never modified or deleted | It is the user's data | Delete or rename them |
| "Change folder", "Open the folder", "Refresh", the file name on a card | Removed; Settings shows the database file and opens its folder | They describe a folder of files that is gone; a SQLite file on a synced drive corrupts | Move the database around |

## PHASE01 — SQLite list repository

**Status:** DONE
**Branch:** `feature/feature-e6cb-phase01-sqlite-repository`

1. `Storage/IListRepository` (get all by kind, insert, update, delete), `ListKind`, `StoredList`,
   `ListStorageException : IOException` (the type the applications already report).
2. `Storage/Sqlite/SqliteDatabase` (file, connections, schema through `PRAGMA user_version`; refuses a
   newer schema) and `SqliteListRepository`.

Acceptance: a list round-trips byte-identically through the repository (reference fixture included),
order and ticks kept; the kinds are separate; an update of a deleted list writes nothing; a database
from a newer version and a file that is not a database are refused with a message, untouched.

## PHASE02 — One-time import of JSON files

**Status:** DONE
**Branch:** `feature/feature-e6cb-phase02-legacy-import`

1. `Storage/Legacy/LegacyFileImporter`: every `*.json` of a folder into the repository, each file
   with its record in one transaction; a folder is finished once no file failed for an I/O reason.
2. Returns the file-name → list-id map and the files that could not be read.

Acceptance: nothing is imported twice, across restarts and after a crash between files; a list
deleted afterwards does not come back; an unreadable file is reported and left alone; source files
are byte-identical afterwards.

## PHASE03 — Desktop on the database

**Status:** TODO
**Branch:** `feature/feature-e6cb-phase03-desktop-database`

1. `WorkspaceStore` over `IListRepository`; `WorkspaceEntry.Id` replaces the path.
2. `WorkspaceInitializer`: schema, import, then the settings that named files (last open list, folded
   categories) renamed to ids. Called once at start-up.
3. Settings: `LastListId`; the chosen folder is only read, as the import's source.
4. Desktop pages, wording and README follow.

Acceptance: a 1.0.0 installation (custom folder included) starts with its lists, the same one open
and the same categories folded; every operation survives a restart; whole suite green.

## Out of scope

Postgres, Neon, synchronisation, moving the settings, encryption.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security, authentication | Not applicable: a local file in the user's own profile; every value is a SQL parameter |
| Input validation | Imports keep the existing validator; 4 MB bound on every import (FEATURE-DFE6) |
| Performance | Whole-list saves, debounced 400 ms as today; off the UI thread |
| Concurrency | SQLite's own locking; one transaction per save |
| Error handling | Engine errors become `ListStorageException`, reported where file errors were |
| UX edge cases | Empty, unreadable-file and failed-start states kept |
| Accessibility, i18n | Accessible names on every new icon button; English only, as today |
| Observability | The existing logging and notifications |
| Data migration | PHASE02 and PHASE03 |
| Deployment | Installer unchanged; the Android package carries SQLite's native library |
| Licensing | Microsoft.Data.Sqlite (MIT), SQLitePCLRaw (Apache-2.0), SQLite (public domain) |
| Testing | Real SQLite files in temporary folders |
| Documentation | README, RELEASENOTES, RELEASE.md with the phase that changes them |
