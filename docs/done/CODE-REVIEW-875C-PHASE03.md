# CODE-REVIEW-875C-PHASE03 — [High] Run secret-tool by full path

**Run:** review/2026-12-22-code-review-875c

## Summary

A program given by its name alone is looked for in the absolute folders of `PATH` and started by its full
path. A `secret-tool` lying in the working directory, or beside the application, no longer runs and no longer
receives the password. Closes SEC-03.

## Files touched

- Modified: `src/Enigma.Tasks.Desktop/Services/Secrets/ProcessCommandRunner.cs`, `ICommandRunner.cs`
  (its contract); `tests/Enigma.Tasks.Desktop.UnitTests/ProcessCommandRunnerTests.cs`

## Decisions taken at build time

- A full path given by the caller is started as it is; only a bare name is looked up.
- "Executable" means any execute bit, following symbolic links. A program found this way that this user may
  still not run is the `Win32Exception` starting it always gave.
- On Windows there is no such bit, and no extension is added to the name: the runner is only used on Linux.

## Deviations & follow-ups

- None. The documentation sweep found nothing stale: the README names the command, not how it is found.

## Build/test evidence

- `AProgramInTheWorkingDirectory_IsNotStarted` was written first and failed on the previous code (the planted
  program ran); it passes now.
- Solution: 0 warnings; Core 284, Desktop 140 (1 skipped: Windows only), Mobile 182 = 606; 0 failed. No fix
  cycle needed; the existing runner and keyring tests are unchanged. Baseline: see
  `CODE-REVIEW-875C-PHASE01.md`.
- The tests plant harmless scripts of a unique name and remove them; none runs the real `secret-tool`.
