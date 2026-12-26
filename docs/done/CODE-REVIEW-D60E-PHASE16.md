# CODE-REVIEW-D60E-PHASE16 — [Medium] Fewer services per constructor

**Run:** review/2026-12-26-solution-review-fixes

## Summary

No constructor takes more than four services any more; `ListCatalogActions` and the two shells took six and seven.
What always went together is now one thing: a kind's entries, actions and editor (`ListTools`, `CatalogTools`), the lists
and the catalogs (`Library`), and the changes of the remote connection (`ConnectionEditor`). Closes SOLID-03.

## Files touched

- Created: Core `Services/Library.cs`, `Services/ConnectionEditor.cs`; both applications `Services/ListTools.cs`,
  `Services/CatalogTools.cs`; desktop `Services/IListCatalogActions.cs`, `Services/ListCatalogActions.cs`; phone
  `ViewModels/Pages/DatabaseViewModel.cs`; Core tests `ConnectionEditorTests.cs`
- Modified: Core `DatabaseSwitcher.cs`, `RemoteSaveResult.cs`, `WorkspaceInitializer.cs` (a remark); in both applications
  the pick session, the catalog actions, the shell's and the pages' ViewModels and the registrations; phone
  `Views/Pages/SettingsPage.axaml`; the tests that build those classes

## Decisions taken at build time

- The logger and `BackgroundTasks` are not counted: any class may need them, and they do not say what a class is about.
  `DataLocation` is a value. The report counted neither, as they came after it.
- `CatalogTools` derives from `ListTools` and asks for the catalogs' three services, so the lists' actions cannot be
  given to a catalogs page.
- `IPickSession.ConfirmAsync` puts the picked items where the session was started for. The pick pages only say which.
- `ConnectionEditor` holds what both applications wrote out: save what was typed, change the connection, read again.
- The phone's Settings page is split as the desktop's was: a database card and a backup card.

## Deviations & follow-ups

- No exception was needed for the shell. `WorkspaceInitializer` keeps its five parameters, and says why.
- After a save, the connection's form is updated once the lists have been read, and no longer just before.
- `IListCatalogActions` no longer carries every list action on the phone, and exists on the desktop too.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 460, Desktop 232 (1 skipped: Windows only), Mobile 317 = 1009; 0 failed. No fix cycle
  needed. Android Release build: 0 warnings.
- Tests added: the four of `ConnectionEditorTests`.
