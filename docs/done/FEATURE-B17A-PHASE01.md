# FEATURE-B17A-PHASE01 — Publish scripts

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

One command publishes the desktop application on each platform, as in Enigma.GitClient: `publish.ps1` or `publish.bat`
on Windows, `publish.sh` on Linux. The icon is written beside the executable, where the Windows installer takes it.

## Files touched

- Created: `packaging/windows/publish.ps1`, `publish.bat`; `packaging/linux/publish.sh`; tests
  `AssemblyNameConsistencyTests.cs`
- Modified: `Enigma.Tasks.Desktop.csproj`; `AppIconTests.cs`; `README.md`, `docs/RELEASE.md`

## Decisions taken at build time

- The scripts are Enigma.GitClient's with the names changed; `publish.sh` also says where the icon is.
- Documentation sweep: the README's layout names the publish scripts.

## Deviations & follow-ups

- `publish.ps1` and `publish.bat` were not run: there is no Windows here. Their `dotnet publish` line was, on Linux.

## Build/test evidence

- Baseline of the run: see `BUG-46AE.md`.
- Solution: 0 warnings, 0 errors. Tests: 840 (Core 387, Desktop 214, Mobile 239), 839 passed, the same 1 skipped. No
  fix cycle.
- `publish.sh`, started from `/`: exit code 0, 64 MB, the launcher and `app.ico` in the publish folder. The published
  application starts (a virtual KWin session, a scratch profile) with the window class the launcher entry expects.
- The win-x64 publish: exit code 0, 170 MB, `app.ico` identical to the asset, and the new icon inside the `.exe`.
- `publish.bat` is CRLF in the working tree, `publish.sh` is 100755 in the index.
