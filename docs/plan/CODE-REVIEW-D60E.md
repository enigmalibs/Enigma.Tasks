# CODE-REVIEW-D60E — Solution review at 3.3.0

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d60e-phaseNN-<slug>` (one per phase)
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Close the 31 findings of [docs/review/2026-12-26-solution.md](../review/2026-12-26-solution.md): 1 critical,
2 high, 11 medium and 17 low. The desktop must leave without hanging, no failure may go unseen, and what both
applications do must be written once.

## Context & constraints

- The report holds the evidence and every location; each phase below names its finding and its severity. The line
  numbers are those of `df28d3a`: later phases find the code where the earlier ones left it.
- No change of behaviour beyond what a finding asks for, no change of the database, the settings file or the
  exported files, and no new third-party package.
- Every word a user reads is in English and in French, in `Strings`, `Messages` or `CoreText`.
- No secret, no list name and no list content in a log.
- The solution build skips `Enigma.Tasks.Android`: phases that touch it, or the public surface it uses, build it
  explicitly (`dotnet build src/Enigma.Tasks.Android -c Release`).
- Every phase: `dotnet build Enigma.Tasks.slnx` with no warning, `dotnet test --solution Enigma.Tasks.slnx` green,
  and the README still true.

## Findings and phases

| Finding | Severity | Phase |
|---|---|---|
| ASYNC-01 | Critical | PHASE01 |
| EXC-01 | High | PHASE03 |
| MVVM-01 | High | PHASE02 |
| SOLID-01 | Medium | PHASE07, PHASE08, PHASE09 |
| SOLID-02 | Medium | PHASE10, PHASE11, PHASE12 |
| SOLID-03 | Medium | PHASE16 |
| SOLID-04 | Medium | PHASE15 |
| XAML-01 | Medium | PHASE13, PHASE14 |
| LOG-01 | Medium | PHASE04 |
| EXC-02 | Medium | PHASE05 |
| EXC-03 | Medium | PHASE06 |
| TEST-01 | Medium | PHASE17, PHASE18 |
| TEST-02 | Medium | PHASE01 (exit), PHASE02 (InfoBar) |
| STYLE-01 | Medium | PHASE19 |
| SOLID-05 | Low | PHASE20 |
| SOLID-06 | Low | PHASE21 |
| SOLID-07 | Low | PHASE22 |
| XAML-02 | Low | PHASE23 |
| XAML-03 | Low | PHASE24 |
| EXC-04 | Low | PHASE25 |
| EXC-05 | Low | PHASE26 |
| ASYNC-02 | Low | PHASE27 |
| ASYNC-03 | Low | PHASE28 |
| TEST-03 | Low | PHASE29 |
| TEST-04 | Low | PHASE30 |
| TEST-05 | Low | PHASE31 |
| SEC-01 | Low | PHASE32 |
| STYLE-02 | Low | PHASE33 |
| PERF-01 | Low | PHASE34 |
| PERF-02 | Low | PHASE35 |
| PERF-03 | Low | PHASE36 |

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item or several? | One, a phase per finding, highest severity first | House rule for a review; each phase can be built or abandoned alone | One item per severity |
| The three findings that span both applications | Split into two or three phases each | One reviewable commit per phase | One very large commit each |
| TEST-02 | In the phases of the two bugs it describes | A fix is delivered with the test that fails without it | A phase of its own, empty once the other two are done |
| Order inside Medium | Logging and error rules first, then the merges, then the tests | The merges move the code that logs and catches: it is right before it moves | The report's order |
| Where does shared code go? | `Enigma.Tasks.Core`, namespace `Enigma.Tasks.Core.Services` | Core already holds the settings, the workspace and the backup services, and has a test suite | A new application project and its test project |
| What stays per application? | `ListActions`, the file pickers and the wording | The report's fix leaves them out: they differ in what they ask the user, not by accident | Merge them too |
| Log file on the desktop | A small `ILoggerProvider` of our own, bounded in size | No third-party dependency for a few lines | Serilog or another file provider |
| Log on the phone | Android's own log, from the Android head | It is the platform's log, read with `adb logcat` | A file nobody can reach without a debugger |
| An unexpected exception on the UI thread | Log it, say it once, go on | Lists are saved as they change; ending the process could lose the last one | Exit |
| Pooling of remote connections | Stays off, and the code says why | An application left open must not hold a server connection; hosted databases sleep when idle | A pool with a short idle lifetime |
| Version and release | Not in this item | Nobody asked for a release | Release 3.3.1 |

## PHASE01 — [Critical] Exit without hanging

**Status:** DONE
**Severity:** Critical
**Branch:** `review/code-review-d60e-phase01-exit-flush`
**Finding:** ASYNC-01, and the exit half of TEST-02

1. `App.axaml.cs`: make the exit path a method a test can call, `Shutdown(IHost)`. It runs `FlushAsync` (renamed
   from `Flush`) on the thread pool, with no synchronization context to come back to, then stops and disposes of
   the host.
2. The catalogs are flushed even when flushing the lists fails, and the comment says why blocking is safe there.

Acceptance:
- A headless test changes a list and a catalog, and runs the exit path on the UI thread before the save delay is
  over: it returns, and both changes are stored. The test fails, with a time limit and not a hang, on the code
  before the fix.

## PHASE02 — [High] Never wait for the InfoBar

**Status:** DONE
**Severity:** High
**Branch:** `review/code-review-d60e-phase02-infobar`
**Finding:** MVVM-01, and the InfoBar half of TEST-02

1. `RecordingInfoBarService.Closed` never completes unless a test completes it.
2. `ListActions` and `MainWindowViewModel`: `ReportAsync` becomes `Report`, which starts the bar and returns.
   `AnnounceSharing` goes away, and `CatalogActions` follows.

Acceptance:
- After an import, a paste or a dropped file, the checklist page is shown while the bar is still open; after a
  failed start-up load, the shell starts.
- Refresh, Import, Duplicate and Export are enabled again while the bar is still open.
- No `await` of `IInfoBarService.ShowAsync` is left in `src/`.

## PHASE03 — [High] No task fails in silence

**Status:** DONE
**Severity:** High
**Branch:** `review/code-review-d60e-phase03-observed-tasks`
**Finding:** EXC-01

1. `SettingsService.UpdateAsync`: `Changed` is raised whenever `Current` changed, also when the file could not
   be written, and the failure still reaches the caller. The choice then applies until the application is
   closed.
2. Core: `BackgroundTasks`, which awaits a task nobody waits for, ignores a cancellation, logs any other failure
   and tells the user through `IFailureReporter`. Each application implements that interface: InfoBar or
   snackbar.
3. Use it at every location of the finding, the two fold commands of the phone included.

Acceptance:
- With a settings file that cannot be written: choosing a theme or a language applies it and says that it could
  not be remembered; choosing the previous one again works; folding a card on the phone does not throw.
- An unexpected exception in the phone's first load, in the report of a failed save or in a change of database
  is logged and reported.
- No `_ =` on a task is left in `src/`, except to start an InfoBar.

## PHASE04 — [Medium] Log what fails

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase04-logging`
**Finding:** LOG-01

