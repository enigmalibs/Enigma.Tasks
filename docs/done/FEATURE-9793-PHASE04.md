# FEATURE-9793-PHASE04 — Desktop texts in French

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

Every text of the desktop application exists in English and in French, side by side in `Strings` and `Messages`. With
the language set before the start, every page, menu, dialog and message is in French. Choosing it is the next phase.

## Files touched

- Created: tests — `Enigma.Tasks.Desktop.UnitTests/FrenchRenderTests.cs`
- Modified: `src/Enigma.Tasks.Desktop/` — `Resources/Strings.cs`, `Resources/Messages.cs`, `App.axaml.cs`,
  `Services/FilePicker.cs`, `Services/Secrets/SecretToolSecretStore.cs`, `ViewModels/Pages/SettingsPageViewModel.cs`,
  `Views/Pages/SettingsPageView.axaml`; tests — `Shared/BilingualTexts.cs`, `DatabaseViewModelTests.cs`,
  `Infrastructure/HeadlessAvaloniaFixture.cs`, the project; `README.md`

## Decisions taken at build time

- The French is the desktop's own from before FEATURE-D52B wherever the sentence still exists.
- The Linux keyring's messages, written beside the code that runs `secret-tool`, are among the texts now: they end up in
  the sentence that says that a password was not saved.
- `App.RegisterHosts` is internal instead of private: the tests show the real dialogs.
- The pages are checked in the smallest window the application allows, 640 by 480. One French title did not fit and is
  shorter: "Liste depuis un catalogue".
- Documentation sweep: the README's test count.

## Deviations & follow-ups

- `StringFormat` with the owner's name stays in the pick page: it reads its text from `Strings`, which is enough.
- "1 lists were added" cannot be said any more: the message follows a plural.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 909 (Core 399, Desktop 228, Mobile 282), 908 passed, the same 1 skipped. No
  fix cycle.
