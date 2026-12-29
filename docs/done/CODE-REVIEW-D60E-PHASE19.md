# CODE-REVIEW-D60E-PHASE19 — [Medium] No unexplained null-forgiving !

**Run:** review/2026-12-26-solution-review-fixes

## Summary

Twelve of the thirteen `!` of the report are gone, and the last one says why it is safe. Fixes STYLE-01.

## Files touched

- Modified: Core `Operations/ListOperations.cs`, `Serialization/ListJsonSerializer.cs`, `Settings/SettingsService.cs`,
  `Storage/Sql/SqlListRepository.cs`, `Storage/Remote/PostgresConnectionString.cs`, `Resources/CoreText.cs`; desktop
  `Views/MainWindow.axaml.cs`

## Decisions taken at build time

- A person's row that is not there is a `ListStorageException` with a text of its own, in both languages, where it was a
  `NullReferenceException` or an empty name.
- A category or an item without its text after the validation is a bug of ours: `InvalidOperationException`, naming the
  property.
- Settings that read as `null` fall back to the defaults, like every setting the file does not mention.
- The one that stays is in `SettingsService.Read`: the defaults are an object, so their JSON is never null.

## Deviations & follow-ups

- No test for the missing row: every caller has just found or added the person in the same transaction.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 461, Desktop 232 (1 skipped: Windows only), Mobile 318 = 1011; 0 failed. One fix
  cycle: the first build missed a `using`.
- `grep` over `src/`: one `!` left, with its reason on the line above.
