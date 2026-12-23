# FEATURE-9720-PHASE03 — Phone: export and import a backup

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The phone's Database section has a second card with *Export everything* and *Import a backup*. The file is the
desktop's, so a backup made on one is read by the other.

## Files touched

- Created: Mobile `ViewModels/Pages/BackupViewModel.cs`; tests `BackupViewModelTests.cs`
- Modified: Mobile `SettingsPageViewModel.cs`, `SettingsPage.axaml`, `Strings.cs`, `ServiceCollectionExtensions.cs`;
  `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- The backup is built in memory before the picked file is opened. Opening it empties it, and it may be the previous
  backup: with a server that does not answer, that one would have been lost.
- When a file is refused after others were added, the notification says both. The files after it are not read, as
  planned.
- When the first file is refused, nothing was added and the lists are not read again.
- As on the desktop: the switch and *Set up* are disabled while a backup runs, and the other way round; pending edits
  are saved once the file is picked.
- One string more than planned, `BackupExportFailed`: the plan had no words for an export that fails.

## Deviations & follow-ups

- The planned messages have no singular: "1 lists and 0 catalogs exported." The plan accepts it for the phone.
- The system picker opens with the title *Import lists*, which it already had.
- **To try on a phone**: exporting over an existing backup that is longer than the new one. Some document providers
  are known not to shorten a file they overwrite; the single-list export has the same question.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 786 (Core 384, Desktop 181, Mobile 221), 785 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors.
- One fix cycle: a missing `using` in the new test file.
- New tests: the export holds a pending edit; nothing picked; a server that fails leaves the previous backup as it
  was; two files at once; the database in use; a list file is refused; a refusal in the middle; a server that fails
  part-way; the card in both themes, and the two cards exclude each other.
