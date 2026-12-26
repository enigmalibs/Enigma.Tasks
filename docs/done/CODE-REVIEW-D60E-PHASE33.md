# CODE-REVIEW-D60E-PHASE33 — [Low] Smaller files

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The two files of more than 600 lines are split by subject, and the two files that declared three types declare one. No
behaviour changes. Fixes STYLE-02.

## Files touched

- Created: `SqlListRepository.Content.cs`, `.Sharing.cs` and `.Statements.cs` under
  `src/Enigma.Tasks.Core/Storage/Sql`; `ListOperations.Categories.cs` and `.Items.cs` under
  `src/Enigma.Tasks.Core/Operations`; `CategoryRemoval.cs` and `ItemRemoval.cs` under
  `src/Enigma.Tasks.Core/Model`; `ThemeOption.cs` and `LanguageOption.cs` under
  `src/Enigma.Tasks.Desktop/ViewModels/Pages`
- Modified: `SqlListRepository.cs`, `ListOperations.cs`, `ListRemoval.cs`, `SettingsPageViewModel.cs`, beside them

## Decisions taken at build time

- Partial classes, as planned: both are one subject for their callers, and only their length was the finding.
- The parts are told apart by what they are about, a file each; the largest now has 293 lines.

## Deviations & follow-ups

- Other files are longer than 400 lines: the text tables, which the review does not count, and a few the review did
  not name (`ReorderArea.cs`, `PostgresConnectionString.cs`, both `ListActions.cs`). They are left as they are.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 486, Desktop 238 (1 skipped: Windows only), Mobile 327 = 1051; 0 failed.
- No fix cycle.
- The members were moved by a script and compared with the files before: apart from the declarations of the classes,
  no line of code or documentation differs.
