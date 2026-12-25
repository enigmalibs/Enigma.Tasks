# FEATURE-9793-PHASE05 — Desktop: choose the language

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

The desktop's *Settings* page has a *Language* card: *English*, the default, or *Français*. The choice changes the rail,
the window's title and the page at once, and is kept.

## Files touched

- Created: `src/Enigma.Tasks.Desktop/Resources/ThemeTexts.cs`
- Modified: `src/Enigma.Tasks.Desktop/` — `App.axaml.cs`, `Navigation/IShellNavigation.cs`,
  `Navigation/ShellNavigation.cs`, `Resources/Strings.cs`, `ViewModels/MainWindowViewModel.cs`,
  `ViewModels/Pages/SettingsPageViewModel.cs`, `Views/Pages/SettingsPageView.axaml`; tests — `FrenchRenderTests.cs`,
  `SettingsPageViewModelTests.cs`, `Infrastructure/UiServiceDoubles.cs`; `README.md`

## Decisions taken at build time

- A list rather than radio buttons, like the *Theme* card above it. Each language is written in itself, as on the phone.
- A change builds the page on screen again, through the same navigation as a click on the rail. A password typed and not
  saved yet is forgotten, as whenever the settings page is left.
- Avalonia's theme has texts of its own: over a text box, over a scroll bar, and in the file dialogs it draws where the
  system has none. They are replaced in French and left alone in English. A test fails if one of their keys disappears.
- Documentation sweep: the README's *Using it on the desktop*, and its test count.

## Deviations & follow-ups

- The settings are read before the language is known: what is wrong with an unreadable settings file is said in English.
- The system's own file dialogs follow the system's language, not this setting.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 912 (Core 399, Desktop 231, Mobile 282), 911 passed, the same 1 skipped. No
  fix cycle.
- Pictures of the headless window at 640 by 480, looked at in French: the settings with either database, and the lists.
  The application was not started on a real desktop.
