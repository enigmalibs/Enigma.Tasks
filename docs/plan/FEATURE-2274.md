# FEATURE-2274 — Release 3.0.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-2274-release-3-0-0`
**Run:** bugfix/2026-12-24-icons-packaging-release

## Objective

The repository is ready to be merged and tagged as 3.0.0, and its signed `.apk` is there to be copied to the
phone.

## Context & constraints

- `<Version>` has said 3.0.0 since FEATURE-DFE6, and the notes and the README say "(unreleased)". `main` is at
  1.0.0; there is no tag. The phone application's last release is 2.0.0, from its former repository.
- `docs/RELEASE.md` says that there is no remote and no tag yet: `origin` exists now.
- **Signing.** There is no release keystore on this machine (`~/keystores` does not exist). The `.apk` built
  here on 2026-12-24 and the phone application's 1.2.0 are signed with this machine's SDK debug key
  (SHA-256 `383058ab…6503dcb3`).
- The run neither tags nor pushes: those are the user's.

## Steps

1. `RELEASENOTES.md`: 3.0.0 loses "(unreleased)" and gains the icon, the publish scripts and the MSI.
2. `README.md`: the *what's new* callout loses "(unreleased)".
3. `docs/RELEASE.md`: the remote, the tags, and pushing.
4. Packages: `dotnet list package --outdated`; the coupled Avalonia set stays as it is.
5. The checks of `docs/RELEASE.md`, step 1, in Release.
6. After the merge into the run branch: build the signed `.apk` in a scratch clone of its tip with
   `scripts/publish-android.sh --debug-key`, check it (`apksigner`, `aapt2`), try it on the emulator over the
   previous one, and copy it to `artifacts/Enigma.Tasks-3.0.0.apk`, which git ignores.

## Acceptance criteria

- No "unreleased" left outside `docs/plan` and `docs/done`; the built assembly says 3.0.0.
- The Release build has zero warnings and the suite passes; the Android project builds with zero warnings.
- The `.apk` verifies, says 30000 / 3.0.0, has the certificate above, and updates the previous one in place.

## Out of scope

- Merging into `develop` and `main`, tagging, pushing.
- Creating a release key.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which major version | 3.0.0 | It is the next major, and was never released: `main` is at 1.0.0 and the notes say "(unreleased)" | 4.0.0, which would skip a version nobody received |
| Which key signs the `.apk` | This machine's debug key | Android only updates an application signed with the same key. The builds found here have that one; another would mean uninstalling, which deletes the lists | Creating a release key: its password and its backup are the user's business, once and for ever |
| Where the `.apk` is built | A scratch clone of the finished run | The script deletes everything git does not track; a clone also proves that the release builds from git alone | Running it here |
| A committed MSI profile | None | `buildmsi.ps1` writes it (FEATURE-B17A) | `msiProfiles/` |
