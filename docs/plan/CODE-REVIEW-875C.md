# CODE-REVIEW-875C — Password handling security

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** `review/code-review-875c-phaseNN-<slug>` (one per phase)
**Run:** review/2026-12-22-code-review-875c

## Objective

Close the nine findings of [docs/review/2026-12-22-password-handling.md](../review/2026-12-22-password-handling.md)
on how the remote database's password is entered, kept and sent, on Windows, Linux and Android.

## Context & constraints

- The report holds the evidence and the exact locations; each phase below names its finding.
- Version 3.0.0 is not released: a password saved by a development build may be asked for again.
- The rules of `docs/plan/FEATURE-C091.md` (*Context & constraints*) apply: zero warnings, no secret in a file,
  a log or a message, no test touching the real keyring, every word the user reads in `Strings` / `Messages`
  or a ready-to-show sentence from Core.
- The solution build skips `Enigma.Tasks.Android`: phases that touch it build it explicitly.
- Every phase: `dotnet build Enigma.Tasks.slnx` with no warning, `dotnet test --solution Enigma.Tasks.slnx`
  green, and the README's *Remote database* section still true.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item or several? | One, a phase per finding, highest severity first | House rule for a review; each phase can be built or abandoned alone | One item per platform |
| Where is the server a password belongs to recorded? | Inside the secret | `settings.json` is what cannot be trusted | A hash in `settings.json`; encryption associated data (the Linux keyring has none) |
| Refuse weak TLS modes? | No: warn, ask for the password again, and demand SCRAM | A private server without a certificate is a documented use | Refuse them |
| `SSL Password` | Refused | One more secret to store, for a use nobody asked for | Keep it in the protected storage |
| A removal whose password cannot be deleted | The connection stays, and the message says why | *Remove* stays available, and nothing claims the password is gone. Reverses a choice of FEATURE-C091 | Forget the connection anyway |

## PHASE01 — [High] Bind the password to its server

**Status:** DONE
**Branch:** `review/code-review-875c-phase01-bind-password`
**Finding:** SEC-01

1. `RemoteDatabaseService`: keep under `PasswordSecretName` a small JSON document with the host, port, user
   name, effective SSL mode and password, through a source-generated context (the Android build is trimmed).
   The type is private to Core and its `ToString()` does not show the password.
2. `PostgresConnectionString`: a method giving the effective `SslMode` of some settings, defaults included.
3. `ResolveAsync`: use the stored password only when its server matches the settings (`IsSameServer`) and the
   mode is not weaker than the one stored. Order: `VerifyFull`, `VerifyCA`, `Require`, `Prefer`, `Allow`,
   `Disable`. Apply the same rule to the session's password. Text that is not such a document counts as absent.

Acceptance:
- With the host, port, user name or a weaker SSL mode edited in `settings.json`, a new service sends nothing and
  asks for the password.
- After a save whose settings file could not be written, a new service does not use the new password for the
  old server.
- An unchanged connection still tests with an empty password box after a restart; a bare password stored by an
  earlier build is asked for again, without an exception.

## PHASE02 — [High] Never weaken TLS silently

**Status:** TODO
**Branch:** `review/code-review-875c-phase02-tls-downgrade`
**Finding:** SEC-02 (the reuse of the saved password is closed by PHASE01)

1. `PostgresConnectionString.Build`: when the effective mode is weaker than `VerifyCA` and the parameters do not
   set `Require Auth`, set it to `ScramSHA256`.
2. `PostgresConnectionImport`: say when the imported mode is weaker than `VerifyFull`. Both forms then warn
   after *Fill in* that the server's identity will not be checked, together with any ignored parameter.
3. The README's sentence on servers without a trusted certificate mentions `Require Auth`.

Acceptance:
- `Build` adds `ScramSHA256` for `Disable`, `Allow`, `Prefer` and `Require`, not for `VerifyCA` or `VerifyFull`,
  and an explicit `Require Auth` wins.
- A test server on the loopback address that asks for the password in clear does not receive it with
  `SSL Mode=Disable`.
- Filling in `?sslmode=disable` warns on both platforms; `?sslmode=require` does not.

## PHASE03 — [High] Run secret-tool by full path

**Status:** TODO
**Branch:** `review/code-review-875c-phase03-command-path`
**Finding:** SEC-03

1. `ProcessCommandRunner`: turn a bare program name into a full path by looking in the folders of `PATH` that
   are absolute, skipping empty and relative entries, and accept only an executable file. Nothing found is the
   `Win32Exception` a missing program already gives. The lookup is a static method that takes the `PATH` text,
   so a test needs neither to change the environment nor the working directory.
