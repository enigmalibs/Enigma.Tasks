# FEATURE-716A — Release 3.2.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-716a-release-3-2-0`
**Run:** feature/2026-12-25-capital-first-letter

## Objective

3.2.0, for the desktop and the phone together, is ready to be merged, tagged and published.

## Context & constraints

- One `<Version>` in `Directory.Build.props` covers both applications; Android's versionCode follows (30200).
- `docs/RELEASE.md` and `docs/RELEASE-ANDROID.md` are the runbooks. Nothing goes to NuGet.
- Tagging, pushing, merging into `develop` and `main` are the user's.

## Steps

1. `<Version>` 3.2.0; a 3.2.0 section on top of `RELEASENOTES.md`; the README's *What's new*.
2. Look at the outdated packages, and note what is held back.
3. The Release build and suite; the desktop's Linux publish; the Android Release publish, from a clean copy of the
   tracked files.
4. The `.apk`, checked with `apksigner` and `aapt2`, tried on the emulator over 3.1.0, and copied to
   `artifacts/Enigma.Tasks-3.2.0.apk`, which git ignores.
5. The runbook, printed.

## Acceptance criteria

- Zero warnings and a green suite in Release; the desktop assembly says `3.2.0.0`.
- The `.apk` verifies, says 30200 / 3.2.0, has the certificate of 3.1.0, updates 3.1.0 in place and keeps its lists.

## Out of scope

- Merging, tagging, pushing. A release key. The MSI, which needs Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The number | 3.2.0 | The request's x.y+1.z, from 3.1.0 | 3.1.1 |
| Packages | Not updated | Avalonia's set moves as one, and belongs in a release of its own | Updating them in the last commit of a release |
| The `.apk` | Built here, signed with this machine's debug key | As 3.0.0 to 3.1.0, so it updates the phone in place | Leaving it to the runbook |
