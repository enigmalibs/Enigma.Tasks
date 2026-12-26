# FEATURE-107E — Release 3.3.0

**Run:** feature/2026-12-26-phone-drag-reorder

## Summary

3.3.0, for the desktop and the phone, is ready to be merged, tagged and published: version, release notes, README, and
an `.apk` checked and tried over 3.2.0.

## Files touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`

## Decisions taken at build time

- The Android application and the Linux publish were each built from a clean copy of the tracked files, as for 3.2.0.
- Packages held back, as planned: the Avalonia set (12.1.6, 12.2.2 is out), `Enigma.Avalonia.Desktop` (1.0.0, 1.3.0),
  the .NET 11 generation of `Microsoft.Data.Sqlite`, `Microsoft.Extensions.Hosting`, `ProtectedData` and `Npgsql`, and
  `xunit.v3` (4.0.3, 4.0.4).
- Documentation sweep: the README's *What's new*. The runbooks need no change.

## Deviations & follow-ups

- The `.apk` is signed with this machine's debug key, as 3.0.0 to 3.2.0: it updates those in place, and is not a build
  to give to others.
- Not done here: the Windows MSI, which needs Windows, starting the desktop application from a real launcher, and trying
  the drag on a real phone.

## Build/test evidence

- Baseline of the run: see `FEATURE-DBFB-PHASE01.md`.
- Release configuration, solution: 0 warnings, 0 errors. Tests: 955 (Core 400, Desktop 231, Mobile 324), 954 passed, the
  same 1 skipped. No fix cycle.
- `packaging/linux/publish.sh` succeeds, 64 MB. The desktop assembly says `3.3.0.0`, in the build and in the publish.
- `dotnet publish src/Enigma.Tasks.Android -c Release` succeeds without a warning. `apksigner`: verifies, v2 scheme,
  the certificate of 3.2.0 (`383058ab…6503dcb3`). `aapt2`: versionCode 30300, versionName 3.3.0, the same permissions
  as 3.2.0.
- On the emulator (Pixel 6, Android 16): installed over the 3.2.0 `.apk`, its lists are still there, sorted by name; one
  was dragged, and is where it was put after a restart.
- `artifacts/Enigma.Tasks-3.3.0.apk`, which git ignores, is that `.apk`.
