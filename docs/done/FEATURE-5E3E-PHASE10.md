# FEATURE-5E3E-PHASE10 — Settings page, theme & README

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase10-settings-readme`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The last piece: preferences, the shortcuts that make the application feel like a desktop
application, and a README that documents the format precisely enough to write a compatible file
by hand.

- **Settings page**, built from `SettingsCard` / `SettingsCardExpander`: the theme (Système /
  Sombre / Clair, applied the moment it is chosen and remembered), the workspace folder — shown,
  openable in the file manager, and changeable, with the lists re-read from the new location —
  the file format explained in the app itself, and an about card with the version and where the
  preferences live.
- **Window shortcuts**: `Ctrl+N` new list, `Ctrl+O` open a file, `Ctrl+S` export the open list as
  JSON, `Ctrl+Shift+S` as Markdown, alongside the page's `Ctrl+E` and `Ctrl+Z`.
- **README** — what the application is, how to run it, where the lists live, both formats with
  the compatibility guarantee spelled out, the shortcuts, and how to build and test.

## Files/modules touched

Created: `tests/Enigma.Tasks.App.UnitTests/SettingsPageViewModelTests.cs`.

Modified: `README.md` (written), `ViewModels/Pages/SettingsPageViewModel.cs` (rewritten),
`Views/Pages/SettingsPageView.axaml`, `ViewModels/MainWindowViewModel.cs` (the four window
commands), `Views/MainWindow.axaml` (the key bindings), `Resources/Strings.cs`,
`tests/…/MainWindowViewModelTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What does `Ctrl+S` do in an application that saves by itself? | Export the open list as JSON | The reflex is universal, and "a copy of this list, somewhere I choose" is the only thing it can usefully mean here |
| How is the theme chosen? | A combo box of three named options | Three states do not fit a toggle, and the words (Système / Sombre / Clair) are clearer than icons |
| What happens to the open list when the folder changes? | The lists are re-read and nothing is kept open | The remembered list belongs to the old folder; `WorkspaceStore` reads its root from the settings on every call, so re-reading is all it takes |
| Does changing the folder move the files? | No | It points the application at a folder; moving files is the file manager's job, and doing it silently would be the surprising choice |
| Is the format documented in the app? | Yes, a card on the settings page | It is the thing a user needs to trust, and the README is not in front of them while they use it |

## Deviations & follow-ups

- No deviation from the plan.
- `RELEASENOTES.md` is still the empty placeholder PHASE01 created: filling it belongs to a
  release, which `dotnet-release` owns.
- The README has no screenshot. One could not be captured: the desktop session was locked for
  the whole run, and the headless renderer produces frames rather than a window worth
  photographing. Adding `docs/screenshot.png` is a one-minute follow-up on an unlocked session.
- **Verified against the real application again**: launched with its data folder pointed at a
  throwaway directory holding `liste-judith.json`, the app started, read the workspace, wrote
  `settings.json` naming the list it had open, and shut down cleanly — and the list file was
  **byte-identical** afterwards (`diff` reports no change).
- No fix cycle was used.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx --no-incremental` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 212, failed: 0** (6 new).
- Acceptance criteria: the theme is applied immediately and survives a restart (the settings
  service is what `App` listens to, and the round trip is tested) ✔ · changing the workspace
  folder re-reads the lists from the new location and persists ✔ · the README documents the
  format precisely enough to hand-write a compatible file ✔ · the whole solution builds with zero
  warnings and the suite is green ✔.
