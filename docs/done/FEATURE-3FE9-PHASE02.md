# FEATURE-3FE9-PHASE02 — Desktop: connection string form

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The desktop's *Remote database* card asks for three things: a name, one connection string with `%password%`, and the
password. A pasted address, or a string that holds a real password, is rewritten at once and the password moves to its
own masked box.

## Files touched

- Created: `tests/Enigma.Tasks.Desktop.UnitTests/SettingsPageViewTests.cs`
- Modified: Core `Storage/Remote/PostgresConnectionString.cs`; Desktop `Resources/Strings.cs`,
  `ViewModels/Pages/RemoteDatabaseViewModel.cs`, `Views/Pages/SettingsPageView.axaml`; tests
  `PostgresConnectionStringTests`, `RemoteDatabaseViewModelTests`, `ShellRenderTests`; `README.md`

## Decisions taken at build time

- What counts as a paste is decided in Core (`PostgresConnectionString.TryReadPaste`), since the phone needs the same
  rule in PHASE04.
- A string with a parameter that will not be saved (`SSL Password`) is rewritten too, not only one with a password or
  an address: that parameter is a secret as well.
- *Save* repeats the warning about a server whose identity is not checked. A string typed by hand never went through
  the paste, and would otherwise be saved without a word.
- The binding shows the rewritten text by itself, so the plan's fallback (`Dispatcher.UIThread.Post`) was not needed.
  A test also undoes the paste: the password does not come back.

## Deviations & follow-ups

- A misspelled parameter (`Timeut=15`) or `Port=0` makes the whole string "not a connection string this application
  understands". The old form had a box per field, and named the culprit. Worth a more precise sentence later.
- The card's description still says the lists stay in the local database; PHASE03 replaces it.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 710 (Core 355, Desktop 161, Mobile 194), 709 passed, the same 1 skipped.
  `grep -rn "FillCommand\|RemoteFill" src/Enigma.Tasks.Desktop` finds nothing in the sources.
- One fix cycle: a new test used port 0, which Npgsql refuses before the application's own check; it uses 70000 now.
- New tests: pasting an address, or a real password over its placeholder; a string typed one character at a time is
  left alone, and its password still does not reach `settings.json`; the name is required; leaving the page shows the
  saved connection again; on screen, three named boxes with only the password masked.
