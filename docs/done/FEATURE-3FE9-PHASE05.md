# FEATURE-3FE9-PHASE05 — Phone: one Database section

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The phone's settings have one *Database* section with the desktop's switch: the lists are on the phone, or in the
remote database. The connection's form stays on its own page, reached from there while the switch is on.

## Files touched

- Created: Mobile `Services/IDatabaseSwitcher.cs`, `Services/DatabaseSwitcher.cs`; tests `DatabaseSwitcherTests.cs`,
  `Infrastructure/RecordingNotifications.cs`
- Modified: Mobile `ActiveListService` and its interface, `Strings.cs`, `SettingsPageViewModel.cs`,
  `RemoteDatabasePageViewModel.cs`, `SettingsPage.axaml`, `ServiceCollectionExtensions.cs`; the phone's test project;
  `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- The same as PHASE03: the lists are emptied before anything is written or changed, and a read that was running does not
  bring them back.
- After *Save*, the page still closes when the server could not be read. One notification says both things, and
  *Set up* is on the page that comes back.
- The tests' application gets the stand-in for the server by default, so no test can reach a network by accident. The
  test of the real registration takes it out again.

## Deviations & follow-ups

- The switcher is the same class in both applications, as planned: only the services under it differ. Moving it to
  Core would need Core to know those services.
- **To try on a phone**, with a real server: turning the switch on, *Set up*, and coming back from another application.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 739 (Core 356, Desktop 172, Mobile 211), 738 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors.
  `grep -rn "StorageSummary\|StorageSection" src tests` finds nothing in the sources.
- One fix cycle: a test of the production registration got the new stand-in instead.
- New tests: the switcher's six cases; the switch without a connection, with a server that fails, while a server is
  read, after a restart; saving and removing while the remote database is in use; the Settings page in both themes with
  the switch off and on.
