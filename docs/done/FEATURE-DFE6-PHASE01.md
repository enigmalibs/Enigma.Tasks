# FEATURE-DFE6-PHASE01 — Catalog model & streams in Core

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

Core now holds what the phone's Core had and this one lacked: catalogs and their pick rules, adding a
list built elsewhere, import and export over streams, and settings a trimmed build can read. From
Enigma.MobileTasks `6127d42`, adapted to the database.

## Files touched

- Created: Core `Operations/CatalogOperations.cs`, `Workspace/ICatalogStore.cs`,
  `Workspace/CatalogStore.cs`, `Settings/SettingsJsonContext.cs`; `CatalogOperationsTests.cs`,
  `CatalogStoreTests.cs`
- Moved: Core `Settings/AppPaths.cs` → `src/Enigma.Tasks.Desktop/AppPaths.cs` (each application has its own)
- Modified: `Directory.Packages.props`, Core `Workspace/`, `Settings/`; the Core tests

## Decisions taken at build time

- A settings file is laid over the application's defaults before it is read: the source-generated
  serializer turns a missing property into its type's default, not the record's.
- The catalogs' legacy folder and their `catalog:` settings keys are handled by the same initializer.
- Every import, the desktop's included, now has the 4 MB bound.
- `Enigma.Avalonia.Desktop` stays at 1.0.0: nothing here needs a newer one.

## Deviations & follow-ups

- Packages: Avalonia 12.1.6, Hosting 10.0.15, xunit.v3 4.0.3, CodeCoverage 18.12.0.

## Build/test evidence

- 0 warnings; Core 173 (+28), Desktop 85; 0 failed. Baseline: see `FEATURE-2B3B.md`.
