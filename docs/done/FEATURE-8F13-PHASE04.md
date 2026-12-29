# FEATURE-8F13-PHASE04 — Start from the copy, reconnect

**Run:** feature/2026-12-28-offline-mode

## Summary

Both applications open on the copy, and ask the server while its lists are already on screen. The same goes for a change
of database or of connection. While the server gives no answer, it is asked again every 30 seconds, and the lists are
brought up to date without a gesture.

## Files touched

- Created: `src/Enigma.Tasks.Core/Services/Reconnector.cs`; tests — `ReconnectorTests.cs`, `tests/Shared/Eventually.cs`
- Modified, under `src/Enigma.Tasks.Core`: `Storage/IListRepository.cs`, `Storage/ActiveListRepository.cs`,
  `Storage/Offline/OfflineListRepository.cs`, `Storage/Offline/ServerSync.cs`, `Workspace/IListReader.cs`,
  `Workspace/WorkspaceStore.cs`, `Services/IActiveListService.cs`, `ActiveListService.cs`, `Library.cs`,
  `IDatabaseSwitcher.cs`, `DatabaseSwitcher.cs`, `DependencyInjection/ServiceCollectionExtensions.cs`; line length only —
  `Storage/Remote/PostgresDatabase.cs`
- Modified: `ShellViewModel.cs` and `App.axaml.cs` of the phone, `MainWindowViewModel.cs` of the desktop, `README.md`;
  tests — the three project files, both `TempApp.cs`, `ShellViewModelTests.cs`, `MainWindowViewModelTests.cs`

## Decisions taken at build time

- Nothing runs while the server answers: the reconnection waits for the status to change, then for one timer.
- A failed attempt says nothing. Nobody asked for it, and the offline mode will be on screen.
- Whoever finds the server again sends what waits of the other kind too: the phone's *Refresh* reads the lists only, and
  a catalog made in the shop would have waited for the next complete read.
- On the phone, going to the background stops the attempts, also when that happens during the first read.

## Deviations & follow-ups

- The desktop goes on asking while its window is minimised: one connection attempt every 30 seconds.
- When the lists were copied once and the catalogs never, a change of database shows neither while offline, as before.

## Build/test evidence

- Baseline: see `FEATURE-8F13-PHASE01.md`.
- 0 warnings, 0 errors. 1158 tests (Core 588, Desktop 241, Mobile 329), 1157 passed, 1 skipped (Windows only).
- One fix cycle: a new test took the first page's default value for the page being shown.
- Tests added: 11, on a clock that the test moves. They were run 12 times in a row, all green.
