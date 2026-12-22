# FEATURE-C091-PHASE03 — Desktop password stores

**Run:** feature/2026-12-22-feature-c091

## Summary

The desktop keeps a password in the system's protected storage: DPAPI on Windows, the keyring through
`secret-tool` on Linux, nowhere elsewhere (it is then asked for again after a restart).

## Files touched

- Created: Desktop `Services/Secrets/` (`ICommandRunner`, `CommandResult`, `ProcessCommandRunner`,
  `DpapiSecretProtector`, `SecretToolSecretStore`, `DesktopSecretStore`); `SecretToolSecretStoreTests.cs`,
  `ProcessCommandRunnerTests.cs`, `DpapiSecretProtectorTests.cs`
- Modified: `Directory.Packages.props`, `Enigma.Tasks.Desktop.csproj`, the desktop's
  `ServiceCollectionExtensions.cs`; `CompositionRootTests.cs`, `AppServiceDoubles.cs`; `README.md` (test
  count)

## Decisions taken at build time

- The time limit is an internal constructor parameter, so its test takes milliseconds.
- A failure with nothing on standard error reads `secret-tool failed with exit code N.`
- The process runner has tests of its own over `sh`, which the plan did not ask for: input and output,
  a program that ignores its input, cancellation, a missing program. None starts `secret-tool`.

## Deviations & follow-ups

- DPAPI has never run: this machine is Linux, and its test is skipped here. Run the suite once on Windows.
- To check by hand, not run by this unattended build because it writes to the user's own keyring: save a
  password on the Settings page, then `secret-tool lookup service enigma-tasks secret
  remote-database-password` prints it.

## Build/test evidence

- 0 warnings; Core 238, Desktop 120 (+16, 1 skipped: Windows only), Mobile 165 = 523; 0 failed.
  Baseline: see `FEATURE-C091-PHASE01.md`.
