# CODE-REVIEW-D60E-PHASE07 — [Medium] Shared registrations, DB switch

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The registrations of the model, the settings, the two databases and the services over them were written twice, line for
line. They are now `AddTasksCore(location, defaults)` in the Core; each application adds what only it knows. First part
of SOLID-01.

## Files touched

- Created: Core `DependencyInjection/ServiceCollectionExtensions.cs`
- Modified: `App.axaml.cs` and `DependencyInjection/ServiceCollectionExtensions.cs` of both applications;
  `Enigma.Tasks.Core.csproj`, `Directory.Packages.props`; `docs/plan/CODE-REVIEW-D60E.md`

## Decisions taken at build time

- Where the data is and the settings of a first start are parameters: they are the only two values the copies did not
  share. A test still replaces the `DataLocation`, which the settings service reads from the container.
- The Core references `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.15, the version both applications
  already had through the host.
- Each application registers its password store beside its own services, and `BackgroundTasks` and `LastResort` moved
  with the shared ones.

## Deviations & follow-ups

- The database switcher did not move: it is made of the two active-list services, which are still two copies. It moves
  with them in PHASE08, whose plan was completed accordingly.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 430, Desktop 241 (1 skipped: Windows only), Mobile 331 = 1002; 0 failed. No fix cycle
  needed. `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors.
- No new test: the composition root tests of both applications resolve every service of the shared registrations.
