# FEATURE-B17A-PHASE03 — The Windows MSI build script

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

`packaging/windows/buildmsi.ps1` (or `buildmsi.bat`) cleans the repository, publishes for win-x64 and has Enigma.Msi
package the result as `artifacts\Enigma.Tasks.X.Y.Z.msi`, as in Enigma.GitClient. **No MSI has been built yet**: that
takes Windows and the WiX CLI.

## Files touched

- Created: `packaging/windows/buildmsi.ps1`, `buildmsi.bat`; tests `WindowsInstallerIdentityTests.cs`
- Modified: `AssemblyNameConsistencyTests.cs`; `README.md`, `docs/RELEASE.md`

## Decisions taken at build time

- `git clean` keeps `*.keystore` and `*.jks`, which Enigma.GitClient's script does not have to: this repository ignores
  them as a safety net and `scripts/publish-android.*` keep them. A test pins it.
- Documentation sweep: the README has a section on Windows; the runbook's *Why there is no MSI profile* became *The
  Windows installer's identity*.

## Deviations & follow-ups

- **To do on Windows**: run `buildmsi.bat`, install the MSI, start both shortcuts. The upgrade code can still be changed
  until a first MSI is installed somewhere, and never after.

## Build/test evidence

- Baseline of the run: see `BUG-46AE.md`.
- Solution: 0 warnings, 0 errors. Tests: 848 (Core 387, Desktop 222, Mobile 239), 847 passed, the same 1 skipped. No
  fix cycle.
- PowerShell 7.6 on Linux parses both scripts without an error.
- In a scratch clone, without `wix`: exit code 1 and the command that installs it, nothing deleted.
- In the scratch clone, with stand-ins for `wix` and the worker: untracked files deleted and a keystore kept, the real
  win-x64 publish done, and the profile written with version 3.0.0, the upgrade code, `%ProgramFiles%\Enigma Tasks`, the
  new `app.ico` and the two "Lists" shortcuts on `[INSTALLDIR]\Enigma.Tasks.Desktop.exe`.
