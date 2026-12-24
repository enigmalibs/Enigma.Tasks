# BUG-46AE — Backup sources missing from git

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

`src/Enigma.Tasks.Core/Backup/` was hidden by the `Backup*/` rule of the Visual Studio `.gitignore`: its five
files were on this disk and in no commit. They are in the repository now, and the rule has an exception for them.

## Files touched

- Created (in git; the files are unchanged): `src/Enigma.Tasks.Core/Backup/` — `BackupContent.cs`, `BackupFile.cs`,
  `BackupService.cs`, `BackupSummary.cs`, `IBackupService.cs`
- Modified: `.gitignore`

## Decisions taken at build time

- No test: what git tracks is not something the suite can see from a copy that has the files. Building a clean export
  is the check, and FEATURE-2274 builds the release from a clone.

## Deviations & follow-ups

- The clean copy was an export of the index (`git checkout-index`), the same files as a clone of the commit.
- Every commit from `d58491c` (FEATURE-9720-PHASE01) to `e62c282` still does not build from a clone.
- Documentation sweep: nothing stale.

## Build/test evidence

- **Baseline of the run** (`3ec1aff`): 0 warnings, 0 errors. 829 tests (Core 387, Desktop 203, Mobile 239), 828 passed,
  1 skipped (`DpapiSecretProtectorTests`, Windows only).
- The bug: an export of `develop` does not build — `CS0234`, no `Backup` in `Enigma.Tasks.Core`.
- The fix: the same export with this change builds with 0 warnings, and 828 of its 829 tests pass, the same 1 skipped.
- `git ls-files -o -i --exclude-standard` lists nothing outside `bin/` and `obj/`. `sha256sum` finds the five files as
  they were.
