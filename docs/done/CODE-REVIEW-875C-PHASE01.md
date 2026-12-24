# CODE-REVIEW-875C-PHASE01 — [High] Bind the password to its server

**Run:** review/2026-12-22-code-review-875c

## Summary

The protected storage now holds the password together with the host, port, user name and SSL mode it was
entered for. The password is used only for that server, over a connection at least as well protected, whatever
`settings.json` says. Closes SEC-01, and the reuse half of SEC-02.

## Files touched

- Created: `src/Enigma.Tasks.Core/Storage/Remote/ServerPassword.cs`, `ServerPasswordJsonContext.cs`
- Modified: `RemoteDatabaseService.cs`, `IRemoteDatabaseService.cs`, `PostgresConnectionString.cs`;
  `RemoteDatabaseServiceTests.cs`, `PostgresConnectionStringTests.cs`, both forms' tests; `README.md`
  (*Remote database*, the reuse rule)

## Decisions taken at build time

- One rule in one place: the server bound to the password is compared, no longer the saved settings as well.
  The settings only say whether a password was kept.
- Saving a stricter mode with an empty password box writes the secret again with that mode. Otherwise an edit
  of `settings.json` could go back to the weaker mode the password was first entered for.
- `EffectiveSslMode` is internal, so that Npgsql's types stay out of Core's public surface. It reads the same
  builder as `Build`, which also catches `SSL Mode=` with no value: Npgsql then falls back to `Prefer`.
- A document that misses a member, or holds `null` for one, counts as absent.

## Deviations & follow-ups

- A password saved by an earlier development build is asked for again, as the plan accepts.

## Build/test evidence

- **Baseline of the run** (on the run branch, `4c5f84c`): solution 0 warnings, 553 tests, 552 passed, 0 failed,
  1 skipped (DPAPI, Windows only); `dotnet build src/Enigma.Tasks.Android -c Release` 0 warnings.
- Solution: 0 warnings; Core 263, Desktop 133 (1 skipped: Windows only), Mobile 179 = 575; 0 failed. No fix
  cycle needed. The test projects ran side by side, one `dotnet test --no-build --project` each.
- `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings (the new serializer is trimmed there).
- New tests: a settings file edited on disk (host, port, user name, two weaker modes) read by a new service;
  a settings file that cannot be written; an untouched file after a restart; a stricter save that cannot go
  back; secrets that are not such a document; no password in `ToString()`.
