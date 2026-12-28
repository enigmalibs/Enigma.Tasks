# CODE-REVIEW-D60E-PHASE28 — [Low] Commands that can be cancelled

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The pages, their dialogs, the phone's navigation and the picking of items take a `CancellationToken` and pass it down.
Leaving a page stops what it was still reading, a refresh or a connection test, without a message; the phone also stops
a refresh when it goes to the background. What is being written is never cut short. Fixes ASYNC-03.

## Files touched

- Created: `src/Enigma.Tasks.Mobile/Navigation/ILeavable.cs`, `tests/Enigma.Tasks.Desktop.UnitTests/DialogsTests.cs`
- Modified, Core: `SaveScheduler.cs`, `LastResort.cs`, `IActiveListService.cs`, `IDatabaseSwitcher.cs`
- Modified, desktop: `Dialogs.cs`, `PickSession.cs`, `IPickSession.cs`, `MainWindowViewModel.cs`, and under
  `ViewModels/Pages` the overview, lists, catalogs, checklist, pick, settings and database pages and their cards
- Modified, phone: `App.axaml.cs`, `NavigationService.cs`, `INavigationService.cs`, `ContainerPageFactory.cs`,
  `PickSession.cs`, `IPickSession.cs`, `ListCatalogActions.cs`, `IListCatalogActions.cs`, `ShellViewModel.cs`, and
  the pages and cards under `ViewModels/Pages`
- Modified, tests: `SaveSchedulerTests.cs`, `LastResortTests.cs`, `BreakableListRepository.cs`,
  `ScriptedConnectionTester.cs` (Core); `ListsPageViewModelTests.cs`, `SettingsPageViewModelTests.cs` (desktop);
  `ShellTabsRenderTests.cs`, `ShellViewModelTests.cs`, `RemoteDatabasePageViewModelTests.cs`,
  `SettingsPageViewModelTests.cs`, `RecordingNavigation.cs` (phone)

## Decisions taken at build time

- Flushing used to pass its token to the writes. A refresh that can be cancelled would then have lost a change that was
  waiting to be saved: the token now only stops the waiting.
- Only the commands that read are cancelled when a page is left. The others can be, and nothing does it.
- A cancelled command throws at the thread of the user interface: the last resort does not take that for a mistake.
- Avalonia tells the stack of a tab that another tab is shown, and not the page on it: the navigation passes it on.
- `PickSession` leaves its pages whatever is cancelled once the items are where they go.
- `ShellViewModel.InitializeAsync` runs once for everybody: its token only stops the waiting of one caller.

## Deviations & follow-ups

- Navigation cannot be stopped half-way: its token counts until the pages start to move.
- Stopping a refresh as the phone goes to the background is not covered by a test: the headless platform has no such
  event. The refresh it cancels is.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 484, Desktop 238 (1 skipped: Windows only), Mobile 327 = 1049; 0 failed. Android Release: 0 warnings, 0 errors.
- No fix cycle. The new tests, run on their own before the first full run, found the two behaviours above that the
  libraries do not document (tabs, and a dialog hidden from another thread).
- Tests added: a cancelled flush writes all the same; leaving a page or a tab stops a refresh that changes nothing and
  says nothing; the same for a connection test; a cancelled dialog closes as dismissed.