1. Core: `FileLoggerProvider`, one text file and one older one, 1 MB each, which never throws.
2. Desktop host: register it, in a `logs` folder beside the settings. Phone: the Android head registers a
   provider over `Android.Util.Log`.
3. Log the exception object at `Error`, with a constant message, where it is caught and handled: both shell
   ViewModels, both `ListActions`, `DatabaseSwitcher`, the save-failure handlers, the phone's return from the
   background, and the forms that test or save a connection and a backup.
4. README: where the log is, and what is not in it.

Acceptance:
- A failed save, load and database switch each leave one entry with the exception type and its stack.
- The file never grows beyond its bound; a folder that cannot be written changes nothing for the application.
- No list name, no password and no connection string is passed to a logger.

## PHASE05 — [Medium] Last-resort error handlers

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase05-last-resort`
**Finding:** EXC-02

1. Core: `LastResort`, which logs at `Critical` what `AppDomain.UnhandledException` and
   `TaskScheduler.UnobservedTaskException` report.
2. Both applications subscribe it and `Dispatcher.UIThread.UnhandledException` at start-up. The dispatcher's
   handler logs, tells the user once, and lets the application go on.

Acceptance:
- A test per application throws on the dispatcher: the exception is logged once at `Critical`, the user is told
  once however many follow, and the dispatcher goes on.
- An unobserved task exception is logged and does not end the process.

## PHASE06 — [Medium] One rule for expected failures

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase06-expected-failures`
**Finding:** EXC-03

