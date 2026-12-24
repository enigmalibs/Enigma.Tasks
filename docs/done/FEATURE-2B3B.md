# FEATURE-2B3B — Rename the app to Enigma.Tasks.Desktop

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

`Enigma.Tasks.App` is now `Enigma.Tasks.Desktop` — folders, projects, namespaces, assembly and
`avares://` name, `StartupWMClass` — so the repository can hold an Android application beside it. No
behaviour changed. The command (`enigma-tasks`), the launcher name ("Lists") and the data folder stay.

## Files touched

- Renamed: `src/Enigma.Tasks.App/` → `src/Enigma.Tasks.Desktop/`,
  `tests/Enigma.Tasks.App.UnitTests/` → `tests/Enigma.Tasks.Desktop.UnitTests/`
- Modified: `Enigma.Tasks.slnx`, the Core project file, `packaging/linux/*`, `README.md`, `docs/RELEASE.md`

## Decisions taken at build time

- `uninstall.sh` also recognises a symlink to `Enigma.Tasks.App`, 1.0.0's launcher; without it the
  link would have been left behind as "not ours".

## Deviations & follow-ups

- None. An application already installed keeps running from its old build until `install.sh` is run
  again; the upgrade replaces the folder and the symlink.

## Build/test evidence

- **Run baseline** (starting `HEAD` 8d2e1c9): `dotnet build` 0 warnings; 221 tests, 0 failed.
- Now: 0 warnings; Core 131, Desktop 90 — 221 passed. No test added: nothing new to assert.
- In a scratch home: uninstalled a 1.0.0-shaped installation, upgraded one, uninstalled the result —
  nothing of the application left behind.
