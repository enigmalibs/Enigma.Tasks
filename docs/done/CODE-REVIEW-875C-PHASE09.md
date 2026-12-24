# CODE-REVIEW-875C-PHASE09 — [Low] Wipe clear-text buffers

**Run:** review/2026-12-22-code-review-875c

## Summary

`FileSecretStore` wipes the arrays that hold a secret in clear, after encrypting and after decoding, whether or
not the operation worked. This covers Windows and Android, which both go through it. Closes SEC-09, the last
finding.

## Files touched

- Modified: `src/Enigma.Tasks.Core/Security/FileSecretStore.cs`, `ISecretProtector.cs` (its contract);
  `FileSecretStoreTests.cs`, `Infrastructure/ReversingProtector.cs`

## Decisions taken at build time

- `ISecretProtector` now says that each method returns a new array and keeps none. One that returned the array
  it was given would have its encrypted blob wiped as well. Both real protectors already comply.

## Deviations & follow-ups

- The password's .NET strings, and since PHASE01 the JSON text around it, cannot be wiped: out of the plan's
  scope. On Linux the secret never is a byte array of ours.
- DPAPI was not run: no Windows machine here. Its test is the one skipped.
- The documentation sweep found nothing stale.

## Build/test evidence

- Solution: 0 warnings; Core 292, Desktop 142 (1 skipped: Windows only), Mobile 184 = 618; 0 failed.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings. No fix cycle needed. Baseline: see
  `CODE-REVIEW-875C-PHASE01.md`.
- New tests: the very arrays the protector was given and returned are all zero after a write, after a read, and
  after a write refused by the system or by the disk.
- On an emulator (API 36, started read-only), with the trimmed Release `.apk`: a saved password is encrypted by
  the Keystore, is not in clear in its file, and after a force-stop *Test connection* uses it with an empty box.
