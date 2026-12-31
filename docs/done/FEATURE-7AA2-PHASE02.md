# FEATURE-7AA2-PHASE02 — .NET 11 packages, Npgsql and xUnit

**Run:** feature/2026-12-31-latest-packages

## Summary

`Microsoft.Extensions.*`, `Microsoft.Data.Sqlite` and `System.Security.Cryptography.ProtectedData` are at 11.0.1,
`Npgsql` at 11.0.0, `xunit.v3` at 4.0.4. `SQLite`, the native library, is now a package of ours, at 3.55.0. No package of
the solution has a newer stable version. The applications still target .NET 10. No code had to change but a comment.

## Files touched

- Modified: `Directory.Packages.props`, `src/Enigma.Tasks.Core/Enigma.Tasks.Core.csproj`,
  `src/Enigma.Tasks.Core/Storage/Remote/PostgresDatabase.cs` (a comment), `README.md`
- Modified, tests: `tests/Enigma.Tasks.Core.UnitTests/PostgresDatabaseTests.cs`, `PostgresConnectionStringTests.cs`

## Decisions taken at build time

- The test of parameters that contradict one another used `Multiplexing=true`. It still passed with Npgsql 11, for
  another reason: the parameter is unknown, so nothing was saved, and the refusal was "not set up". It now has two
  parameters that are saved and that Npgsql refuses together, and checks both.
- **`SQLite` is referenced directly**, which the plan did not foresee. `Microsoft.Data.Sqlite` 11.0.1 brings the native
  library in its lowest accepted version, 3.53.4, where 10.0.16 came with 3.54.0: the update would have shipped an older
  SQLite. 3.55.0 is the latest, and 3.54.1 has a fix for 32-bit builds, which the `.apk` also holds. Rejected: leaving
  3.53.4. The reference can go once `Microsoft.Data.Sqlite` asks for a newer one itself.
- A second test pins what is said of `Multiplexing`: its name, and that it is not known.
- Documentation sweep: the README's number of tests.

## Deviations & follow-ups

- **Npgsql 11 was not tried against a real PostgreSQL server**: there is none here, as for every version so far. Its
  notes list no change in what this application uses. Worth doing before the tag: *Test connection*, read the lists,
  tick one.
- A saved connection with `Multiplexing=…` or `Write Coalescing Buffer Threshold Bytes=…` has to lose it. The lists kept
  on the device are found again once it is gone. For the release notes.
- The native SQLite now comes from the package `SQLite`, by the author of `SQLitePCLRaw`, instead of
  `SQLitePCLRaw.lib.e_sqlite3`. It has every platform the applications are for.
- On .NET 10, the 11.0 packages bring `System.Text.Json`, `System.Text.Encodings.Web`, `System.IO.Pipelines` and
  `System.Diagnostics.DiagnosticSource` 11.0 along.

## Build/test evidence

- Baseline of the run: see `FEATURE-7AA2-PHASE01.md`.
- 0 warnings, 0 errors. 1180 tests (Core 589, Desktop 255, Mobile 336), 1179 passed, the same 1 skipped. No fix cycle.
- One run before that one failed, two tests that timed out and an Android link that was killed: the machine was out of
  memory, with both running at once. Run one after the other, on the same code, both succeed.
- Android, Release, in a scratch clone: 0 warnings, 0 errors.
- `dotnet list package`, Android included: nothing outdated, nothing vulnerable, transitive packages included. Nothing
  deprecated. The native library in the build output is the one of `SQLite` 3.55.0.
