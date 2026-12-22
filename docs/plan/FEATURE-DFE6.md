# FEATURE-DFE6 — Android app in this repository

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-dfe6-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-22-android-sqlite-catalogs

## Objective

Bring Enigma.MobileTasks back into this repository as `Enigma.Tasks.Android`, on the shared Core and
the shared database, with everything it gained: catalogs, "new list from a catalog", "save as
catalog", "add from a catalog".

## Context & constraints

- Source: `../Enigma.MobileTasks`, commit `6127d42` (its 2.0.0 plus the publish scripts). **That commit
  is on no branch there**: `develop` was reset to `origin/develop` (1.2.0) on 2026-11-18, and the
  catalogs exist only in it. That repository is read, never written.
- Its Core is this Core plus `CatalogOperations`, `CatalogStore`, `AddAsync`, stream import/export with a
  4 MB bound, and a source-generated settings serializer (a trimmed build has no reflection JSON).
- `ApplicationId` `io.github.enigmalibs.mobiletasks` and the private data folder `Enigma.MobileTasks` are
  the installed app's identity and data.
- The solution must still build and test without the Android workload.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which mobile state? | `6127d42` | The only one with the library feature the request describes | `develop` (1.2.0) |
| Project names | `Enigma.Tasks.Android` (head) and `Enigma.Tasks.Mobile` (its UI, net10.0) | The UI is testable without the workload only as a library of its own | One Android project, untestable; keeping `.App` |
| Git history | Copied, with the source commit recorded | A run may not merge unrelated histories; the old repository keeps its own | Subtree merge |
| Its roadmap, plans, done docs | Not copied | They describe the other repository's work; ids stay valid there | Merge the registries |
| ApplicationId, data folder | Unchanged | A new one installs a second app without the lists | Rename |
| Version | 3.0.0, shared, release notes "(unreleased)" | One `<Version>` drives Android's versionCode, which must exceed 2.0.0's 20000 | Two versions |
| Packages | Avalonia set 12.1.6 for both applications | The mobile palette package needs 12.1.4 or later, and versions are central | Downgrade mobile |

## PHASE01 — Catalog model & streams in Core

**Status:** DONE
**Branch:** `feature/feature-dfe6-phase01-core-catalogs`

1. Bump the shared packages.
2. `CatalogOperations`, `ICatalogStore` / `CatalogStore` (kind `Catalog`, unticks what comes in),
   `AddAsync`, stream import (4 MB bound) and export.
3. Settings through a source-generated serializer; per-platform locations and default theme.

Acceptance: the mobile Core tests for these pass here; the desktop is unchanged; zero warnings.

## PHASE02 — Mobile UI library

**Status:** TODO
**Branch:** `feature/feature-dfe6-phase02-mobile-ui`

Copy `Enigma.MobileTasks.App` and its tests as `Enigma.Tasks.Mobile` / `.UnitTests`, on the shared Core
and the database. Acceptance: its UI suite passes, bar tests of the file storage itself; a phone's
existing lists, catalogs and folded categories are imported.

## PHASE03 — Android head, scripts & docs

**Status:** TODO
**Branch:** `feature/feature-dfe6-phase03-android-head`

`Enigma.Tasks.Android` (not built by the solution), `scripts/publish-android.*`, version 3.0.0, release
notes, runbook, README. Acceptance: Debug and trimmed Release builds succeed; the Release `.apk` holds
the SQLite native library for each ABI, keeps the application id and has a versionCode of 30000.

## Out of scope

Changing the Enigma.MobileTasks repository; an iOS head; a signed release.
