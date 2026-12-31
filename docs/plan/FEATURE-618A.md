# FEATURE-618A — Release 3.5.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-618a-release-3-5-0`
**Run:** feature/2026-12-31-latest-packages

## Objective

3.5.0, for the desktop and the phone together, is ready to be merged, tagged and published.

## Context & constraints

- One `<Version>` in `Directory.Build.props` covers both applications; Android's versionCode follows (30500).
- **What is new since 3.4.0**: the packages (FEATURE-7AA2), and what a user can notice of them.
- `docs/RELEASE.md` and `docs/RELEASE-ANDROID.md` are the runbooks. Nothing goes to NuGet.
- Tagging, pushing, merging into `develop` and `main` are the user's.

## Steps

1. `<Version>` 3.5.0; a 3.5.0 section on top of `RELEASENOTES.md`, with every `old → new`; the README's *What's new*.
2. The Release build and suite; the desktop's Linux publish.
3. The `.apk`, built by `packaging/android/android-signed-apk.sh` in a scratch clone, checked with `apksigner` and
   `aapt2`, and put in this repository's `artifacts/`, which git ignores. Trying it over 3.4.0 is left to the user, who
   asked for it during the build.
4. The runbook, printed.

## Acceptance criteria

- Zero warnings and a green suite in Release; the desktop assembly says `3.5.0.0`.
- The `.apk` verifies, says 30500 / 3.5.0, and has the certificate and the permissions of 3.4.0.
- By hand, by the user: it updates 3.4.0 in place and keeps its lists.

## Out of scope

- Merging, tagging, pushing. A release key. The MSI, which needs Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The number | 3.5.0 | The request's x.y+1.z, from 3.4.0 | 3.4.1 |
| The key | This machine's debug key | No release keystore here, and every release so far was signed with it: another key could not update the phone in place | Making a release key, which is the user's to keep |
| Where the `.apk` is built | A scratch clone | The script starts with `git clean -dxf`, which a run may not do to this working tree | Building in place |