1. Core: one predicate, `ExpectedFailure.Is(exception)`: `ListValidationException`, `IOException` or
   `UnauthorizedAccessException`.
2. Every filter of both applications that names these types uses it. `NotSupportedException`,
   `InvalidOperationException` and the catch-alls of `MainWindowViewModel` go: such an exception is a bug and
   reaches PHASE05's handler.
3. The first load still starts the shell when an unexpected exception goes through.

Acceptance:
- The same failing store gives the same result in both applications: reported when it is an `IOException`,
  thrown when it is an `InvalidOperationException`.
- No filter spells the list of types out any more, except where a narrower or wider one is needed and says why.

## PHASE07 — [Medium] Shared registrations, DB switch

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase07-shared-core`
**Finding:** SOLID-01, first part

1. Core gets `AddTasksCore(DataLocation, AppSettings?)`: every registration the two copies share. Each
   application adds its secret store and what else is its own.
2. Moved to PHASE08 while building: the switcher is made of the two active-list services, which are still two
   copies here.

Acceptance:
- One copy is left, and the tests of both composition roots pass.

## PHASE08 — [Medium] One active-list service

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase08-active-lists`
**Finding:** SOLID-01, second part

1. Core: `IActiveListService`, `ActiveListService`, `IActiveCatalogService`, `ActiveCatalogService` and
   `ReloadAfterAsync`. The base keeps open what was open.
2. What is only the desktop's, reopening the last list and remembering it, is a subclass in the desktop project.
3. `IDatabaseSwitcher` and `DatabaseSwitcher` move to Core, over a small `IOpenPages`: the phone leaves the
   pages opened on the other database, the desktop has nothing to leave.
4. The tests of the shared behaviour move to `Enigma.Tasks.Core.UnitTests`.

Acceptance:
- One copy of each is left; the desktop still reopens the last list; the phone keeps the user's order and closes a list
  that is gone.

## PHASE09 — [Medium] One list editor

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase09-list-editor`
**Finding:** SOLID-01, third part

1. Core: `IListEditor`, `ListEditor`, `ICatalogEditor`, `CatalogEditor`, over `IEditorMessages`, which each
   application implements with its own words: deleted, restored, items added.

Acceptance:
- One copy is left. Undo works from the InfoBar's page on the desktop and from the snackbar on the phone, and
  the messages read as before.

## PHASE10 — [Medium] Phone: one overview ViewModel

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase10-phone-overview`
**Finding:** SOLID-02, first part

1. `CardViewModel` and `OverviewPageViewModel` hold what the list and catalog pages share; the subclasses give
   the wording, the service and what only one of them has.

Acceptance:
- The four classes keep only what differs, and the pages behave as before.

## PHASE11 — [Medium] Phone: one page ViewModel

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase11-phone-page`
**Finding:** SOLID-02, second part

1. `ListPageViewModel` holds what the checklist and the catalog page share: cards, folding, reordering, adding a
   category, renaming, exporting.

Acceptance:
- The two classes keep only what differs, and the pages behave as before.

## PHASE12 — [Medium] Desktop: one overview ViewModel

**Status:** DONE
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase12-desktop-overview`
**Finding:** SOLID-02, third part

1. The same for the desktop: `CardViewModel` and `OverviewPageViewModel` under the lists and the catalogs.

Acceptance:
- The four classes keep only what differs, and the pages behave as before.

## PHASE13 — [Medium] Phone: one view per role

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase13-phone-views`
**Finding:** XAML-01, first part

1. One overview page and one list page over the bases of PHASE10 and PHASE11. What differs, the progress, the
   tick boxes and some menu entries, is switched by a bound `IsVisible` or `IsEnabled`.

Acceptance:
- No near-copy is left among the phone's pages; the render tests pass, in both languages.

## PHASE14 — [Medium] Desktop: one overview view

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase14-desktop-views`
**Finding:** XAML-01, second part

1. The same for the desktop's two overview pages, over PHASE12's base.

Acceptance:
- No near-copy is left among the desktop's pages; the render tests pass, in both languages.

