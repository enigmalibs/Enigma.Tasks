# FEATURE-3FE9-PHASE01 — Connection string with %password%

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

Core can write a saved connection as one string, with `%password%` where the password goes, and read it back. The
sentences about a wrong connection are worded for a single box.

## Files touched

- Modified: `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs`; `PostgresConnectionStringTests.cs`,
  `RemoteDatabaseServiceTests.cs`; `README.md` (test count)

## Decisions taken at build time

- `SSL Mode=Require` is kept when the string holds `%password%`. The parser drops it from a pasted string, because the
  default is stricter. With a single box, that would also have dropped it from a connection saved with it, at the next
  save, and left no way to choose it for a server without a trusted certificate.

## Deviations & follow-ups

- A saved connection whose additional parameters name a `Port` shows that one last, so it wins when the string is read
  back. The old form allowed it, and ignored it.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 690 (Core 344, Desktop 152, Mobile 194), 689 passed, the same 1 skipped.
  `grep -rn "use the fields" src` finds nothing in the sources.
- One fix cycle: a test of `RemoteDatabaseService` still quoted an old sentence.
- New tests: a template is read back as the same connection, parameters, port and quoted host included; it never holds
  a password; the placeholder means "no password", in a URI too.
