# CODE-REVIEW-D60E-PHASE21 — [Low] No process-wide platform hook

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The language is changed by one injected service, and what a platform adds to the phone's application is a method its head
overrides. Fixes SOLID-06.

## Files touched

- Created: Core `Localization/LanguageSwitcher.cs`; Android `AndroidApp.cs`; phone tests `Infrastructure/HeadApp.cs`
- Modified: Core `Localization/Localizer.cs`, the registrations; `App.axaml.cs` of both applications; Android
  `MainApplication.cs`; `tests/Shared/BilingualTexts.cs`, `ShownTexts.cs`; the localization, French render and composition
  tests; both `HeadlessAvaloniaFixture.cs`

## Decisions taken at build time

- `Localizer.Current` has an `internal` setter. That the switcher is its only writer is then the compiler's business, for
  both applications and for the tests.
- `Localizer` stays static for reading: every text of three assemblies goes through it, and none of them has a container.
- The headless tests of the phone start a class derived from `App`, as the Android head does. It proves that the XAML is
  loaded for a derived class and that the override is what the host gets.

## Deviations & follow-ups

- `HeadlessAvaloniaFixture.Run<TResult>` called itself for ever, in both test projects: the overload was never used until
  a method called through it got a result. Fixed in both files, which PHASE31 makes one.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 461, Desktop 232 (1 skipped: Windows only), Mobile 318 = 1011; 0 failed. Android Release:
  0 warnings, 0 errors.
- Two fix cycles, both in the tests: a missing `using`, then the endless overload above, which ended the desktop's run
  early without a failed test.
- `grep` over `src/`: one writer of `Localizer.Current`, no settable static property.