## PHASE15 — [Medium] Split the checklist ViewModel

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase15-checklist-drag`
**Finding:** SOLID-04

1. The drag-and-drop state moves to a class of its own, owned by the page's ViewModel.
2. Ticking and dropping go through `IListEditor`, as on the phone.

Acceptance:
- The ViewModel no longer calls `ListOperations` to change a list, and holds no drag state.
- The view and the tests drive the drag through the new class.

## PHASE16 — [Medium] Fewer services per constructor

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase16-constructors`
**Finding:** SOLID-03

1. One facade for what the page ViewModels always use together: the active list, its actions and its editor.
2. `ListCatalogActions`: the flows that go from a catalog to a list live with the pick session.
3. Then go through the finding's list, and through every constructor the earlier phases left.

Acceptance:
- No constructor of the finding's list takes more than four services. An exception is a composition of the shell
  or of start-up, and the code says why.

## PHASE17 — [Medium] Drive time in the tests

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase17-time-provider`
**Finding:** TEST-01, first part

1. `SaveScheduler` and `NotificationService` take a `TimeProvider`, `TimeProvider.System` unless told otherwise.
2. The tests drive a fake one instead of waiting.

Acceptance:
- No test waits longer than the save delay or the snackbar's duration to prove that nothing happened.

## PHASE18 — [Medium] Tests wait for signals

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase18-signals`
**Finding:** TEST-01, second part

1. Replace the polling helpers of the finding by the signal itself: `FlushAsync`, the tasks the ViewModels
   expose, an event, or a completion source in the double.
2. Where only the dispatcher can tell, one shared helper runs its jobs until the condition holds, with the
   test's cancellation token and one time limit.

Acceptance:
- No test compares `DateTime.UtcNow` with a deadline, and every `Task.Delay` left takes the test's cancellation
  token.

## PHASE19 — [Medium] No unexplained null-forgiving !

**Status:** TODO
**Severity:** Medium
**Branch:** `review/code-review-d60e-phase19-null-forgiving`
**Finding:** STYLE-01

1. `[NotNullWhen(false)]` on `ListOperations.IsBlank`; patterns, `?? throw` and `OfType<string>()` at the other
   locations.

Acceptance:
- No `!` is left in `src/` without a one-line reason beside it.

## PHASE20 — [Low] Narrower interfaces

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase20-interfaces`
**Finding:** SOLID-05

1. `IListWriter`, one member, for `SaveScheduler`; `IWorkspaceStore` extends it.
2. `IActiveListService` is split by consumer: what is known and open, and the reordering only the phone uses.
3. The editors and the actions: split only where a consumer uses one part.

Acceptance:
- No consumer takes an interface to call one of more than ten members.

## PHASE21 — [Low] No process-wide platform hook

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase21-statics`
**Finding:** SOLID-06

1. One injected language service is the only code in `src/` that writes `Localizer.Current`.
2. `App.PlatformServices` becomes a virtual method of the phone's `App`, overridden by a subclass in the Android
   head.

Acceptance:
- No settable static is left in `Enigma.Tasks.Mobile`; the Android project builds, and its secret store and log
  are still registered.

## PHASE22 — [Low] Register what services create

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase22-registrations`
**Finding:** SOLID-07

1. A `SaveScheduler` keyed for the catalogs, injected with `[FromKeyedServices]`, and the desktop's page factory
   as a service.

Acceptance:
- Neither is created with `new` in a service, and the container disposes of both schedulers.

## PHASE23 — [Low] Name the colours

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase23-colours`
**Finding:** XAML-02

1. Name the text on the accent and the shadows once per application, in its theme, and refer to them with
   `DynamicResource`.

Acceptance:
- No colour literal is left in a style setter, and the pages render the same.

## PHASE24 — [Low] Find the tab strip once

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase24-tab-strip`
**Finding:** XAML-03

1. `ShellTabbedPage` takes `PART_TabStrip` from its template's name scope in `OnApplyTemplate`.

Acceptance:
- The pages still make room for the bar and the keyboard, and a test fails when the part is not found.

## PHASE25 — [Low] No raw system error texts

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase25-error-texts`
**Finding:** EXC-04

1. Core: a sentence for a failure. The message of the Core's own exceptions, which is written and translated;
   for the others, a written sentence by kind: no access, disk full, not found, not readable or writable.
2. Use it at the finding's locations, and where the Core itself quotes such a message. The detail is in the log
   since PHASE04.

