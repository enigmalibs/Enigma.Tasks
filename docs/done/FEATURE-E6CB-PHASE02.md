# FEATURE-E6CB-PHASE02 — One-time import of JSON files

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

`LegacyFileImporter` brings the JSON files of earlier versions into the database, once, without
touching them. Nothing calls it yet (PHASE03 does).

## Files touched

- Created: `src/Enigma.Tasks.Core/Storage/Legacy/`, `tests/Enigma.Tasks.Core.UnitTests/LegacyFileImporterTests.cs`
- Modified: `Storage/Sqlite/SqliteDatabase.cs` (a `legacy_imports` table), `SqliteListRepository.cs`,
  `Infrastructure/TempDatabase.cs`

## Decisions taken at build time

- A list and its import record are one transaction: a crash imports a file wholly or not at all.
- The record keeps the list id of every file, so the settings can still be re-pointed after a crash.
- A folder that is missing, or holds a file that could not be opened, is not finished and is retried
  at the next start; a file that is simply not a list is reported once and does not hold it back.
- The table went into schema version 1: no version has shipped with it yet.

## Deviations & follow-ups

- None.

## Build/test evidence

- 0 warnings; Core 147 (+6), Desktop 90; 0 failed. Baseline: see `FEATURE-2B3B.md`.
