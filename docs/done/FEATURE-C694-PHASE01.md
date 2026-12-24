# FEATURE-C694-PHASE01 — Desktop and Linux installer icons

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

The desktop application has the final3 icon: the executable, the window, and the Linux launcher, which now gets eight
sizes. The SVG masters are in the repository, as in Enigma.GitClient.

## Files touched

- Created: `packaging/icon/enigma-tasks.svg`, `enigma-tasks-small.svg`; `packaging/linux/icons/enigma-tasks-24.png`,
  `-96.png`; tests `AppIconTests.cs`, `Infrastructure/RepositoryRoot.cs`
- Modified: `src/Enigma.Tasks.Desktop/Assets/app.ico`; the six other PNGs of `packaging/linux/icons/`; `install.sh`,
  `uninstall.sh`; `README.md`, `docs/RELEASE.md`

## Decisions taken at build time

- `AppIconTests` finds the repository through a shared `RepositoryRoot`, which FEATURE-B17A's tests need too.
- Documentation sweep: eight sizes in the README and the runbook; the README's layout names `packaging/`.

## Deviations & follow-ups

- The 1.0.0 installed on this machine was left alone: run `packaging/linux/install.sh` to get the new version and icon.

## Build/test evidence

- Baseline of the run: see `BUG-46AE.md`.
- Solution: 0 warnings, 0 errors. Tests: 831 (Core 387, Desktop 205, Mobile 239), 830 passed, the same 1 skipped. No
  fix cycle.
- `cmp`: `app.ico`, the two SVGs and the eight PNGs are the delivered files.
- `install.sh` into a scratch `XDG_DATA_HOME` wrote the application, the entry and the eight icons, each identical to
  its source; `uninstall.sh` removed all of them.