Acceptance:
- A refused or failed file operation is told in the application's language, without a path; a message of the
  Core reads as before.

## PHASE26 — [Low] Dispose the save timers

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase26-save-timers`
**Finding:** EXC-05

1. `WaitThenWriteAsync` owns the source of its delay, and disposes of it in a `finally`; the other paths only
   cancel it.

Acceptance:
- Replaced, flushed, elapsed and discarded delays all release their source; no path cancels a disposed one.

## PHASE27 — [Low] Read the settings synchronously

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase27-settings-load`
**Finding:** ASYNC-02

1. `ISettingsService.Load()` replaces `LoadAsync()`, whose only caller is the start of each application.

Acceptance:
- No start-up code blocks on a task, and a missing or damaged file is handled as before.

## PHASE28 — [Low] Commands that can be cancelled

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase28-cancellation`
**Finding:** ASYNC-03

1. The methods of the finding take a `CancellationToken` as their last parameter and pass it down.
2. The commands over them are built with the overload that gives one.
3. Leaving a page cancels what it had started to read; a write that has begun is not cut short.

Acceptance:
- A command cancelled while the remote database answers ends without a message, and changes nothing.

## PHASE29 — [Low] No vacuous Assert.All

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase29-assert-all`
**Finding:** TEST-03

1. `throwIfEmpty: true` on every `Assert.All`; a test that fails for it is corrected.

Acceptance:
- No `Assert.All` without it is left in `tests/`.

## PHASE30 — [Low] Assert the exact exception

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase30-exact-exception`
**Finding:** TEST-04

1. `RemoteDatabaseServiceTests`: record the exception, and accept an `IOException` or an
   `UnauthorizedAccessException` only.

Acceptance:
- No `ThrowsAny<Exception>` is left in `tests/`.

## PHASE31 — [Low] One headless test fixture

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase31-headless-fixture`
**Finding:** TEST-05

1. The common part of the two `HeadlessAvaloniaFixture` goes to `tests/Shared`, linked from both projects.

Acceptance:
- One copy is left, and both suites pass.

## PHASE32 — [Low] Create the secrets file private

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase32-secrets-mode`
**Finding:** SEC-01

1. `FileSecretStore`: create the temporary file with the owner's mode from the start, through
   `FileStreamOptions.UnixCreateMode`.

Acceptance:
- A test on Unix finds the owner-only mode with an open umask; Windows is unchanged.

## PHASE33 — [Low] Smaller files

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase33-smaller-files`
**Finding:** STYLE-02

1. One type per file for `ListRemoval.cs` and the desktop's `SettingsPageViewModel.cs`.
2. Split `SqlListRepository` and `ListOperations` by subject, as partial classes.

Acceptance:
- No file of the finding declares several top-level types or is longer than 400 lines; no line of behaviour
  changes.

## PHASE34 — [Low] Update collections in place

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase34-sync-collections`
**Finding:** PERF-01

1. `ObservableCollectionExtensions.SyncWith` moves to Core, and the four desktop methods use it.

Acceptance:
- After a move, an undo or a refresh, the cards and rows still there are the same objects, and a rename in
  progress survives a refresh that changes nothing.

## PHASE35 — [Low] Register a remote user once

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase35-remote-user`
**Finding:** PERF-02

1. Remember the identity of the person per connection and name after the first registration, and forget it when
   the database says it does not know them.
2. Say beside `Pooling = false` why the pool is refused.

Acceptance:
- The second operation with the same connection and name runs neither the `INSERT` nor the `SELECT` on `users`;
  a change of name or server, or a database made again, registers the person again.

## PHASE36 — [Low] Compare lists without JSON

**Status:** TODO
**Severity:** Low
**Branch:** `review/code-review-d60e-phase36-compare-lists`
**Finding:** PERF-03

1. `WorkspaceEntry.TryRefreshFrom` compares name, categories and items pairwise, and stops at the first
   difference.

Acceptance:
- A test per member finds a difference in it, and equal lists compare equal without a string being built.

## Out of scope

- A release: no version number, no release notes.
- Moving to `Enigma.Avalonia.Desktop` 1.1.0 for bars that close by themselves: a package update is its own item.
- Merging the two `ListActions`, and sharing ViewModels between the two applications.
- Anything the report lists as being in good shape.
