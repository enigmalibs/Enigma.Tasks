# FEATURE-02E1-PHASE06 — Refresh from the database

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The lists can be read again on demand: `F5` and a button on the desktop, a button on the phone. The phone also reads
them again when it comes back to the foreground while the remote database is in use.

## Files touched

- Core: `Workspace/WorkspaceEntry.cs`
- Both applications: `Resources/Strings.cs`, `Services/` (`ActiveListService`, `IActiveListService`, `ListActions`,
  `IListActions`, `ActiveListServiceExtensions`), `ViewModels/Pages/ListsPageViewModel.cs`
- Desktop: `ViewModels/MainWindowViewModel.cs`, `Views/MainWindow.axaml`, `Views/Pages/ListsPageView.axaml`
- Mobile: `App.axaml.cs`, `ViewModels/ShellViewModel.cs`, `Views/Pages/ListsPage.axaml`
- Tests: `WorkspaceStoreTests`; Desktop `ActiveListServiceTests`, `IconScaleTests`, `ListsPageViewModelTests`,
  `MainWindowViewModelTests`, `TempApp`; Mobile `ActiveListServiceTests`, `CatalogRenderTests`, `ShellViewModelTests`
- Docs: `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- A read that the user's own change overtakes is done again. On a slow server, a tick made just after returning to the
  phone would otherwise vanish from the screen, and the next one be refused as "changed by someone else".
- A list that nobody changed keeps its entry (`WorkspaceEntry.TryRefreshFrom`), so its page is not rebuilt: edit mode,
  the text being typed and an open dialog survive a refresh.
- `RefreshAsync` keeps the desktop's open catalog open. `ReloadAsync`, used at start, still opens on the cards. The
  refused save of PHASE05 now uses `RefreshAsync`, which closes the follow-up noted there.
- The desktop's button skips the catalogs when the lists could not be read, so one failure is reported once.

## Deviations & follow-ups

- The foreground refresh is wired to Avalonia's `Activated` event, which no test raises. **To try on a phone** once the
  remote database can be chosen.
- A rename still being written while a refresh reads can make that list's next change be refused once, wrongly; the lists
  are then read again.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 679 (Core 333, Desktop 152, Mobile 194), 678 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`, a full rebuild: 0 warnings, 0 errors; only a test file changed
  after it.
- Three fix cycles, all for one expectation: `IconScaleTests` lists the icons of each page, and the Lists page has a new
  one. The first two attempts at editing that line changed nothing; the third did.
- New tests: a waiting change is stored before the read; one made during the read is kept; what somebody else added
  appears; a failed read says so once and leaves the lists; nothing happens on the phone before the first read.
