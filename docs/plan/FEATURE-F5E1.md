# FEATURE-F5E1 — Release 3.6.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-f5e1-release-3-6-0`
**Run:** feature/2027-01-01-desktop-navigation

## Objective

3.6.0, for the desktop and the phone together, is ready to be merged, tagged and published.

## Context & constraints

- **Both applications already have the same number**, 3.5.0: one `<Version>` in `Directory.Build.props` covers them, and
  Android's versionCode follows (30600). There is nothing to bring into line, now or later.
- What is new since 3.5.0: FEATURE-107C and FEATURE-0F52, on the desktop. The phone does the same as before.
- `docs/RELEASE.md` and `docs/RELEASE-ANDROID.md` are the runbooks. Nothing goes to NuGet.
- Tagging, pushing, merging into `develop` and `main` are the user's.

## Steps

1. `<Version>` 3.6.0; a 3.6.0 section on top of `RELEASENOTES.md`; the README's *What's new* and its count of tests.
2. The Release build and suite; the desktop's Linux publish.
3. The `.apk`, built by `packaging/android/android-signed-apk.sh` in a scratch clone, checked with `apksigner` and
   `aapt2`, and put in this repository's `artifacts/`, which git ignores.
4. The runbook, printed.

## Acceptance criteria

- Zero warnings and a green suite in Release; the desktop assembly says `3.6.0.0`.
- The `.apk` verifies, says 30600 / 3.6.0, and has the certificate and the permissions of 3.5.0.

## Out of scope

- Merging, tagging, pushing. A release key. The MSI, which needs Windows. New package versions: 3.5.0, of yesterday,
  brought them all up to date.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The number | 3.6.0, for both | The request's x.y+1.z, from 3.5.0 | — |
| The key | This machine's debug key | No release keystore here, and every release so far was signed with it: another key could not update the phone in place | Making a release key, which is the user's to keep |
| Where the `.apk` is built | A scratch clone | The script starts with `git clean -dxf`, which a run may not do to this working tree | Building in place |
