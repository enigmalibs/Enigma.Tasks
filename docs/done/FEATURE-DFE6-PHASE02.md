# FEATURE-DFE6-PHASE02 — Mobile UI library

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

`Enigma.Tasks.Mobile` is the phone application's whole interface, from Enigma.MobileTasks `6127d42`,
on the shared Core and the SQLite database. What an installed 1.x or 2.0 kept — lists, catalogs,
folded categories, settings — is brought in on the first start; its files stay where they are.

## Files touched

- Created: `src/Enigma.Tasks.Mobile/`, `tests/Enigma.Tasks.Mobile.UnitTests/`
- Modified: `Enigma.Tasks.slnx`, `Directory.Packages.props`

## Decisions taken at build time

- The data folder keeps its old name, `Enigma.MobileTasks`: an update must find its data again.
- Folded categories are keyed by list id, unique across lists and catalogs, so the `catalog:` prefix
  is gone.
- The start-up import, the lists and the catalogs share one failure message: they are one database now.
- The desktop and phone interfaces stay separate projects. Their services look alike but report and
  navigate differently; merging them is not part of this work.

## Deviations & follow-ups

- Tests of the files themselves now check the database. Two are new: an update over a file-based
  version, and a database that cannot be opened.
- The import picker still proposes JSON first; the shared Core also reads a Markdown list.
- Not run on a device; the Android build is PHASE03.

## Build/test evidence

- 0 warnings; Core 173, Desktop 85, Mobile 165; 0 failed after 1 fix cycle (a test still looked a
  fold up by file name). Baseline: see `FEATURE-2B3B.md`.
