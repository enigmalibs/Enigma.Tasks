# FEATURE-618A — Release 3.5.0

**Run:** feature/2026-12-31-latest-packages

## Summary

3.5.0, for the desktop and the phone, is ready to be merged, tagged and published: version, release notes, README, and
an `.apk` whose signature, version and permissions are checked. **The `.apk` was never started**: the user tests it by
hand. It brings every package to its latest version, and desktop dialogs that work from the keyboard.

## Files touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`, `docs/done/FEATURE-7AA2-PHASE02.md`

## Decisions taken at build time

- The `.apk` and the Linux publish were built in a scratch clone. There, the script's `dotnet build-server shutdown` was
  left out: it would have stopped the servers of other builds that were running.
- `FEATURE-7AA2-PHASE02.md` said that the `.apk` holds 32-bit builds. It does not, only arm64 and x86_64: corrected.
- Documentation sweep: the README's *What's new*. The runbooks are unchanged.

## Deviations & follow-ups

- **To do by hand before the tag, on a phone: install 3.5.0 over 3.4.0**, see that the lists are still there, that
  *About* says 3.5.0, then add and tick an item. It is the first run of Avalonia 12.2, the .NET 11 packages and SQLite
  3.55 in the trimmed Android build. The emulator was started, and the machine ran out of memory before 3.5.0 was
  installed on it; the user then asked to leave this check to them.
- **Npgsql 11 was not tried against a real PostgreSQL server**: there is none here (see `FEATURE-7AA2-PHASE02.md`).
- The `.apk` is signed with this machine's debug key, as 3.0.0 to 3.4.0. It is not a build to give to others.
- Not done here: the Windows MSI, which needs Windows, and starting the desktop application from a real launcher.

## Build/test evidence

- Baseline of the run: see `FEATURE-7AA2-PHASE01.md`.
- Release configuration, solution: 0 warnings, 0 errors. Tests: 1180 (Core 589, Desktop 255, Mobile 336), 1179 passed,
  the same 1 skipped. No fix cycle.
- `packaging/linux/publish.sh` succeeds, 56 MB. The desktop assembly says `3.5.0.0`, in the build and in the publish.
- `android-signed-apk.sh --debug-key` succeeds. `apksigner`: verifies, v2 scheme, the certificate of 3.4.0
  (`383058ab…6503dcb3`). `aapt2`: versionCode 30500, versionName 3.5.0, the same permissions as 3.4.0.
- `artifacts/Enigma.Tasks-3.5.0-debug-key.apk`, which git ignores, is that `.apk`.
