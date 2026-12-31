# FEATURE-0F52 — Desktop: the name Enigma Tasks

**Run:** feature/2027-01-01-desktop-navigation

## Summary

The desktop application is called "Enigma Tasks" in the Linux launcher, in both Windows shortcuts, in what the packaging
scripts say, and in its window's title: "Rome — Enigma Tasks" with a list open, in both languages. It was "Lists", and
"Listes" in French. What it is identified by does not change, so an installed version is upgraded in place.

## Files touched

- Modified, `packaging/linux`: `enigma-tasks.desktop.in`, `install.sh`, `uninstall.sh`, `publish.sh`
- Modified, `packaging/windows`: `buildmsi.ps1`, `buildmsi.bat`, `publish.ps1`, `publish.bat`
- Modified: `src/Enigma.Tasks.Desktop/Resources/Strings.cs`, `ViewModels/MainWindowViewModel.cs`, `README.md`,
  `docs/RELEASE.md`
- Modified, tests: `FrenchRenderTests.cs`, `MainWindowViewModelTests.cs`, `WindowsInstallerIdentityTests.cs`

## Decisions taken at build time

- `Strings.AppName` is a constant, as whatever is the same in both languages is, and a change of language no longer
  touches the window's title.
- `buildmsi.ps1` has one name, `$ProductName`, for the product, its folder and its shortcuts, as Enigma.TextEditor's has.
  The test that ties the scripts to the window's title now reads that one.
- Documentation sweep: the README's two sections on installing, and two lines of `docs/RELEASE.md`.

## Deviations & follow-ups

- None from the plan.
- **Not run here: `buildmsi.ps1`**, which needs Windows. At the first MSI: both shortcuts are called "Enigma Tasks", and
  the two called "Lists" are gone after the upgrade.
- On Linux the new name shows once `install.sh` has run again.

## Build/test evidence

- The run's baseline is in `docs/done/FEATURE-107C-PHASE01.md`.
- 0 warnings, 0 errors. 1183 tests (Core 589, Desktop 258, Mobile 336), 1182 passed, 1 skipped (Windows only). One fix
  cycle: the new constant had to be listed among the texts that are the same in both languages.
- `install.sh --from` into temporary XDG folders: the entry is called "Enigma Tasks" and `desktop-file-validate` accepts
  it. `uninstall.sh` then removed all it had written; the two caches left are `update-desktop-database`'s.
- `bash -n` accepts the three shell scripts. `grep -rw Lists packaging` finds nothing.
