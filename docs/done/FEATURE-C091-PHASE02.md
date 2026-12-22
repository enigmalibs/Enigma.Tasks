# FEATURE-C091-PHASE02 — Secret store, service & connection test

**Run:** feature/2026-12-22-feature-c091

## Summary

Core has a contract for the system's protected storage, a store of encrypted files, a connection test
with a sentence for each way it can fail, and `IRemoteDatabaseService`, which ties the saved settings, the
password and the test together. Both applications register them; nothing is visible yet.

## Files touched

- Created: Core `Security/` (`ISecretStore`, `ISecretProtector`, `FileSecretStore`, `NoSecretStore`,
  `SecretName`, `SecretStoreException`), `Storage/Remote/` (service, tester, their interfaces and
  results); `FileSecretStoreTests.cs`, `PostgresConnectionTesterTests.cs`,
  `RemoteDatabaseServiceTests.cs` and three doubles
- Modified: `Settings/DataLocation.cs`; `ServiceCollectionExtensions.cs` and `CompositionRootTests.cs` of
  both applications; `README.md` (test count)

## Decisions taken at build time

- The session's password is kept with the server it was entered for and compared to it before use, so it
  cannot reach another server even while a save is in progress.
- The name rule is a public `SecretName`, since the desktop's `secret-tool` store needs the same one.
- `ISecretProtector.Protect` may throw `CryptographicException`; `FileSecretStore` turns it into a
  `SecretStoreException`, so a refusing Keystore degrades to "not remembered" like any other failure.
- Saving without typing a password that was not kept earlier says `The password is not kept. It will be
  asked again after a restart.`; the plan gave no sentence for that case.
- A settings file that cannot be written is left to the caller, as the interface documents.

## Deviations & follow-ups

- None.

## Build/test evidence

- 0 warnings; Core 238 (+32), Desktop 104, Mobile 165 = 507; 0 failed. Baseline: see
  `FEATURE-C091-PHASE01.md`.
