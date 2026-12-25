# FEATURE-716A — Release 3.2.0

**Run:** feature/2026-12-25-capital-first-letter

## Summary

3.2.0, for the desktop and the phone, is ready to be merged, tagged and published: version, release notes, README, and
an `.apk` checked and tried over 3.1.0.

## Files touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`

## Decisions taken at build time

- The Android application and the Linux publish were each built from a clean copy of the tracked files, as for 3.1.0.
- Packages held back, as planned: the Avalonia set (12.1.6, 12.2.2 is out), `Enigma.Avalonia.Desktop` (1.0.0, 1.3.0),
  the .NET 11 generation of `Microsoft.Data.Sqlite`, `Microsoft.Extensions.Hosting`, `ProtectedData` and `Npgsql`, and
  `xunit.v3` (4.0.3, 4.0.4).
- Documentation sweep: the README's *What's new*. The runbooks need no change.

## Deviations & follow-ups

- The `.apk` is signed with this machine's debug key, as 3.0.0 to 3.1.0: it updates those in place, and is not a build
  to give to others.
- `dotnet list Enigma.Tasks.slnx package --outdated` stops at the Android project when it was never restored: the
  packages were listed per project. Those only that project has, `Avalonia.Android` first, follow the Avalonia set.
- Not done here: the Windows MSI, which needs Windows, and starting the desktop application from a real launcher.

## Build/test evidence

- Baseline of the run: see `FEATURE-0230.md`.
- Release configuration, solution: 0 warnings, 0 errors. Tests: 915 (Core 399, Desktop 231, Mobile 285), 914 passed, the
  same 1 skipped. No fix cycle.
- `packaging/linux/publish.sh` succeeds, 64 MB. The desktop assembly says `3.2.0.0`, in the build and in the publish.
- `dotnet publish src/Enigma.Tasks.Android -c Release` succeeds without a warning. `apksigner`: verifies, v2 scheme,
  the certificate of 3.1.0 (`383058ab…6503dcb3`). `aapt2`: versionCode 30200, versionName 3.2.0, the same permissions
  as 3.1.0.
- On the emulator (Pixel 6, Android 16): installed over the 3.1.0 `.apk`, its list is still there, and "sock", typed
  without shift, is added as *Sock*.
- `artifacts/Enigma.Tasks-3.2.0.apk`, which git ignores, is that `.apk`.
