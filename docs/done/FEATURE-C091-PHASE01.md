# FEATURE-C091-PHASE01 — Connection settings & string builder

**Run:** feature/2026-12-22-feature-c091

## Summary

Core can describe a connection to a PostgreSQL server, check it, build Npgsql's connection string from
it, and read a pasted `postgresql://` URI or `Key=Value;` string. The settings file can hold the
connection, never its password. Neither application changes yet.

## Files touched

- Created: Core `Settings/RemoteDatabaseSettings.cs`, `Storage/Remote/PostgresConnectionString.cs`,
  `Storage/Remote/PostgresConnectionImport.cs`; `PostgresConnectionStringTests.cs`
- Modified: `Directory.Packages.props`, `Enigma.Tasks.Core.csproj`, `Settings/AppSettings.cs`,
  `SettingsServiceTests.cs`, `README.md` (test count)

## Decisions taken at build time

- `SSL Mode=Require` in a pasted `Key=Value;` string is dropped too, not only in a URI: Neon also hands
  out that form, and it would silently lower `VerifyFull`. It can still be typed as a parameter.
- `PostgresConnectionImport.ToString()` leaves the password out; a record would print it.
- The brackets of an IPv6 address in a URI are removed, as Npgsql wants the bare address.

## Deviations & follow-ups

- The first decision above narrows the plan's "what is left becomes `Parameters`".

## Build/test evidence

- Run baseline, on the run branch before the first dev: `dotnet build Enigma.Tasks.slnx` 0 warnings;
  442 tests (Core 173, Desktop 104, Mobile 165), 0 failed.
- This dev: 0 warnings; Core 206 (+33), Desktop 104, Mobile 165 = 475; 0 failed, after one fix cycle (a
  wrong assertion in a new test).
