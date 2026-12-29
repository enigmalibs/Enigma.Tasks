# CODE-REVIEW-D60E-PHASE20 — [Low] Narrower interfaces

**Run:** review/2026-12-26-solution-review-fixes

## Summary

Nobody takes an interface of more than ten members to call one of them any more. The wide ones are made of parts, one per
kind of consumer, and who needs a part takes the part. Fixes SOLID-05.

## Files touched

- Created, Core: `Workspace/IListReader.cs`, `IListWriter.cs`; `Services/IKnownLists.cs`, `IKnownCatalogs.cs`,
  `IListOrder.cs`, `IListMover.cs`; desktop: `Services/IEntryActions.cs`, `INewListActions.cs`
- Modified, Core: `Workspace/IWorkspaceStore.cs`, `SaveScheduler.cs`; `Services/IActiveListService.cs`,
  `IActiveCatalogService.cs`, `ActiveListService.cs`, `IListEditor.cs`, `Library.cs`; the registrations
- Modified, both applications: `App.axaml.cs`, `Services/ListTools.cs`, the overview and list page ViewModels; desktop
  `IListActions.cs`, `LastListService.cs`, `ReorderDrag.cs`, `PickItemsPageViewModel.cs`, `CatalogsPageViewModel.cs`; phone
  `ChooseCatalogPageViewModel.cs`
- Renamed, Core tests: `RecordingWorkspaceStore.cs` to `RecordingListWriter.cs`; `SaveSchedulerTests.cs` follows

## Decisions taken at build time

- The wide interfaces stay and extend their parts: `ListActions` and `Library` use most of them, and one registration per
  service is enough.
- `IListReader` in the container is the lists'. The catalogs' service gets its own store, as before.
- The phone's actions keep their ten members in one interface: every page that has them uses several.
- `ListEditor` keeps the whole `IActiveListService`, of which it uses three members.

## Deviations & follow-ups

- Both applications wrote what was pending by asking for two services, each for one member. They now ask the `Library`,
  which writes the catalogs also when the lists fail. Only the desktop did that.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 461, Desktop 232 (1 skipped: Windows only), Mobile 318 = 1011; 0 failed. Android Release:
  0 warnings, 0 errors. No fix cycle needed.
- `ShutdownTests` cover the last save on the way out.
