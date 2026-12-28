# CODE-REVIEW-D60E-PHASE08 — [Medium] One active-list service

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The service that says which lists exist and which one is open, its catalog twin, the re-read after a refused save and the
database switcher were written once per application. There is one of each now, in the Core. The desktop keeps a small
subclass for what is its own: a list is always open, and it is the one that was open last time. Second part of SOLID-01.

## Files touched

- Created: Core `Services/IOpenPages.cs`; desktop `Services/LastListService.cs`; phone `Services/TabPages.cs`; tests: Core
  `ActiveListServiceTests.cs`, `DatabaseSwitcherTests.cs`, `Infrastructure/TempCore.cs`, desktop
  `LastListServiceTests.cs`, phone `TabPagesTests.cs`
- Moved to Core `Services/`: `IActiveListService.cs`, `ActiveListService.cs`, `IActiveCatalogService.cs`,
  `ActiveCatalogService.cs`, `ActiveListServiceExtensions.cs`, `IDatabaseSwitcher.cs`, `DatabaseSwitcher.cs`
- Deleted: the desktop's copies of those seven, and the two applications' tests of them
- Modified: the registrations; Core `CoreText.cs`; the desktop's `ListActions.cs`, `Messages.cs` and page ViewModels; the
  phone's `ListActions.cs`, `Strings.cs`, `ShellViewModel.cs`; `using` directives in the files that name these services;
  `Directory.Packages.props`, `Enigma.Tasks.Core.UnitTests.csproj`; `README.md` (number of tests)

## Decisions taken at build time

- `Open` is synchronous for both. Only the desktop awaited it, to write which list was open; that write is now watched
  like the phone's order of the lists. A list that could not be remembered is open all the same, and is in the log.
- `ChooseNext` answers one question for the two cases, the first read and a list that is gone: nothing by default, the
  last or the first list on the desktop. `ListActions` no longer decides it after a deletion.
- `IOpenPages` is an optional parameter of the switcher: the desktop registers nothing rather than something empty.
- `ReloadAfterAsync` takes the caller's logger, and logs why the lists could not be read again (left open by PHASE04).
- The shared tests resolve the Core's own registrations, `AddTasksCore`, through a container.

## Deviations & follow-ups

- The desktop's catalog service used to close the open catalog when the catalogs were read a second time. Nothing in the
  application does that; a test relied on it and now closes the catalog itself.
- The desktop could keep an order of its own from now on: only the buttons are missing.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 447, Desktop 232 (1 skipped: Windows only), Mobile 320 = 999; 0 failed, three runs. Fewer
  tests than before as those of the two copies were merged. One fix cycle: the choice of a list was not remembered when
  another one was still being written, which a new test found.
