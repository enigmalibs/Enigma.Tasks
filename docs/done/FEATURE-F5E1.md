# FEATURE-F5E1 — Release 3.6.0

**Run:** feature/2027-01-01-desktop-navigation

## Summary

3.6.0, for the desktop and the phone, is ready to be merged, tagged and published: version, release notes, README, and
an `.apk` whose signature, version and permissions are checked. It brings the desktop's new navigation and its name. Both
applications already had the same number, from the one `<Version>` in `Directory.Build.props`.

## Files touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`

## Decisions taken at build time

- The release notes have a *Changes* section: the application no longer opens the first list by itself, which is neither
  a new feature nor a fix.
- The `.apk` and the Linux publish were built in a scratch clone. There, the script's `dotnet build-server shutdown` was
  left out: it would have stopped the servers of other builds.
- Documentation sweep: the README's *What's new*. The runbooks are unchanged.

## Deviations & follow-ups

- **Neither application was started.** The desktop's windows were built, driven and drawn by the headless tests; there is
  no virtual display here to start the published one on. The `.apk` was not installed on a phone.
- To do by hand before the tag: start the desktop application from the launcher after `packaging/linux/install.sh`, and
  install the `.apk` over 3.5.0. The phone's own code is the same as in 3.5.0.
- Not done here: the Windows MSI. See `FEATURE-0F52.md` for what to look at in the first one.
- The `.apk` is signed with this machine's debug key, as every release so far. It is not a build to give to others.

## Build/test evidence

- The run's baseline is in `docs/done/FEATURE-107C-PHASE01.md`.
- Release configuration, solution: 0 warnings, 0 errors. 1183 tests (Core 589, Desktop 258, Mobile 336), 1182 passed, the
  same 1 skipped. No fix cycle.
- `packaging/linux/publish.sh` succeeds, 56 MB. The desktop assembly says `3.6.0.0`, in the build and in the publish.
- `android-signed-apk.sh --debug-key` succeeds, without a warning. `apksigner`: verifies, v2 scheme, the certificate of
  3.5.0 (`383058ab…6503dcb3`). `aapt2`: versionCode 30600, versionName 3.6.0, the permissions of 3.5.0.
- Since the tag 3.5.0, `src/Enigma.Tasks.Android` and `src/Enigma.Tasks.Mobile` have no change, and
  `src/Enigma.Tasks.Core` two comments.
- `artifacts/Enigma.Tasks-3.6.0-debug-key.apk`, which git ignores, is that `.apk`.
