# FEATURE-1C78 — Release 3.4.0

**Run:** feature/2026-12-29-android-packaging

## Summary

3.4.0, for the desktop and the phone, is ready to be merged, tagged and published: version, release notes, README, and
an `.apk` built by the new `packaging/android/android-signed-apk.sh`, checked and tried over 3.3.0. It brings the offline
mode, the fixes of the solution review, and the Android packaging folder.

## Files touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`

## Decisions taken at build time

- The Android application and the Linux publish were each built from a clean clone, as for 3.3.0.
- Packages held back, as planned: the Avalonia set (12.1.6, 12.2.2 is out), `Enigma.Avalonia.Desktop` (1.0.0, 1.3.0),
  the .NET 11 generation of `Microsoft.Data.Sqlite`, `Microsoft.Extensions.*`, `ProtectedData` and `Npgsql`, and
  `xunit.v3` (4.0.3, 4.0.4).
- Of the 36 phases of the review, the release notes tell what a user can notice, and nothing of the others.
- Documentation sweep: the README's *What's new*. The runbooks are those of FEATURE-BF89.

## Deviations & follow-ups

- **The offline mode was never tried against a real PostgreSQL server**, on the desktop nor on a phone: there is none
  here (see `FEATURE-8F13-PHASE03.md`). Worth doing before the tag: read the lists, cut the network, tick, bring it back.
- The `.apk` is signed with this machine's debug key, as 3.0.0 to 3.3.0, and its name now says so. It updates those in
  place, and is not a build to give to others. An `.apk` signed with a release key will not install over it: *Export
  everything* first, as `docs/RELEASE-ANDROID.md` describes.
- Not done here: the Windows MSI, which needs Windows, and starting the desktop application from a real launcher.

## Build/test evidence

- Baseline of the run: see `FEATURE-BF89.md`.
- Release configuration, solution: 0 warnings, 0 errors. Tests: 1176 (Core 588, Desktop 252, Mobile 336), 1175 passed, the
  same 1 skipped. No fix cycle.
- `packaging/linux/publish.sh` succeeds, 64 MB. The desktop assembly says `3.4.0.0`, in the build and in the publish.
- `android-signed-apk.sh --debug-key` succeeds. `apksigner`: verifies, v2 scheme, the certificate of 3.3.0
  (`383058ab…6503dcb3`). `aapt2`: versionCode 30400, versionName 3.4.0, the same permissions as 3.3.0.
- On the emulator (Pixel 6, Android 16): a list made in 3.3.0 is still there after `adb install -r` of 3.4.0, *About* says
  3.4.0, and nothing was logged.
- `artifacts/Enigma.Tasks-3.4.0-debug-key.apk`, which git ignores, is that `.apk`.