2. Say why in its remarks: .NET looks in the working directory before `PATH`.

Acceptance:
- A program found only through an empty, `.` or relative entry is not found; one in an absolute folder is, and
  the first such folder wins; a file that is not executable is skipped.
- A program lying in the test process's own working directory, and not on `PATH`, is not started.
- The existing runner and keyring tests pass unchanged.

## PHASE04 — [High] Refuse SSL Password in settings

**Status:** TODO
**Branch:** `review/code-review-875c-phase04-ssl-password`
**Finding:** SEC-04

1. `CheckParameters`: refuse a parameter text that sets `SSL Password`, with a sentence saying it would be saved
   in clear.
2. `ReadKeyValues`: remove `SSL Password` and add its name to `Ignored`, never its value.

Acceptance:
- `SSL Password=x` in *Additional parameters* is refused by *Test* and *Save*, and never reaches `settings.json`.
- A pasted string holding it fills the other fields and names it as ignored; neither the parameters nor any
  message holds the value.

## PHASE05 — [Medium] Mask the pasted string

**Status:** TODO
**Branch:** `review/code-review-875c-phase05-mask-paste`
**Finding:** SEC-05

1. `SettingsPageView.axaml` and `RemoteDatabasePage.axaml`: `PasswordChar="•"` on the connection string box, as
   on the password box. Pasting still works, copying out of it does not.

Acceptance: render tests on both platforms find the box masked, and *Fill in* still spreads a pasted string.

## PHASE06 — [Medium] A removal that can be retried

**Status:** TODO
**Branch:** `review/code-review-875c-phase06-removal`
**Finding:** SEC-06

1. `RemoteDatabaseService.RemoveAsync`: delete the password first, then forget the connection. A
   `SecretStoreException` leaves the connection as it was. Update the contract in `IRemoteDatabaseService`.
2. Both forms: on that failure keep the fields, and say that the password is still stored and why.
3. Replace the tests that hold the opposite: `Removing_ForgetsTheConnectionEvenWhenThePasswordCannotBeDeleted`
   and `Removing_WarnsWhenThePasswordCouldNotBeDeleted`.

Acceptance: with a store that fails, the connection is still there, *Remove* is still enabled, and a second
attempt with a working store removes both.

## PHASE07 — [Low] Forget typed secrets on leaving

**Status:** TODO
**Branch:** `review/code-review-875c-phase07-forget-typed`
**Finding:** SEC-07

1. Both forms: a method that empties the password and the connection string, and nothing else.
2. Desktop: `SettingsPageViewModel.OnDisappearingAsync` calls it. Phone: `RemoteDatabasePage` calls it when it
   leaves the visual tree, as `ShellView` does for its insets.

Acceptance: leaving the page and coming back shows both boxes empty and the other fields as they were. On the
phone, switching to another application and back keeps what was typed.

## PHASE08 — [Low] Keep secrets out of phone backups

**Status:** TODO
**Branch:** `review/code-review-875c-phase08-backup-rules`
**Finding:** SEC-08

1. New `Resources/xml/backup_rules.xml` (`fullBackupContent`, up to Android 11) and
   `Resources/xml/data_extraction_rules.xml` (Android 12 and later, cloud backup and device transfer), both
   excluding `Enigma.MobileTasks/secrets` in the `file` domain; the manifest refers to both.
2. Check on an emulator that this is where the folder really is under the application's files.
3. Correct the remark on backups in `AndroidKeystoreProtector`.

Acceptance: `dotnet build src/Enigma.Tasks.Android -c Release` has no warning; the built manifest names both
files; a backup and restore on an emulator brings the lists back and no `secrets` folder.

## PHASE09 — [Low] Wipe clear-text buffers

**Status:** TODO
**Branch:** `review/code-review-875c-phase09-wipe-buffers`
**Finding:** SEC-09

1. `FileSecretStore`: `CryptographicOperations.ZeroMemory` in a `finally` on the clear bytes, after encrypting
   them and after decoding them.

Acceptance: a test protector that keeps the arrays it was given and returned finds them all zero after a write
and after a read, a failed write included.

## Out of scope

- Asking for a fingerprint or an unlock before the password is used, and an application master password.
- The password's .NET strings, which cannot be wiped.
- Storing a client key's password safely: a feature of its own, if anybody needs it.
