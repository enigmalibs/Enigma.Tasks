# FEATURE-DFE6-PHASE03 — Android head, scripts & docs

**Run:** feature/2026-12-22-android-sqlite-catalogs

## Summary

`Enigma.Tasks.Android` builds the phone application from this repository. It keeps the application id,
so it updates an installed Enigma.MobileTasks in place, and both applications are now version 3.0.0.

## Files touched

- Created: `src/Enigma.Tasks.Android/`, `scripts/publish-android.{sh,ps1,bat}`, `docs/RELEASE-ANDROID.md`
- Modified: `Enigma.Tasks.slnx`, `Directory.{Build,Packages}.props`, `.gitignore`, `README.md`,
  `RELEASENOTES.md`, `docs/RELEASE.md`

## Decisions taken at build time

- One version for both applications: 3.0.0, the first above the desktop's 1.0.0 and the phone's 2.0.0.
- The signing runbook is a file of its own; the steps common to both applications stay in `RELEASE.md`.
- The phone's earlier release notes were not copied; ours point to the other repository.

## Deviations & follow-ups

- README, runbook and release notes were updated as part of the phase, not only swept.
- The signed release (your keystore) was not built, and the Windows scripts were not run.
- A debug-signed install does not accept a release-signed update; see the runbook, step 5.

## Build/test evidence

- 0 warnings; Core 173, Desktop 85, Mobile 165; 0 failed. Baseline: see `FEATURE-2B3B.md`.
- Android Debug and trimmed Release builds: 0 warnings. The Release `.apk`: id
  `io.github.enigmalibs.mobiletasks`, versionCode 30000, `libe_sqlite3.so` for arm64-v8a and x86_64.
- On an Android 16 emulator (x86_64, started read-only), that `.apk` installed over 1.0.0: the list it
  held, plus a catalog and a fold put there as 2.0 wrote them, were imported and the files were left
  unchanged. A list made from the catalog, and a tick, survived killing the application.
