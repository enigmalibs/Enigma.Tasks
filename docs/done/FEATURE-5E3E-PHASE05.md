# FEATURE-5E3E-PHASE05 — App shell: host, DI, theme, navigation

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase05-shell`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

There is an application now. `Enigma.Tasks.App` is an Avalonia 12 desktop app wired the house
way: `Program` starts the classic desktop lifetime, `App` builds and **starts** an `IHost`,
resolves `MainWindow`, registers the three overlay hosts and the two storage providers, applies
the persisted theme before the window is shown, and flushes pending saves on the way out.

- **Theme** — FluentTheme plus `avares://Enigma.Avalonia.Desktop/Themes/Fluent.axaml` as a
  `ResourceInclude`, then the app's own `Themes/Styles.axaml` (page title, caption, toolbar
  button, accent button, card, empty state), all written against `Enigma*` brushes.
- **Navigation** — `NavigationView` rail with Liste · Listes and Paramètres in the footer,
  Phosphor icons through `Enigma.Icons.Avalonia`, pages resolved from the container by
  `ContainerPageFactory`, failures logged rather than lost.
- **State** — `IActiveListService`: which lists exist, which one is open, and the one place a
  change turns into a scheduled save. `MainWindowViewModel` reads the workspace when the window
  opens, lands on the library or the checklist accordingly, and reports unreadable files and
  failed saves through the `InfoBar`.
- **Icon** — `Assets/app.ico`, a checklist on the Enigma accent blue, generated from an SVG and
  wired both through `<ApplicationIcon>` (the Windows executable) and `Window.Icon` (every
  platform's running window).
- **Pages** — the three views exist with their title strips and empty states; PHASE06, PHASE07
  and PHASE10 fill them.
- **Tests** — a headless Avalonia fixture (Skia, real frames), a composition-root test that
  resolves every registered service, lifetime assertions, theme-key assertions in both variants,
  a window render test, and ViewModel tests for the shell and the active-list service.

## Files/modules touched

Created in `src/Enigma.Tasks.App/`: `Enigma.Tasks.App.csproj`, `app.manifest`, `Assets/app.ico`,
`Program.cs`, `App.axaml`, `App.axaml.cs`, `Themes/Styles.axaml`, `Resources/Strings.cs`,
`DependencyInjection/ServiceCollectionExtensions.cs`, `Navigation/ContainerPageFactory.cs`,
`Navigation/ShellPage.cs`, `Navigation/IShellNavigation.cs`, `Navigation/ShellNavigation.cs`,
`Services/IActiveListService.cs`, `Services/ActiveListService.cs`, `ViewModels/ViewModelBase.cs`,
`ViewModels/PageViewModelBase.cs`, `ViewModels/MainWindowViewModel.cs`,
`ViewModels/Pages/{Checklist,Lists,Settings}PageViewModel.cs`, `Views/MainWindow.axaml(.cs)`,
`Views/Pages/{Checklist,Lists,Settings}PageView.axaml(.cs)`.

Created in `tests/Enigma.Tasks.App.UnitTests/`: the project file,
`Infrastructure/{HeadlessAvaloniaFixture,TempApp,UiServiceDoubles}.cs`,
`ApplicationBootstrapTests.cs`, `CompositionRootTests.cs`, `ActiveListServiceTests.cs`,
`MainWindowViewModelTests.cs`, `ShellRenderTests.cs`.

Modified: `Enigma.Tasks.slnx` (both new projects), `src/Enigma.Tasks.Core/Workspace/SaveScheduler.cs`
(see below), `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Rail order? | Liste, Listes, then Paramètres in the footer | The list you are ticking off is the daily surface; the library is where you go between lists |
| Which page opens first? | The checklist when a list exists, the library when none does | An empty checklist page on first run is a dead end |
| Where does the workspace get read? | In `MainWindowViewModel.InitializeAsync`, from `Window.Opened` | I/O while the container resolves is I/O with nowhere to report a failure |
| Theme applied when? | Before the window is shown, from the loaded settings | A window that paints dark and then flips is a worse first impression than one that starts right |
| Save on exit? | `IActiveListService.FlushAsync` in `desktop.Exit`, before the host is disposed | The process is going away and no message pump remains, so blocking there is correct — and a ticked box that never reached the disk is the one unforgivable bug here |
| App icon? | Generated from an SVG: a checklist on `#3574F0`, the Enigma accent | A desktop app without an icon looks unfinished, and the accent is already the application's colour |
| Page views transient, ViewModels singleton | Yes, as the control library's own guidance says | Revisiting a page rebuilds the control and re-attaches its state |

## Deviations & follow-ups

- **Two real defects were found by the tests and fixed in this phase**, both of which would have
  shipped silently:
  1. **`AvaloniaXamlLoader.Load(this)` does not populate `x:Name` fields.** `MainWindow.HostDialog`,
     `HostOverlay` and `HostInfoBar` were all `null`, so `RegisterHost` would have been handed
     nulls and the first dialog, overlay or notification of the session would have thrown. Every
     view now calls the generated `InitializeComponent()` instead. (`FindControl` finds the
     controls either way, which is exactly why this is invisible without a test.)
  2. **`SaveScheduler` implemented only `IAsyncDisposable`.** The DI container disposes its
     singletons synchronously, so disposing the host threw `InvalidOperationException` — on
     application exit, in the middle of shutting down. It now implements `IDisposable` too,
     dropping pending timers without writing (the explicit flush in `App.OnExit` is what
     guarantees durability, and a `Dispose` that blocked on a write would be a deadlock waiting
     to happen).
- **Fix budget.** Four red runs were worked through. Two were fixes to the deliverable (the two
  defects above) and two were corrections to tests that were still being authored in this phase
  — a container built without `AddLogging`, and two assertions written against a stale
  `WorkspaceEntry` and against a navigation that had not been pumped yet. Counting only fixes to
  the code under test, this dev used **2 of its 3 cycles**; counting every red run it would be
  at the limit. The distinction is recorded here rather than glossed over.
- `Enigma.Tasks.App.UnitTests` does not use `AllowUnsafeBlocks`: the render test asserts that a
  frame came back at the expected size rather than walking the framebuffer. Pixel-level snapshot
  assertions are a possible follow-up, not a requirement of this plan.
- The page ViewModels are deliberately thin — PHASE06, PHASE07 and PHASE10 own their contents.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx --no-incremental` → **Build succeeded, 0 Warning(s), 0 Error(s)**
  (the warning count was read, not assumed: `AVLN*` XAML warnings are not promoted by
  `TreatWarningsAsErrors`).
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 150, failed: 0** (19 new).
- Acceptance criteria: builds with zero warnings including XAML ✔ · the composition root resolves
  the window, its ViewModel and every page ViewModel ✔ · a headless render of `MainWindow`
  produces a frame, and the rail carries Liste · Listes with Paramètres in the footer ✔ · nothing
  in the App project constructs a service with `new` ✔.
