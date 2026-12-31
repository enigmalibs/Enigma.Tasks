# FEATURE-7AA2-PHASE01 — Avalonia 12.2 and the Enigma controls

**Run:** feature/2026-12-31-latest-packages

## Summary

The user interface is on Avalonia 12.2.2, `Enigma.Avalonia.Desktop` and `Enigma.Avalonia.Mobile` 1.4.0, and
`Enigma.Icons.Avalonia` 1.1.1. The desktop's dialogs are adapted to the new control library: a prompt is ready to type
in, and a dialog cancelled before its turn neither opens nor closes the one on screen.

## Files touched

- Modified: `Directory.Packages.props`, `src/Enigma.Tasks.Android/Enigma.Tasks.Android.csproj` (comments),
  `src/Enigma.Tasks.Desktop/Services/Dialogs.cs`, `README.md`
- Modified, tests: `tests/Enigma.Tasks.Desktop.UnitTests/DialogsTests.cs`

## Decisions taken at build time

- The box of a prompt takes the focus from its `Loaded` event, as the library's guide does it, with
  `FocusMainButton = false`.
- A dialog that waits is stopped by an exception thrown while it is configured: the service has no other way to leave its
  queue. Its caller has the answer once the dialog before it closes.
- Documentation sweep: the README's number of tests.

## Deviations & follow-ups

- What a user can see of it on the desktop: the focus in dialogs, *Enter* on *Cancel* in a confirmation, and an info bar
  and an offline strip with softer, more readable colours in Dark. For the release notes.
- `Enigma.Avalonia.Desktop` no longer brings `Enigma.Core` and `BouncyCastle.Cryptography`. Nothing here used them.
- *Enter* in the box of a prompt still does nothing: *Tab*, then *Enter*.

## Build/test evidence

- **Baseline of the run**, on the code of `37e9a38`: 0 warnings, 0 errors. 1176 tests (Core 588, Desktop 252, Mobile
  336), 1175 passed, 1 skipped (Windows only). Android, Release: 0 warnings.
- After: 0 warnings, 0 errors. 1179 tests (Core 588, Desktop 255, Mobile 336), 1178 passed, the same 1 skipped. No fix
  cycle. Two of the three new tests failed before `Dialogs` was changed.
- Android, Release, in a scratch clone: 0 warnings, 0 errors.
- The four pages of the desktop, drawn in Dark and in Light with the old packages and the new ones, are the same to the
  pixel, but for the path of the test's own database. The dialogs and the info bar differ as described above.
