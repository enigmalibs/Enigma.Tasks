# FEATURE-9793-PHASE02 — Phone texts in French

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

Every text of the phone application exists in English and in French, side by side in `Strings`. With the language set
before the start, every page, menu, question and message is in French. Choosing it is the next phase.

## Files touched

- Created: tests — `Shared/ShownTexts.cs`, `Enigma.Tasks.Mobile.UnitTests/FrenchRenderTests.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `Resources/Strings.cs`; `Services/CatalogActions.cs`, `DialogService.cs`,
  `ListActionWording.cs`, `ListActions.cs`, `ListEditor.cs`, `StorageFilePicker.cs`; `ViewModels/ShellViewModel.cs`,
  `Pages/BackupViewModel.cs`, `CatalogCardViewModel.cs`, `CategoryCardViewModel.cs`, `ListCardViewModel.cs`,
  `PickItemsPageViewModel.cs`, `SettingsPageViewModel.cs`; `src/Enigma.Tasks.Android/AndroidKeystoreProtector.cs`;
  tests — `BackupViewModelTests.cs`, `RemoteDatabasePageViewModelTests.cs`, `Infrastructure/HeadlessAvaloniaFixture.cs`,
  the project; `README.md`

## Decisions taken at build time

- The keystore's messages, written in the Android head, are in `Strings` too: they end up in the sentence that says that
  a password was not saved.
- A message about a list or a catalog alike uses the masculine in French ("« Rome » a été supprimé"): the same sentence
  serves both.
- "1 lists and 0 catalogs exported." is now "1 list and 0 catalogs exported.", since what counts follows a plural.
- When the system's file picker fails, the message no longer names the picker as if it were a file.
- The headless tests run beside no other test: the language is one for the process.
- Documentation sweep: the README's test count.

## Deviations & follow-ups

- That the texts fit a 320-wide phone was planned for PHASE03. It is checked here, on the same screens as the language:
  one French line was too long and is shorter now.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 898 (Core 399, Desktop 222, Mobile 277), 897 passed, the same 1 skipped. Two
  fix cycles: three tests expected the former "1 lists" or "1 catalogs", and one new test changed the database without
  its page.
- The check of the pages was tried with two English texts written into the Lists page: it named both.
- The Android application builds in Release and installs on the emulator.
