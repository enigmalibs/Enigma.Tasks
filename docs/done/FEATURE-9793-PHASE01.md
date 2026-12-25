# FEATURE-9793-PHASE01 — Language setting and Core texts

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

The library can speak English or French. The settings hold the language, English until it is chosen, and every sentence
of the library a user can read is in one file, in both languages. Nothing sets the language yet: each application does,
in its own phases.

## Files touched

- Created: `src/Enigma.Tasks.Core/` — `Localization/AppLanguage.cs`, `Localization/Localizer.cs`,
  `Resources/CoreText.cs`; tests — `Shared/BilingualTexts.cs`, `Enigma.Tasks.Core.UnitTests/LocalizationTests.cs`,
  `Infrastructure/LanguageCollection.cs`
- Modified: `src/Enigma.Tasks.Core/` — `Settings/AppSettings.cs`, `SettingsService.cs`, `Model/ListSchema.cs`,
  `Serialization/ListValidator.cs`, `ListJsonSerializer.cs`, `MarkdownListSerializer.cs`, `Workspace/ListFileName.cs`,
  `WorkspaceStore.cs`, `WorkspaceInitializer.cs`, `Storage/Profiles.cs`, `Storage/Sqlite/SqliteDatabase.cs`,
  `Storage/Remote/PostgresConnectionString.cs`, `PostgresConnectionTester.cs`, `PostgresDatabase.cs`,
  `RemoteDatabaseService.cs`, `Backup/BackupFile.cs`, `BackupService.cs`; `CatalogOperationsTests.cs`, the Core tests'
  project; `README.md`

## Decisions taken at build time

- The spaces French does not let a line break at are put in by `Localizer`, for every text, instead of being written
  in each one: they cannot be seen in the source, and one would end up missing.
- `tests/Shared/BilingualTexts.cs` checks a class of texts, for the library now and for both applications later: no
  constant, nothing empty or identical, the same values in both languages, French signs.
- The library's French is what it said before FEATURE-D52B wherever the sentence still exists.
- Documentation sweep: the README's test count; the comments that said the default names are in English.

## Deviations & follow-ups

- A preferences file that cannot be read is reported in English: the language is in that file.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 892 (Core 399, Desktop 222, Mobile 271), 891 passed, the same 1 skipped. No
  fix cycle.
- The check of the texts was tried on two texts broken on purpose, a value left out and one not translated: it named
  both.
