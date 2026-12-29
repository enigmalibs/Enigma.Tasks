# FEATURE-BF89 — Android packaging folder

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-bf89-android-packaging`
**Run:** feature/2026-12-29-android-packaging

## Objective

Each platform has its folder under `packaging/`: `windows`, `linux`, and now `android`. One command there,
`packaging/android/android-signed-apk.sh`, builds the signed `.apk` and leaves it in `artifacts/`.

## Context & constraints

- **Where it was done**: `scripts/publish-android.{sh,ps1,bat}` build and sign the `.apk`, and leave it in
  `src/Enigma.Tasks.Android/bin/Release/net10.0-android/publish/`. Every release since 3.0.0 then copied it by hand to
  `artifacts/Enigma.Tasks-X.Y.Z.apk`.
- **Windows and Linux** already have their folders, with the scripts of every sibling application: `buildmsi.ps1`
  writes `artifacts\Enigma.Tasks.X.Y.Z.msi`, `install.sh` installs for the current user. Nothing of theirs is elsewhere.
- `scripts/` holds only the three Android scripts: it goes away with them.
- The script runs `git clean -dxf`, which deletes `artifacts/` too: harmless while the `.apk` stayed in `bin/`, not any
  more.
- `.ps1` files are ASCII and `.bat` files CRLF, as for `packaging/windows` (see FEATURE-B17A).
- This machine has the Android workload, but neither Windows nor a release keystore: the release-key path is tried with
  a throwaway keystore, and the PowerShell twin with PowerShell on Linux, both outside the repository.

## Steps

1. `git mv` the three scripts to `packaging/android/android-signed-apk.{sh,ps1,bat}`, and correct what they say of
   themselves and their path to the root.
2. The `.sh` and the `.ps1`, alike:
   - refuse a `<Version>` that is not `X.Y.Z`, before anything is deleted;
   - keep `artifacts/` in the clean, and delete from it only the `.apk` they are about to build;
   - copy the signed package to `artifacts/Enigma.Tasks-X.Y.Z.apk`, or `Enigma.Tasks-X.Y.Z-debug-key.apk` with
     `--debug-key` (`-DebugKey`), and name that file at the end.
3. `buildmsi.ps1`: the comment that names the old script.
4. Tests, beside `WindowsInstallerIdentityTests`: what the clean keeps, the name of the `.apk`, ASCII, the batch twin.
5. `README.md`, `docs/RELEASE-ANDROID.md`, `docs/RELEASE.md`: the new command, where the `.apk` is, the end of `scripts/`,
   and that `buildmsi.ps1` empties `artifacts\`.

## Acceptance criteria

- In a scratch clone, the `.sh` run from another directory with a throwaway keystore leaves one `.apk` in `artifacts/`,
  which `apksigner` verifies with that keystore's certificate. With `--debug-key` it leaves the `-debug-key` one.
- A file that was in `artifacts/` before is still there; the `.apk` of the same version is replaced.
- Without a keystore the script stops, and nothing was deleted.
- The `.ps1` does the same.
- No file outside `docs/plan/` and `docs/done/` names `publish-android` or `scripts/`.
- Zero warnings, a green suite, and the README's test count is the number the run prints.

## Out of scope

- The behaviour of `packaging/windows` and `packaging/linux`. A release keystore, which is the user's to create.
- Enigma.HardCopy, whose Android scripts are in `scripts/` as well.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The Windows twins, `.ps1` and `.bat` | Moved and renamed with the `.sh` | The `.apk` can be built on Windows too, and `scripts/` would stay for them alone | Dropping them; leaving them in `scripts/` |
| Copies at the old place that call the new ones | None | Nothing but the documentation names them | Forwarding scripts |
| Name of the `.apk` | `Enigma.Tasks-X.Y.Z.apk` | The name of those already in `artifacts/` | `Enigma.Tasks.X.Y.Z.apk`, as the MSI |
| Name with the debug key | `Enigma.Tasks-X.Y.Z-debug-key.apk` | It is never a release, and must neither pass for one nor overwrite it | One name for both |
| `artifacts/` and the clean | Kept, by both Android scripts | The earlier `.apk` files and the MSI are there; the reason for the clean is `bin/` and `obj/` | Deleting it, as `buildmsi.ps1` does |
| `buildmsi.ps1`, which empties `artifacts\` | Not changed, documented | The same script in every sibling, and the request finds it good | The same exception there |
| Linux | Not changed | It has its folder; what it makes is an installation, not a file to hand out | A package in `artifacts/` |
| Phases | One | Moving the scripts and changing where they write is one review | Two |
