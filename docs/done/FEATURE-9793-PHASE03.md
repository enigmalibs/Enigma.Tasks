# FEATURE-9793-PHASE03 — Phone: choose the language

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

The phone's *Settings* page has a *Language* card: *English*, the default, or *Français*. The choice changes everything
on screen at once and is kept.

## Files touched

- Modified: `src/Enigma.Tasks.Mobile/` — `App.axaml.cs`, `Resources/Strings.cs`,
  `ViewModels/Pages/SettingsPageViewModel.cs`, `Views/Pages/SettingsPage.axaml`; tests — `FrenchRenderTests.cs`,
  `SettingsPageViewModelTests.cs`, `RowAlignmentRenderTests.cs`; `README.md`

## Decisions taken at build time

- Each language is written in itself, "English" and "Français", in both languages: whoever ends up in the wrong one can
  find the way back.
- A change builds the tabs again, with *Settings* still shown. What was open in the other tabs closes, as when the
  database is changed.
- Only the shell on screen listens to the settings: Android can replace it, and the settings would keep the former one
  alive.
- *Cut*, *Copy* and *Paste* over a text box are Avalonia's own texts, read from resources: the application sets them.
- Documentation sweep: the README's *On Android*, and its test count.

## Deviations & follow-ups

- The fit on a 320-wide phone was checked in PHASE02.
- Seen again on the emulator: *Back* while a menu is open leaves the application instead of closing the menu, as noted
  in `FEATURE-8C8D-PHASE02.md`.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 903 (Core 399, Desktop 222, Mobile 282), 902 passed, the same 1 skipped. One
  fix cycle: a test counted three radio buttons on the page, there are five.
- On the emulator (Pixel 6, Android 16, Release build): *Français* changes the page and the tabs at once; the menus, a
  list in edit mode, the popup and *Couper · Copier · Coller* are in French; it is still French after a restart.
