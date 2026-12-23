# FEATURE-3FE9-PHASE03 — Desktop: one Database section

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The desktop's settings have one *Database* card with a switch between the file on this computer and the remote
database. The switch takes effect at once: what was typed is saved where it was typed, then the other database's lists
are read.

## Files touched

- Created: Desktop `Services/IDatabaseSwitcher.cs`, `Services/DatabaseSwitcher.cs`; tests `DatabaseSwitcherTests.cs`,
  Core `Infrastructure/BreakableListRepository.cs`
- Renamed: `RemoteDatabaseViewModel` → `DatabaseViewModel`, with its tests
- Deleted: Desktop `Services/ISystemInterop.cs`, `Services/SystemInterop.cs`
- Modified: Desktop `ActiveListService` and its interface, `Strings.cs`, `SettingsPageViewModel.cs`,
  `SettingsPageView.axaml`, `ServiceCollectionExtensions.cs`; the desktop test project and `SqliteDatabaseTests`;
  `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- The lists are emptied *before* the pending changes are written and the setting is changed, not after. Reading a slow
  server takes seconds: a list still on screen could be changed meanwhile, and the change sent to the wrong database.
- `Clear()` instead of the plan's `ClearAsync`: it does not forget which list was open, so there is nothing to wait
  for. After a server that failed, going back to the local file opens the same list again.
- The lists are read with `RefreshAsync`, which reads again when something changed meanwhile, and `Clear` counts as a
  change. A refresh that was running during a switch cannot bring the other database's lists back.
- When the settings file cannot be written, the switch still happens, for this session, and the message says why.
- *Save* gives one report, with what is wrong with the server at the end: the info bar shows only the last one.

## Deviations & follow-ups

- The acceptance `grep` still finds `"Your lists"` once, in the phone's strings. PHASE05 removes it.
- While a slow server is read, the only sign is the disabled switch.
- Not tried against a real PostgreSQL server, which this machine does not have: see `FEATURE-02E1-PHASE04.md`.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 722 (Core 356, Desktop 172, Mobile 194), 721 passed, the same 1 skipped. No
  fix cycle. The Settings page has one card between *Theme* and *Format*.
- New tests: the six cases of the switcher, a slow server and a running refresh included; the switch without a
  connection, with a server that fails, after a restart; saving and removing while the remote database is in use; on
  screen, the file or the form; reading the lists creates the local folder and file.
