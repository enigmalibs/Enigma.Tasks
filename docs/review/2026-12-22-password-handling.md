# Code review — password handling — 2026-12-22

Written during a `/vibe` run with `review-standards` 2.0.0. Read-only: no source file was changed.

## Scope & method

- **Solution:** `Enigma.Tasks.slnx` (7 projects) at `develop @ dc3864b`.
- **Scope:** the remote database's password only, from the box it is typed or pasted in to the storage it is
  kept in and the server it is sent to: Windows and Linux desktop, Android, and the Core code they share.
- **Dimensions:** `SEC` only, as asked.
- **Rulebook:** `review-standards` 2.0.0, reference `security.md`.
- **Mode:** inline. *Confirmed* findings were reproduced with a throwaway program outside the repository,
  over the built assemblies: a fake PostgreSQL server that asks for the password in clear, real settings
  files in a temporary folder, a fake `secret-tool`. The others are read from the code.
- **Not run:** nothing was executed on Windows or on a phone. DPAPI and the Android Keystore were reviewed
  by reading.

## Baseline

| Step | Result |
|---|---|
| `dotnet build Enigma.Tasks.slnx` | 0 errors, 0 warnings |
| `dotnet test --solution Enigma.Tasks.slnx` | passed 549 · failed 0 · skipped 1 (DPAPI, Windows only) |

## Summary

| Severity | Findings | Locations |
|---|---|---|
| Critical | 0 | 0 |
| High | 4 | 11 |
| Medium | 2 | 4 |
| Low | 3 | 7 |
| **Total** | **9** | **22** |

Fix SEC-01 first: a stored password can be sent to a server it was not entered for, which the code promises never happens.
The dominant pattern is a sound default that something outside the form (a file, a pasted string, the working directory) can undo without a word.
The storage itself is well chosen on all three systems, and no plain-text copy of the database password was found on disk.

## Findings

### SEC-01 — [High] The stored password is not bound to the server it was entered for

**Locations**
- `src/Enigma.Tasks.Core/Storage/Remote/RemoteDatabaseService.cs:70-82`
- `src/Enigma.Tasks.Core/Storage/Remote/RemoteDatabaseService.cs:153-181`
- `src/Enigma.Tasks.Core/Settings/SettingsService.cs:122-126`

**Why it matters** — the secret is a bare password; which server it belongs to is only in `settings.json`.
Confirmed twice: (1) with the host edited in `settings.json`, *Test* after a restart sent the password to the
new host; (2) when the settings file could not be written, the new password was already stored, so after a
restart the password of `other.example` was sent to `good.example`. Certificate checking does not help: the
other server has a valid certificate of its own. The in-memory copy is bound to its server; the stored one is not.

**Recommended fix** — store the host, port, user name and TLS mode with the password, inside the secret, and
use the password only when they match the connection. A secret without them counts as absent.

**Rule** — review-standards `reference/security.md` §Data at rest and in the UI; the contract in
`IRemoteDatabaseService.cs:11-13`.

### SEC-02 — [High] A pasted string can switch off TLS protection without a word

**Locations**
- `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs:81-92`
- `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs:226-239`
- `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs:277-281`
- `src/Enigma.Tasks.Core/Storage/Remote/RemoteDatabaseService.cs:134-137`

**Why it matters** — `sslmode=disable`, `allow`, `prefer` and `verify-ca` are carried into *Additional
parameters* and nothing is said. The saved password is then reused, because only host, port and user name are
compared. Confirmed: with `Disable`, `Allow` and `Prefer`, a server that merely asks for it received the
password in clear, and so did one with a self-signed certificate under `Require` (which a user can type). Anyone
on the network path can be that server.

**Recommended fix** — warn when *Fill in* brings a mode weaker than `VerifyFull`; ask for the password again
when the mode gets weaker; and below `VerifyCA`, set `Require Auth=ScramSHA256` unless the user chose
otherwise (confirmed: the password is then not sent).

**Rule** — review-standards `reference/security.md` §Transport and crypto.

### SEC-03 — [High] On Linux, a `secret-tool` in the working directory receives the password

**Locations**
- `src/Enigma.Tasks.Desktop/Services/Secrets/SecretToolSecretStore.cs:20`
- `src/Enigma.Tasks.Desktop/Services/Secrets/SecretToolSecretStore.cs:113`
- `src/Enigma.Tasks.Desktop/Services/Secrets/ProcessCommandRunner.cs:32`

**Why it matters** — given a bare name, .NET looks beside the executable, then in the working directory, and
only then on `PATH`. Confirmed: a fake `secret-tool` in the working directory ran and received the password.
Starting the application from a terminal inside a downloaded or shared folder is enough, and the program runs
with all of the user's rights. The launcher entry normally starts in the home folder.

**Recommended fix** — find the program through the absolute folders of `PATH` and start it by its full path.

**Rule** — review-standards `reference/security.md` §Injection (command injection).

### SEC-04 — [High] The client key's password is written to `settings.json` in clear

**Locations**
- `src/Enigma.Tasks.Core/Storage/Remote/PostgresConnectionString.cs:133-137`

**Why it matters** — `SSL Password` is accepted in *Additional parameters* and kept by *Fill in*. Confirmed:
`"parameters": "SSL Certificate=/c.pfx;SSL Password=KEYPASS"` was written to `settings.json`, a file that is
backed up and that the README says never holds a password. It is also shown in an unmasked box. Few people use
client certificates; those who do lose the protection of their key.

