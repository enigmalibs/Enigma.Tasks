# BUG-2D8B — Import fails: settings event off-thread

**Status:** TODO
**Type:** BUG
**Branch:** `bugfix/bug-2d8b-import-thread-affinity`
**Run:** bugfix/2026-09-19-import-thread-affinity

## Objective

Opening a list file from the **Listes** page reports

> Importation impossible « liste-judith.json » : The calling thread cannot access this object
> because a different thread owns it

and nothing is imported. Fix the cause — an Avalonia object written from a thread-pool thread —
rather than the symptom, and cover it with a test that exercises the real wiring.

## Context & constraints

**Root cause, established by probing the running platform rather than by reading alone:**

| Probe (headless Avalonia 12.1.1, `net10.0`)        | Result                                                            |
|-----------------------------------------------------|-------------------------------------------------------------------|
| `SynchronizationContext.Current` on the UI thread    | `AvaloniaSynchronizationContext` — app-layer awaits resume on the UI thread |
| `Dispatcher.UIThread.CheckAccess()` after `IWorkspaceStore.ImportAsync` | `True` — `ListActions` / `AdoptAsync` are **not** at fault        |
| `Dispatcher.UIThread.CheckAccess()` inside `ISettingsService.Changed` | **`False`** — the event is raised on a thread-pool thread          |
| Writing `Application.RequestedThemeVariant` from a pool thread | `InvalidOperationException: The calling thread cannot access this object because a different thread owns it.` |

`SettingsService.UpdateAsync` (Core, correctly `ConfigureAwait(false)` throughout per the
`dotnet-async` house rule) raises `Changed` **after** its last await, so subscribers are called on
whatever thread the atomic write finished on. Two application subscribers touch UI state from
there:

- `App.axaml.cs` — `settings.Changed += (_, e) => ApplyTheme(e.Settings.Theme);` writes
  `Application.RequestedThemeVariant`, an `AvaloniaObject`. **This is the throw.**
- `SettingsPageViewModel` — `_settings.Changed += (_, _) => OnSettingsChanged();` raises
  `PropertyChanged` off the UI thread, so bindings update controls from a pool thread.

The reported chain: Listes page → *Ouvrir un fichier* → `ListActions.ImportOneAsync` →
`AdoptAsync` → `ActiveListService.OpenAsync` → `settings.UpdateAsync(LastListFile = …)` →
`Changed` on a pool thread → `ApplyTheme` throws → `InvalidOperationException` is on
`ListActions.IsExpected`'s list → the failure is dressed up as a file error.

**Same cause, other symptoms** (all fixed by the same change):

- Choosing a theme on the **Paramètres** page never repaints the application — the exception is
  thrown inside a fire-and-forget `_ = _settings.UpdateAsync(…)` and is never observed. The
  preference is still written, so the theme appears to "work" after a restart.
- **Nouvelle liste** fails the same way (`CreateAsync` → `OpenAsync` → `UpdateAsync`), reported as
  "Enregistrement impossible".
- Changing the workspace folder (`SettingsPageViewModel.ChangeWorkspaceAsync`) awaits
  `UpdateAsync`, so the exception reaches `AsyncRelayCommand` unhandled.
- Opening a list by clicking its card does the same.

**Why 206 green tests missed it:** the suite drives ViewModels directly and never wires the
`App`-level theme subscription, which is the subscriber that throws.

**Constraints**

- `Enigma.Tasks.Core` is a library: `ConfigureAwait(false)` stays, and it must not reference
  Avalonia.
- No new package, no new infrastructure.
- `Dispatcher.UIThread.Post`, never `Invoke`/`Send`: `App.OnExit` blocks the UI thread with
  `GetAwaiter().GetResult()` while flushing, so a blocking marshal from a pool thread would
  deadlock on the way out.

## Decisions

| Area | Decision |
|---|---|
| Where the fix lives | The application layer marshals; Core is left alone |
| How | `Dispatcher.UIThread.Post`, matching `MainWindowViewModel.OnSaveFailed` |
| Seam | `internal static App.ObserveTheme(ISettingsService)` so the test drives the real wiring |
| Contract | The threading contract is written into the XML docs of `ISettingsService.Changed` and `SaveScheduler.SaveFailed` |
| `IsExpected` | Left as it is — `WorkspaceStore.EnsureRoot` throws `InvalidOperationException` deliberately |

## Steps

1. `App.axaml.cs` — add `internal static void ObserveTheme(ISettingsService settings)`, which
   applies the current theme and then subscribes with the handler marshalled onto the UI thread
   via `Dispatcher.UIThread.Post`. `OnFrameworkInitializationCompleted` calls it in place of the
   two lines it replaces.
2. `SettingsPageViewModel` — marshal its `Changed` handler the same way.
3. `ISettingsService.Changed` and `SaveScheduler.SaveFailed` — document in XML that the event may
   be raised on a thread-pool thread and that a UI subscriber must marshal.
4. Tests (`tests/Enigma.Tasks.App.UnitTests`):
   - the reported flow end to end — theme subscription wired as the application wires it, import
     from `ListsPageViewModel`, asserting a **success** InfoBar and the imported card;
   - `App.ObserveTheme` applies a theme chosen from a background-raised `Changed` and leaves
     `Application.RequestedThemeVariant` correct (restored afterwards);
   - `SettingsPageViewModel` delivers its `PropertyChanged` on the UI thread.

## Acceptance criteria

- Importing a file through `ListsPageViewModel.ImportFileCommand` with the application's own theme
  subscription active reports **success** and adds the card — the regression test fails on the
  current code and passes after the fix.
- No Avalonia object is written, and no `PropertyChanged` raised, off the UI thread: both
  subscribers marshal.
- `App.ObserveTheme` leaves the startup behaviour unchanged (the theme is applied before the
  window is shown).
- The whole solution builds with **zero warnings** and the whole suite passes.

## Out of scope

- Narrowing `ListActions.IsExpected` (see *Decisions*).
- Any change to `Enigma.Tasks.Core`'s async policy.
- Line endings (recommendation only, per the house workflow).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where should the marshalling live? | The application-layer subscribers | `dotnet-async` gives UI marshalling to UI code; Core stays framework-agnostic and keeps `ConfigureAwait(false)`; the codebase already does this in `MainWindowViewModel.OnSaveFailed` | Core raising `Changed` through a `SynchronizationContext` captured at entry (surprising library semantics, and the event would then land after the caller's await); an `ISettingsService` decorator in the app layer (new infrastructure for two subscribers) |
| `Post` or `Invoke`? | `Post` | `Invoke` blocks the calling pool thread, and `App.OnExit` blocks the UI thread while flushing — that pair deadlocks | `Invoke` / `Send` |
| Should `IsExpected` stop reporting `InvalidOperationException` as a file error? | No | `WorkspaceStore.EnsureRoot` throws exactly that for "no workspace folder configured", which must stay reportable rather than crash | Removing it from the list |
| Does `App` need a testable seam? | Yes — `internal static ObserveTheme` | The test must exercise the wiring that broke, not a copy of it; `InternalsVisibleTo` for the test project already exists | Testing `ApplyTheme` alone, which would prove nothing about the subscription |
| One dev or several? | One | Two three-line marshals, their contract and their tests are a single reviewable change | Splitting per subscriber, which would leave the application broken between commits |
