# FEATURE-1C78 — Release 3.4.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-1c78-release-3-4-0`
**Run:** feature/2026-12-29-android-packaging

## Objective

3.4.0, for the desktop and the phone together, is ready to be merged, tagged and published.

## Context & constraints

- One `<Version>` in `Directory.Build.props` covers both applications; Android's versionCode follows (30400).
- **What is new since 3.3.0**: the offline mode (FEATURE-8F13), the fixes of the solution review (CODE-REVIEW-D60E), and
  the Android packaging folder (FEATURE-BF89).
- `docs/RELEASE.md` and `docs/RELEASE-ANDROID.md` are the runbooks. Nothing goes to NuGet.
- Tagging, pushing, merging into `develop` and `main` are the user's.

## Steps

1. `<Version>` 3.4.0; a 3.4.0 section on top of `RELEASENOTES.md`; the README's *What's new*.
2. Look at the outdated packages, and note what is held back.
3. The Release build and suite; the desktop's Linux publish.
4. The `.apk`, built by `packaging/android/android-signed-apk.sh` in a scratch clone, checked with `apksigner` and
   `aapt2`, tried on the emulator over 3.3.0, and put in this repository's `artifacts/`, which git ignores.
5. The runbook, printed.

## Acceptance criteria

- Zero warnings and a green suite in Release; the desktop assembly says `3.4.0.0`.
- The `.apk` verifies, says 30400 / 3.4.0, has the certificate of 3.3.0, updates 3.3.0 in place and keeps its lists.

## Out of scope

- Merging, tagging, pushing. A release key. The MSI, which needs Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The number | 3.4.0 | The request's x.y+1.z, from 3.3.0 | 3.3.1 |
| Packages | Not updated | Avalonia's set moves as one, and belongs in a release of its own | Updating them in the last commit of a release |
| The key | This machine's debug key | No release keystore here, and 3.0.0 to 3.3.0 were signed with it: another key could not update the phone in place | Making a release key, which is the user's to keep |
| Where the `.apk` is built | A scratch clone | The script starts with `git clean -dxf`, which a run may not do to this working tree | Building in place |
