# FEATURE-7A44 — PostgreSQL database creation script

**Run:** feature/2026-12-22-postgres-creation-script

## Summary

`database/postgresql/create-database.sql` creates, in an empty PostgreSQL database, the tables lists and catalogs
need: the local SQLite schema at version 1, closed to every role but its owner. The applications do not use it yet.

## Files touched

- Created: `database/postgresql/create-database.sql`,
  `tests/Enigma.Tasks.Core.UnitTests/PostgresCreationScriptTests.cs`
- Modified: `Enigma.Tasks.slnx`, `tests/Enigma.Tasks.Core.UnitTests/Enigma.Tasks.Core.UnitTests.csproj`,
  `README.md` (*Remote database*, source tree, test count), `RELEASENOTES.md`

## Decisions taken at build time

- The test reads the SQLite schema from a database the application has just created, not from the text of its
  migrations, so a later migration is covered too.
- A further test requires row-level security on every table the script creates.

## Deviations & follow-ups

- The test compares tables, columns, primary keys and the version. Column types, foreign keys and `NOT NULL`
  are not compared: check them when either schema changes.
- To check by hand, not run: the script on Neon or Supabase, and through `psql` (not available here; Npgsql
  ran it).
- PostgreSQL refuses the character U+0000 in `text`, which SQLite accepts. For the feature that will store
  lists remotely to deal with.

## Build/test evidence

- Baseline of the run (`dc3864b` plus the planning commit's documents): 0 warnings, 0 errors; 550 tests, 549
  passed, 1 skipped (DPAPI, Windows only).
- `dotnet build Enigma.Tasks.slnx`: 0 warnings, 0 errors. No fix cycle.
- Tests, the three suites: 553, of which 552 passed and the same 1 skipped; 3 are new.
- The new tests fail, each for its reason, when a column is renamed or missing, a key reordered, the version
  changed or a table left open; they pass when only a comment changes.
- Script run on a throwaway PostgreSQL 18.7 server, as the database's owner, not a superuser:

| Check | Result |
|---|---|
| First run | 4 tables, all with row-level security, version 1 |
| Second run, with rows in the tables | refused (`42P07`), every row still there |
| Unknown `kind`; item in a missing category; second version row | refused (`23514`; `23503`; `23505`, `23514`) |
| Another role, granted `SELECT` and `INSERT` | sees 0 rows, insert refused (`42501`) |
| Deleting a list | its categories and items are gone |
