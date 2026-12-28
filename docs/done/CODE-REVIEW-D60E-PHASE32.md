# CODE-REVIEW-D60E-PHASE32 — [Low] Create the secrets file private

**Run:** review/2026-12-26-solution-review-fixes

## Summary

The file a secret is written to is its owner's alone from the moment it exists, instead of after its content is
written. Fixes SEC-01.

## Files touched

- Modified: `src/Enigma.Tasks.Core/Security/FileSecretStore.cs`,
  `tests/Enigma.Tasks.Core.UnitTests/FileSecretStoreTests.cs`

## Decisions taken at build time

- What an interrupted write left is deleted first: a file that exists keeps the mode it has, whatever is asked for.
- Windows has no such mode and is as before: the file has the rules of its folder, in the user's profile.

## Deviations & follow-ups

- The plan wanted a test under an open umask. The umask belongs to the whole process, and other tests write files at
  the same time: the test looks at the mode while the file is still empty instead. The usual umask (022) already
  gives an open file to whoever does not ask for better, so the test fails with the old order.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 486, Desktop 238 (1 skipped: Windows only), Mobile 327 = 1051; 0 failed.
- No fix cycle.
- Tests added: the file is the owner's before anything is in it, with and without one left by an earlier write.
