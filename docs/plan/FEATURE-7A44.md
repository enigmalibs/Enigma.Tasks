# FEATURE-7A44 — PostgreSQL database creation script

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-7a44-postgres-creation-script`
**Run:** feature/2026-12-22-postgres-creation-script

## Objective

A SQL script, stored in the solution, that creates on a PostgreSQL server the tables lists and catalogs need.

## Context & constraints

- FEATURE-C091 saves and tests a connection to a PostgreSQL server; the lists stay in SQLite. Nothing creates
  tables on that server yet, and nothing in the applications will use them until a later feature does.
- The reference schema is `Migrations` in `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteDatabase.cs`, at version 1
  (`PRAGMA user_version`).
- Neon and Supabase hand out a database that already exists. `CREATE DATABASE` cannot run in a transaction.
- The test suites have no PostgreSQL server, and none is added.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What does the script create? | The tables, in an existing empty database. Its header gives the commands that make the user and the database on a server of one's own | Works on Neon, Supabase and a private server alike | `CREATE DATABASE` in the script (fails in a transaction and in most SQL editors); a second script |
| Where? | `database/postgresql/create-database.sql`, listed in `Enigma.Tasks.slnx` | "In the solution": visible in the IDE | `scripts/` (release tooling); an embedded resource (nothing reads it yet) |
| Plain SQL or `psql` commands? | Plain SQL | Also runs in a provider's SQL editor | `\gexec`, `\connect` |
| Second run? | Fails on the first table, and changes nothing: one transaction, no `DROP`, no `IF NOT EXISTS` | `IF NOT EXISTS` would accept a different table of the same name without a word | Drop and recreate (loses lists) |
| `done` column | `boolean` | PostgreSQL has the type; SQLite does not | `integer` with a check |
| `legacy_imports` | Left out | It records what one machine's import of its old files has dealt with | Copy it |
| Schema version | A one-row `schema_version` table, at SQLite's number | PostgreSQL has no `user_version`, and the application must be able to refuse a newer schema | A comment on the schema; nothing |
| Rights of other roles | Row-level security on every table, no policy | Supabase serves the tables of `public` through a web API; the owner, whom the application connects as, is not restricted | Nothing; a schema of its own (needs a `Search Path` in every connection) |
| Keeping both schemas in step | A test compares the script with the schema SQLite really has | A migration added on one side only then fails the build | A comment asking for it |
| Fix the review's findings in this run? | No: `CODE-REVIEW-875C` is planned without a `Run:` marker | The request was to add plans to the roadmap | Build them too |

## Steps

1. New `database/postgresql/create-database.sql`: header (what it does, how to run it, how to make the user and
   the database first, with `\password` so that no password is written in a file or a log), then in one
   transaction `lists`, `categories`, `items`, `ix_items_category`, `schema_version` and row-level security.
2. `Enigma.Tasks.slnx`: a `/database/` folder holding the file.
3. New `tests/Enigma.Tasks.Core.UnitTests/PostgresCreationScriptTests.cs`; the test project copies the script to
   its output.
4. `README.md` (*Remote database*, the source tree, the test count) and `RELEASENOTES.md`.

## Acceptance criteria

1. On a real PostgreSQL server the script runs from start to end in an empty database, as a user who is not an
   administrator.
2. A second run fails and leaves the tables and their rows as they were.
3. Deleting a list deletes its categories and items; an unknown `kind`, an item in a missing category and a
   second `schema_version` row are refused.
4. A role that is not the owner sees no row, even when it was granted `SELECT`.
5. A test fails when the script's tables, columns or version differ from SQLite's, `legacy_imports` and
   `schema_version` apart.
6. The script is listed in the solution; the build has no warning and every test passes.

Criteria 1 to 4 are checked by hand against a throwaway server, and recorded in the completion doc.

## Out of scope

Storing lists remotely, running the script from the applications, migrations beyond version 1, and the fixes of
`CODE-REVIEW-875C`.
