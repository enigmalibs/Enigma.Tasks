# FEATURE-9720-PHASE02 — Desktop: export and import a backup

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The Database card of the desktop's settings has two more buttons: *Export everything…* writes every list and catalog
of the database in use to one file, and *Import a backup…* adds such a file to the database in use.

## Files touched

- Created: Desktop `ViewModels/Pages/BackupViewModel.cs`; tests `BackupViewModelTests.cs`
- Modified: Desktop `IFilePicker.cs`, `FilePicker.cs`, `Strings.cs`, `Messages.cs`, `SettingsPageViewModel.cs`,
  `SettingsPageView.axaml`, `ServiceCollectionExtensions.cs`; the desktop's test project and
  `BreakableListRepository.cs`; `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- While a backup runs, the switch and the connection's form are disabled, and the other way round. An import adds the
  lists one by one to the database in use: changing it half-way would have split them between the two.
- The pending edits are saved after the file is picked, not before as in the plan. The file then also holds a change
  made while the dialog was open, and a dismissed dialog really does nothing.
- After a failed import, the lists are read again only when the database is what failed. A file that is refused adds
  nothing, so the open list stays as it was.
- The outcome and a failed second reading are reported in one message: the info bar shows the last one only.

## Deviations & follow-ups

- Documentation sweep, beyond the plan: the README's introduction to *Where your lists live* told the reader to export
  list by list to move between databases. It now points to the new paragraph.
- The two file dialogs themselves are not covered by a test, like the two that were there before.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 776 (Core 384, Desktop 181, Mobile 211), 775 passed, the same 1 skipped. No
  fix cycle. The two buttons are inside the Database card, in the markup and in a test.
- New tests: an export holds an edit that was still pending; a dismissed dialog; an import adds lists and catalogs,
  to the database in use; a list file and a text file are refused; a server that fails part-way; both commands
  disabled while one runs; the card's two halves exclude each other on screen.