**Recommended fix** — refuse `SSL Password` like the four fields already refused, and drop it from a pasted
string, naming it among the ignored parameters.

**Rule** — review-standards `reference/security.md` §Data at rest and in the UI.

### SEC-05 — [Medium] The pasted connection string shows its password

**Locations**
- `src/Enigma.Tasks.Desktop/Views/Pages/SettingsPageView.axaml:63`
- `src/Enigma.Tasks.Mobile/Views/Pages/RemoteDatabasePage.axaml:18`

**Why it matters** — the string holds the password and its box is not masked, so it can be read over a
shoulder, in a screenshot, in Android's recent-apps preview, and by accessibility tools (confirmed: they read
the clear text of an unmasked box, and only bullets from a masked one). Medium rather than the rulebook's High:
the user has just copied that text, and *Fill in* empties the box.

**Recommended fix** — mask the box on both platforms.

**Rule** — review-standards `reference/security.md` §Secrets (secret in the UI).

### SEC-06 — [Medium] A removal that fails leaves the password behind, with no way to retry

**Locations**
- `src/Enigma.Tasks.Core/Storage/Remote/RemoteDatabaseService.cs:109-118`
- `src/Enigma.Tasks.Desktop/ViewModels/Pages/RemoteDatabaseViewModel.cs:216-221`

**Why it matters** — the connection is forgotten before its password is deleted. When the keyring is locked or
does not answer, the password stays there, *Remove* is disabled because nothing is configured any more, and the
message ("The keyring did not answer.") does not say so. The user believes the password is gone.

**Recommended fix** — delete the password first; if that fails, keep the connection and say that the password
is still stored.

**Rule** — review-standards `reference/security.md` §Data at rest and in the UI.

### SEC-07 — [Low] Typed secrets stay in the form after leaving the page

**Locations**
- `src/Enigma.Tasks.Desktop/ViewModels/Pages/RemoteDatabaseViewModel.cs:60-75`
- `src/Enigma.Tasks.Mobile/ViewModels/Pages/RemoteDatabasePageViewModel.cs:65-80`

**Why it matters** — both forms live as long as the application and are emptied only by *Save*, *Fill in* or
*Remove*. A pasted string or a password that was only tested is still there on the next visit, the string in
clear.

**Recommended fix** — empty both boxes when the page is left.

**Rule** — review-standards `reference/security.md` §Secrets (secret in the UI).

### SEC-08 — [Low] Android backups include the encrypted password

**Locations**
- `src/Enigma.Tasks.Android/Properties/AndroidManifest.xml:9`

**Why it matters** — the built manifest has `allowBackup="true"` and no exclusion, so the `secrets` folder is
backed up with the lists. The key stays in the Keystore, so the copy cannot be opened: this is defence in
depth, and a restored phone keeps a file that is of no use to it.

**Recommended fix** — exclude the `secrets` folder from cloud backup and device transfer, keeping the lists.

**Rule** — review-standards `reference/security.md` §Data at rest and in the UI.

### SEC-09 — [Low] Clear-text buffers are not wiped

**Locations**
- `src/Enigma.Tasks.Core/Security/FileSecretStore.cs:47-49`
- `src/Enigma.Tasks.Core/Security/FileSecretStore.cs:62`
- `src/Enigma.Tasks.Desktop/Services/Secrets/DpapiSecretProtector.cs:16`
- `src/Enigma.Tasks.Desktop/Services/Secrets/DpapiSecretProtector.cs:23`

**Why it matters** — the password's bytes stay in memory until they happen to be overwritten, and can end up in
a crash dump. The gain is small: the password also exists as .NET strings, which cannot be wiped.

**Recommended fix** — wipe the byte arrays with `CryptographicOperations.ZeroMemory` in `FileSecretStore`, the
one place both protectors go through.

**Rule** — review-standards `reference/security.md` §Data at rest and in the UI.

## Checked, and not findings

- **Undo does not bring a cleared password back**, with Ctrl+Z or Ctrl+Y (tried).
- **Messages do not leak values**: Npgsql names the parameter it refuses, not what it was set to (tried).
- **No user authentication on the Android key**, and any program of the same user can ask DPAPI or an unlocked
  keyring for the password: accepted in FEATURE-C091, and how those systems work.
- **The Android signing scripts** pass the keystore password through the environment, never on a command line.

## In good shape

- Each system's own protection is used, with memory only as the fallback, never a plain file
  (`src/Enigma.Tasks.Desktop/Services/Secrets/DesktopSecretStore.cs`).
- `VerifyFull` is the default, and a pasted `require` is raised to it (`PostgresConnectionString.cs`).
- `secret-tool` gets the password on its standard input, never as an argument (`SecretToolSecretStore.cs`).
- AES-256-GCM with a key that cannot leave the phone, and a new IV each time (`AndroidKeystoreProtector.cs`).
- The password is never read back into its box, and `PostgresConnectionImport` keeps it out of `ToString()`.

## Hand-off

The fixes are planned as `CODE-REVIEW-875C`, one phase per finding
([docs/plan/CODE-REVIEW-875C.md](../plan/CODE-REVIEW-875C.md)). Nothing is fixed until they are built:

```
/build CODE-REVIEW-875C
```

or `/bulk CODE-REVIEW-875C` for every phase, unattended.
