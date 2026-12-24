# FEATURE-2274 — Release 3.0.0

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

3.0.0 is ready to be merged and tagged: the release notes and the README no longer call it unreleased, and name the
icon, the Windows installer and the publish scripts. The runbook knows `develop`, the remote and the tags.

## Files touched

- Modified: `RELEASENOTES.md`, `README.md`, `docs/RELEASE.md`

## Decisions taken at build time

- **No package was updated.** What is newer is the next major of .NET's packages and of `Npgsql` (11.0), the Avalonia
  set (12.2.2, with `Enigma.Avalonia.Desktop` 1.3.0), which moves as one, and `xunit.v3` 4.0.4, which only the tests
  use. None belongs in the last commit of a release.
- The `.apk` for the phone is built after this commit is merged, because the build writes the commit into it. It is
  published by hand, as `docs/RELEASE-ANDROID.md` describes, in a fresh clone, rather than by
  `publish-android.sh --debug-key`: that script also stops every .NET build server of the machine, and a fresh clone has
  nothing to clean.
- Documentation sweep: the runbook said to merge into `main` directly, and that there was no remote.

## Deviations & follow-ups

- The script, above.
- **The `.apk` is signed with this machine's debug key**, as every build found here. Back up
  `~/.local/share/Xamarin/Mono for Android/debug.keystore`: without it, no build can update the application on the
  phone. Moving to a release key (`docs/RELEASE-ANDROID.md`, step 1) means exporting, uninstalling and importing, once.
- To do by hand: merge, tag, push (`docs/RELEASE.md`, steps 2 and 3), and the MSI on Windows.

## Build/test evidence

- Baseline of the run: see `BUG-46AE.md`.
- Release configuration, in a clean copy of what git tracks: 0 warnings, 0 errors. Tests: 848 (Core 387, Desktop 222,
  Mobile 239), 847 passed, the same 1 skipped. No fix cycle.
- `Enigma.Tasks.Desktop.dll` says `3.0.0.0`.
- `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors. `apksigner`: verifies (v2 and v3), the
  certificate `383058ab…6503dcb3`. `aapt2`: versionCode 30000, versionName 3.0.0, "Enigma tasks".
- Emulator (API 36): that `.apk` updates the one built before this run in place, and starts.
