# CODE-REVIEW-D60E-PHASE05 — [Medium] Last-resort error handlers

**Run:** review/2026-12-26-solution-review-fixes

## Summary

An exception that nothing catches is now logged at `Critical` in both applications. One thrown on the UI thread is also
said to the user, once, and the application goes on. Closes EXC-02.

## Files touched

- Created: Core `Services/LastResort.cs`; `LastResortTests.cs` in the three test projects
- Modified: `App.axaml.cs` and `DependencyInjection/ServiceCollectionExtensions.cs` of both applications; `README.md`
  (number of tests)

## Decisions taken at build time

- `LastResort` is in the Core and knows nothing of Avalonia. Each application hands it what the dispatcher reports,
  through `App.CatchWith`, which the tests subscribe as the application does.
- The user is told the first time only: a mistake in something that is drawn comes back many times a second. The log has
  every one.
- An unobserved task exception is logged and not said: it surfaces when the garbage collector runs, long after what
  caused it.
- What ends the process is only logged. No window can be shown at that point.

## Deviations & follow-ups

- The handlers are subscribed once the host is built. An exception while the container is built still ends the
  application without a trace in the file, as there is no logger yet.
- The test of `AppDomain.UnhandledException` calls the handler: raising the event for real would end the test process.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 418, Desktop 240 (1 skipped: Windows only), Mobile 330 = 988; 0 failed. One of the new
  tests first assumed an order the dispatcher does not promise; the test was corrected, not the code.
- New tests: a posted delegate and a command that throw on the real dispatcher of each application (logged twice, said
  once, the next job runs); a discarded task; the end of the process.
