# CODE-REVIEW-875C-PHASE04 — [High] Refuse SSL Password in settings

**Run:** review/2026-12-22-code-review-875c

## Summary

*Additional parameters* refuses `SSL Password`, the password of a client certificate's key, which was written to
`settings.json` in clear. A pasted string that holds it fills the other fields and names it as not carried over.
Closes SEC-04.

## Files touched

- Modified: `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs`;
  `PostgresConnectionStringTests.cs`, `RemoteDatabaseServiceTests.cs`, both forms' tests; `README.md`
  (*Remote database*: the one exception to the additional parameters)

## Decisions taken at build time

- The sentence has its own words rather than joining the "use the fields" one: there is no field for it.
- An `SSL Password=` with no value is not refused: there is nothing to save.

## Deviations & follow-ups

- A `settings.json` in which a development build saved an `SSL Password` keeps it until the connection is saved
  again or removed. Until then that connection is refused, and says why.
- A client key's password still has no safe place: out of the plan's scope.

## Build/test evidence

- Solution: 0 warnings; Core 288, Desktop 141 (1 skipped: Windows only), Mobile 183 = 612; 0 failed. No fix
  cycle needed. Baseline: see `CODE-REVIEW-875C-PHASE01.md`.
- New tests: *Save* and *Test* refuse it, and no settings file is written; the import names it without its value,
  in both syntaxes; both forms show only the name.
