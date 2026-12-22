# CODE-REVIEW-875C-PHASE08 — [Low] Keep secrets out of phone backups

**Run:** review/2026-12-22-code-review-875c

## Summary

Android's backup to the cloud and its transfer to a new phone leave the encrypted password out, and still carry
the lists and the settings. Closes SEC-08.

## Files touched

- Created: `src/Enigma.Tasks.Android/Resources/xml/backup_rules.xml`, `data_extraction_rules.xml`
- Modified: `Properties/AndroidManifest.xml`, `AndroidKeystoreProtector.cs` (its remark on backups);
  `README.md` (*On the phone*: the password is left out of backups)

## Decisions taken at build time

- The two files say the same thing twice because Android 11 and earlier read only the first, and Android 12 and
  later only the second. Each refers to the other.

## Deviations & follow-ups

- Not run: a backup on Android 11 or earlier. Only an API 36 image is installed here, so `backup_rules.xml` is
  checked in the built manifest and by reading only.
- Follow-up, not new: `settings.json` travels with its `passwordSaved` flag, so a restored phone says that the
  password is kept until the first use, which asks for it again.

## Build/test evidence

- `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings; `aapt2 dump xmltree` shows
  `fullBackupContent` and `dataExtractionRules` pointing at the two files, both in the `.apk`.
- Solution: 0 warnings; Core 289, Desktop 142 (1 skipped: Windows only), Mobile 184 = 615; 0 failed. No fix
  cycle needed; no unit test covers these files. Baseline: see `CODE-REVIEW-875C-PHASE01.md`.
- On an emulator (API 36, started read-only) with Android's local backup transport, as a cloud backup and as a
  device transfer: with the previous build the archive holds
  `f/Enigma.MobileTasks/secrets/remote-database-password.bin`; with this one it does not. After uninstalling and
  installing again, the list, `tasks.db` and `settings.json` are back, there is no `secrets` folder, and *Test
  connection* answers "The saved password could not be read back. Enter it again."
