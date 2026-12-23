# FEATURE-3FE9-PHASE04 — Phone: connection string form

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The phone's *Remote database* page asks for the same three things as the desktop: a name, one connection string with
`%password%`, and the password.

## Files touched

- Modified: Mobile `Resources/Strings.cs`, `ViewModels/Pages/RemoteDatabasePageViewModel.cs`,
  `Views/Pages/RemoteDatabasePage.axaml`; tests `RemoteDatabasePageViewModelTests`, `RemoteDatabaseRenderTests`;
  `README.md` (test count)

## Decisions taken at build time

- As on the desktop: the rule for what counts as a paste is Core's `TryReadPaste`, and *Save* repeats the warning about
  a server whose identity is not checked, in the same notification.
- The hint about what a remote database is for left this page. The Settings page, from which it is reached, shows it.

## Deviations & follow-ups

- A phone's keyboard can insert a whole word at once, which counts as a paste. That only matters when the text then
  holds a real password, which moves to its box a little earlier than on a desktop.
- Not tried on a phone: the tests drive the real page on the headless platform.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 728 (Core 356, Desktop 172, Mobile 200), 727 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`, a full rebuild: 0 warnings, 0 errors.
  `grep -rn "FillCommand\|RemoteFill" src/Enigma.Tasks.Mobile` finds nothing in the sources. No fix cycle.
- New tests: the view model cases of PHASE02; the page in both themes, with its three boxes by name, the password alone
  masked, and a pasted address rewritten on screen over several lines.
