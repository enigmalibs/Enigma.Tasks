# FEATURE-BF89 — Android packaging folder

**Run:** feature/2026-12-29-android-packaging

## Summary

`packaging/android/android-signed-apk.sh` builds the signed `.apk` and leaves it in `artifacts/`, as `buildmsi.ps1` does
with the MSI. It was `scripts/publish-android.sh`, which left it deep in `src/`, from where every release copied it by
hand. Each platform now has its folder under `packaging/`, and `scripts/` is gone.

## Files touched

- Moved: `scripts/publish-android.{sh,ps1,bat}` to `packaging/android/android-signed-apk.{sh,ps1,bat}`
- Created: tests — `tests/Enigma.Tasks.Desktop.UnitTests/AndroidPackagingTests.cs`
- Modified: `packaging/windows/buildmsi.ps1` (a comment), `README.md`, `docs/RELEASE-ANDROID.md`, `docs/RELEASE.md`

## Decisions taken at build time

- An `.apk` of the same version is deleted before the build, not after: when the build fails, none is left that would
  pass for the new one.
- The tests read the scripts, as `WindowsInstallerIdentityTests` does, and are beside it: they pin what the twins must
  share.
- Documentation sweep: the README's *Building it* and its map of the repository, the two runbooks. The Android runbook
  now says to keep a released `.apk` elsewhere than in `artifacts/` too.

## Deviations & follow-ups

- `buildmsi.ps1` still empties `artifacts\`, as in every sibling application. `docs/RELEASE.md` says to build the MSI
  before the `.apk` on a machine that builds both.
- The `.bat` was not run: there is no Windows here. It only passes its arguments to the `.ps1`, as before.
- Enigma.HardCopy has its Android scripts in `scripts/` as well.

## Build/test evidence

- **Baseline of the run** (`39f1672`): 0 warnings, 0 errors. 1172 tests (Core 588, Desktop 248, Mobile 336), 1171 passed,
  1 skipped (Windows only).
- After: 0 warnings, 0 errors. 1176 tests (Core 588, Desktop 252, Mobile 336), 1175 passed, the same 1 skipped. No fix
  cycle.
- Real builds in scratch clones, started from another directory, the `.sh` with bash and the `.ps1` with PowerShell 7.6 on
  Linux. `dotnet build-server shutdown` was skipped, not to stop the servers of other builds.
  - With a throwaway keystore: `artifacts/Enigma.Tasks-3.3.0.apk`, which `apksigner` verifies with that keystore's
    certificate. The password is in neither log.
  - With `--debug-key` and `-DebugKey`: `artifacts/Enigma.Tasks-3.3.0-debug-key.apk`, with the certificate of the 3.3.0 that
    was handed out (`383058ab…6503dcb3`). The `.apk` signed with the keystore is still beside it.
  - What was in `artifacts/` stays, but for the stale `.apk` of the same version. A keystore stays; what was in `bin/`
    goes.
  - Without a keystore, without a password, with an untracked file, or with a version that is not `X.Y.Z`: exit code 1 and
    the reason, and no file was changed.
