# CODE-REVIEW-875C-PHASE06 — [Medium] A removal that can be retried

**Run:** review/2026-12-22-code-review-875c

## Summary

*Remove* deletes the password first, then forgets the connection. When the password cannot be deleted the
connection stays as it was, both forms keep their fields and say that the password is still stored and why, and
*Remove* can be pressed again. Closes SEC-06.

## Files touched

- Modified: `RemoteDatabaseService.cs`, `IRemoteDatabaseService.cs` (the contract); both forms' view models,
  `Desktop/Resources/Messages.cs`, `Mobile/Resources/Strings.cs`; `RemoteDatabaseServiceTests.cs`, both forms'
  tests (the two that held the opposite are replaced)

## Decisions taken at build time

- The desktop reports it as an error, no longer as a warning: nothing was done.

## Deviations & follow-ups

- **Deviation:** the failure only holds the removal back when a password was kept. On a Linux without
  `secret-tool` every call fails, the deletion included, so the plan's rule alone would have made a connection
  impossible to remove there.
- Follow-up: when a password was kept and a later one could not be, the older one stays in the storage while the
  settings say that none is kept. Removing the connection still tries to delete it, but a failure is then not
  reported. It is bound to its server since PHASE01.
- Follow-up, not new: when the settings file cannot be written, the running application already considers the
  connection forgotten; the file brings it back at the next start, asking for the password.

## Build/test evidence

- Solution: 0 warnings; Core 289, Desktop 141 (1 skipped: Windows only), Mobile 183 = 613; 0 failed. No fix
  cycle needed. Baseline: see `CODE-REVIEW-875C-PHASE01.md`.
- Service and both forms: a failing store leaves the connection, its password and the fields, *Remove* stays
  enabled, and a second attempt with a working store removes both. A connection whose password was never kept
  can always be removed.
