# FEATURE-C091-PHASE06 — Android Keystore & network permission

**Run:** feature/2026-12-22-feature-c091

## Summary

On the phone the password is encrypted with an AES-256-GCM key that stays in the Android Keystore, and
the application has the `INTERNET` permission it needs to reach the server.

## Files touched

- Created: `src/Enigma.Tasks.Android/AndroidKeystoreProtector.cs`
- Modified: `MainApplication.cs`, `Properties/AndroidManifest.xml`; `README.md`, `RELEASENOTES.md`,
  `docs/RELEASE-ANDROID.md`

## Decisions taken at build time

- Any other Java exception from the Keystore becomes a `CryptographicException`, which the store reports as
  "not remembered" or "could not be read back" instead of ending the application.
- The release runbook's `aapt2` check now also lists the permissions.

## Deviations & follow-ups

- To check by hand, not run: a real Neon database from the phone. What the emulator run below did not
  cover is TLS with certificate checking and SCRAM authentication in the trimmed build. If either fails
  there and not on the desktop, the plan's `TrimmerRootAssembly` for Npgsql is the first thing to try.

## Build/test evidence

- `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors, after one fix cycle (an
  ambiguous `CipherMode`); the built manifest holds `android.permission.INTERNET` once.
- Solution: 0 warnings; Core 238, Desktop 133 (1 skipped: Windows only), Mobile 179 = 550; 0 failed.
  Baseline: see `FEATURE-C091-PHASE01.md`.
- On an emulator (API 36, started read-only), the trimmed Release `.apk` against a local stand-in that
  speaks PostgreSQL's start-up protocol without TLS: *Fill in*, *Test connection* answers `Connected to
  PostgreSQL 17.2.`, *Save*; after a force-stop the test passes without retyping, and the stand-in
  received the right password both times. No `TrimmerRootAssembly` was needed for that.
