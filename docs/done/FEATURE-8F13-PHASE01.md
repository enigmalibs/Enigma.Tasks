# FEATURE-8F13-PHASE01 — Merge two versions of a list

**Run:** feature/2026-12-28-offline-mode

## Summary

Two versions of a list that were changed apart can be made into one, from what they both started as. Nothing uses it
yet: it is what will bring a list that was changed offline and the server's together.

## Files touched

- Created: `src/Enigma.Tasks.Core/Operations/ListMerge.cs`; tests — `tests/Enigma.Tasks.Core.UnitTests/ListMergeTests.cs`
- Modified: `README.md` (test count)

## Decisions taken at build time

- Without an origin an item both have is taken from `mine`, tick included: there is nothing to tell a change from.
- What one side only has goes right after what it followed there, so before what the other side added at the same place.
- An item is looked for in one category per side: a move is a change of the item, not a deletion and an addition.

## Deviations & follow-ups

- None.

## Build/test evidence

- **Baseline of the run** (`5361674`): 0 warnings, 0 errors. 1084 tests (Core 517, Desktop 240, Mobile 327), 1083
  passed, 1 skipped (Windows only).
- After: 0 warnings, 0 errors. 1106 tests (Core 539, Desktop 240, Mobile 327), 1105 passed, the same 1 skipped. One fix
  cycle: a test expected another order than the plan's rule gives.
- Tests added: 16 cases, each with the sides swapped; both changing the same; no origin; merging again; the inputs left
  alone; 500 random pairs of changes, for identities that are there once and ticks that are not lost.
