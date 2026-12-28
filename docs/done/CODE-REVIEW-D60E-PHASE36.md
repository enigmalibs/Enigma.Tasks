# CODE-REVIEW-D60E-PHASE36 — [Low] Compare lists without JSON

**Run:** review/2026-12-26-solution-review-fixes

## Summary

A refresh compares what it read with what is shown member by member, and stops at the first difference, instead of
writing both lists out as JSON to compare two strings. Fixes PERF-03.

## Files touched

- Modified: `src/Enigma.Tasks.Core/Model/TaskList.cs`, `src/Enigma.Tasks.Core/Workspace/WorkspaceEntry.cs`
- Created: `tests/Enigma.Tasks.Core.UnitTests/TaskListTests.cs`

## Decisions taken at build time

- `TaskList.HasSameContentAs`, beside `Snapshot`, which has to know the same members: the two are to be changed
  together. It is not `Equals`: the applications tell lists, categories and items apart by reference.

## Deviations & follow-ups

- None. The members compared are those the JSON holds, so a refresh keeps and replaces the same lists as before.

## Build/test evidence

- Baseline: see `CODE-REVIEW-D60E-PHASE01.md`.
- Solution: 0 warnings; Core 517, Desktop 240 (1 skipped: Windows only), Mobile 327 = 1084; 0 failed. Android Release: 0 warnings, 0 errors.
- No fix cycle.
- Tests added: a difference in each member is found, both ways round; empty lists are the same; comparing two lists of
  94 items allocates nothing.
