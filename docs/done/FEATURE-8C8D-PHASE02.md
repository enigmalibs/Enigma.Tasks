# FEATURE-8C8D-PHASE02 — A button and a popup to add an item

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

On the phone, each category ends with an *Add an item* button instead of a text box. It opens a popup that asks for the
name, with the cursor already in it, and that the keyboard never covers.

## Files touched

- Created: tests — `AddItemRenderTests.cs`
- Deleted: `src/Enigma.Tasks.Mobile/Views/Pages/QuickAddFocus.cs`; tests — `QuickAddFocusRenderTests.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `ViewModels/Pages/CategoryCardViewModel.cs`, `Views/Pages/ChecklistPage.axaml`,
  `ChecklistPage.axaml.cs`, `CatalogPage.axaml`, `CatalogPage.axaml.cs`, `Resources/Strings.cs`, `Themes/Styles.axaml`;
  tests — `ChecklistPageViewModelTests.cs`, `CatalogPageViewModelTests.cs`, `CatalogRenderTests.cs`,
  `ShellRenderTests.cs`; `README.md`

## Decisions taken at build time

- The popup's title names the category, which the popup can hide: *Add an item to Clothes*. The button has the same
  text as its accessible name, since every category has one.
- A list read again while the popup is open does not lose the item: the editor finds the category by its identifier. A
  test says so.
- Documentation sweep: the README's test count. Its *On Android* section does not describe the edit mode.

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 880 (Core 387, Desktop 222, Mobile 271), 879 passed, the same 1 skipped. No
  fix cycle.
- Emulator (API 36, Gboard): a list of 94 items, imported from a file; an item added to its last category, its name
  visible while typed, with Enter and with the keyboard's ✓.
