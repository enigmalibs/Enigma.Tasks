# CODE-REVIEW-875C-PHASE02 — [High] Never weaken TLS silently

**Run:** review/2026-12-22-code-review-875c

## Summary

Where the certificate is not checked, the password is only given to a server that uses SCRAM, unless the user
set `Require Auth`. *Fill in* now says when the pasted string leaves the server's identity unchecked. Closes
SEC-02, with PHASE01.

## Files touched

- Modified: `PostgresConnectionString.cs`, `PostgresConnectionImport.cs` (`ChecksServerIdentity`); both forms'
  view models, `Desktop/Resources/Messages.cs`, both `Strings.cs`; `PostgresConnectionStringTests.cs`,
  `PostgresConnectionTesterTests.cs`, both forms' tests; `README.md` (*Remote database*: SCRAM, `Require Auth`)

## Decisions taken at build time

- One message holds both warnings: on the phone a notification replaces the one before it.
- `verify-ca` warns as well: the certificate is checked, but not that it belongs to the host.
- `Require Auth=` with no value counts as not set.

## Deviations & follow-ups

- The method name is a literal: Npgsql's `RequireAuthMode` is internal.
- Follow-up: `Require Auth` is not bound to the stored password as the SSL mode is. Somebody who can edit
  `settings.json` *and* sits on the network path of a connection already saved below `VerifyCA` could set
  `Require Auth=Password` there and receive the password.

## Build/test evidence

- Solution: 0 warnings; Core 284, Desktop 136 (1 skipped: Windows only), Mobile 182 = 602; 0 failed. One fix
  cycle (the internal enum). Baseline: see `CODE-REVIEW-875C-PHASE01.md`.
- New tests: the demanded method for each mode; a server on the loopback address that asks for the password
  in clear gets nothing with `SSL Mode=Disable`, and gets it with `Require Auth=Password`, which shows that the
  test would notice; the warning after *Fill in* on both platforms.
