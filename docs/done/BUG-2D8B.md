# BUG-2D8B — Import fails: settings event off-thread

**Status:** DONE
**Type:** BUG
**Branch:** `bugfix/bug-2d8b-import-thread-affinity`
**Run:** bugfix/2026-09-19-import-thread-affinity

## Summary

Opening a list file from the **Listes** page reported

> Importation impossible « liste-judith.json » : The calling thread cannot access this object
> because a different thread owns it

and imported nothing. The file was never the problem, and neither was the import code.

`SettingsService.UpdateAsync` writes the settings file and *then* raises `Changed` — after an
`await … .ConfigureAwait(false)`, so the event is raised on whichever thread-pool thread finished
the write. `App` subscribed to it and repainted the theme from there, writing
`Application.RequestedThemeVariant` — an `AvaloniaObject` — off the UI thread. Avalonia 12 refuses
that, and the resulting `InvalidOperationException` is on `ListActions.IsExpected`'s list of
"things a file operation is allowed to fail with", so a threading bug arrived dressed as a file
error.

Opening a list *is* a settings write: the application remembers which list was open. That is the
link between "I opened a file" and a theme handler throwing.

**The fix**: both application-layer subscribers of `ISettingsService.Changed` now marshal onto the
UI thread with `Dispatcher.UIThread.Post`, exactly as `MainWindowViewModel.OnSaveFailed` already
did for the save scheduler. `Enigma.Tasks.Core` is untouched apart from documentation — it is a
library, `ConfigureAwait(false)` is correct there, and it must not know what a dispatcher is.

**Same cause, also fixed** (each verified against the code path, none of them separately
reported):

- Choosing a theme on the **Paramètres** page never repainted the window. The exception was thrown
  inside a fire-and-forget `_ = _settings.UpdateAsync(…)` and never observed; the preference was
  still written, so the theme appeared to work — after a restart.
- **Nouvelle liste** failed the same way, reported as *Enregistrement impossible*.
- Opening a list by clicking its card, and changing the workspace folder, both reached
  `AsyncRelayCommand` with an unhandled exception.

## Files/modules touched

Created: `tests/Enigma.Tasks.App.UnitTests/UiThreadAffinityTests.cs`,
`docs/plan/BUG-2D8B.md`, `docs/done/BUG-2D8B.md`.

Modified:

- `src/Enigma.Tasks.App/App.axaml.cs` — new `internal static ObserveTheme(ISettingsService)`, which
  applies the current theme and subscribes with the handler marshalled; it replaces the two lines
  `OnFrameworkInitializationCompleted` used to run inline.
- `src/Enigma.Tasks.App/ViewModels/Pages/SettingsPageViewModel.cs` — its `Changed` handler is
  posted to the UI thread.
- `src/Enigma.Tasks.Core/Settings/ISettingsService.cs`,
  `src/Enigma.Tasks.Core/Workspace/SaveScheduler.cs` — the threading contract of `Changed` and
  `SaveFailed` is now written into their XML docs, so the next subscriber does not have to
  rediscover it.
- `README.md` — the test count in *Working on it* (documentation sweep).
- `docs/roadmap.md`, `docs/plan/BUG-2D8B.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where does the marshalling belong? | The application-layer subscribers | `dotnet-async` gives UI marshalling to UI code, Core stays framework-agnostic, and the codebase already did this for `SaveFailed`. Making Core post `Changed` through a captured `SynchronizationContext` would have fixed it once, but at the cost of an event that lands *after* the caller's await |
| `Post` or `Invoke`? | `Post` | `App.OnExit` blocks the UI thread with `GetAwaiter().GetResult()` while flushing; a blocking marshal from a pool thread deadlocks against it. One dispatcher turn of delay for a theme is invisible |
| Should `ListActions.IsExpected` stop swallowing `InvalidOperationException`? | No | `WorkspaceStore.EnsureRoot` throws exactly that for "no workspace folder configured", which must stay reportable rather than crash the application. Left as a known trade-off rather than traded for a new crash |
| How is the diagnosis established? | By probing the running platform, not by reading | A throwaway headless test measured it: `SynchronizationContext.Current` on the UI thread is `AvaloniaSynchronizationContext` (so `ListActions`' own awaits *do* resume on the UI thread and were never the cause), `Changed` arrives with `CheckAccess() == false`, and writing an `AvaloniaObject` from the pool produces the user's exact message. The probe was removed once it had answered |
| How is the fix proven? | Three headless tests, checked red first | With the two marshals reverted, all three fail — one with the user's exception verbatim. Then green |

## Deviations & follow-ups

- The plan is implemented as written.
- **Follow-up worth considering, not done here:** `ListActions.IsExpected` treats
  `InvalidOperationException` as an expected file failure, which is what let a programming error be
  reported to the user as a broken file. A dedicated exception type for "no workspace folder
  configured" would let that entry go, at the cost of a Core change this bug did not need.
- **Follow-up:** `ActiveListService` re-raises `SaveScheduler.SaveFailed` on the scheduler's thread
  and relies on `MainWindowViewModel` to marshal. That works and is now documented, but the
  service would be a better place to do it once.
- Line endings: the repository is LF-clean and `.gitattributes` already carries `* text=auto`; no
  CRLF churn in this diff. No action taken — recommendation only, per the house workflow.
- No fix cycle was used.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx --no-incremental` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 215, failed: 0** (3 new).
- Red first, on the unfixed subscribers:
  - `ImportingAFile_WithTheThemeWiredUp_Succeeds` → `Assert.Equal() Failure` (the InfoBar was
    `Error`, not `Success`);
  - `AThemeChosenOnABackgroundThread_IsPaintedOnTheUiThread` →
    `InvalidOperationException : The calling thread cannot access this object because a different
    thread owns it.` — the reported message, reproduced in the suite;
  - `TheSettingsPage_IsToldAboutAChangeOnTheUiThread` → `Assert.All() Failure: 2 out of 2 items`.
- Acceptance criteria: the reported flow reports success and adds the card ✔ · no Avalonia object
  written and no `PropertyChanged` raised off the UI thread ✔ · startup still paints the theme
  before the window is shown (`ObserveTheme` applies it inline, on the UI thread) ✔ · zero
  warnings ✔.
