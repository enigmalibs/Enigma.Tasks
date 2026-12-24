# FEATURE-B17A-PHASE02 — Vendor the Enigma.Msi worker

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

`packaging/windows/Enigma.Msi.Worker/` holds the program that builds the MSI, the same copy of Enigma.Msi 1.7.0's
worker that Enigma.GitClient and the other applications have.

## Files touched

- Created: `packaging/windows/Enigma.Msi.Worker/` (20 files and a `README.md`: source, licences, how to refresh it)
- Modified: `.gitignore` (`.wixsharp/`, which WixSharp writes there)

## Decisions taken at build time

- Documentation sweep: nothing stale; the README and the runbook speak of the installer in PHASE03.

## Deviations & follow-ups

- Enigma.Msi is at 1.9.0. Moving to its worker is for every application at once, and is to be tried on Windows.

## Build/test evidence

- Baseline of the run: see `BUG-46AE.md`.
- `git ls-files -s`: the 20 files have the same blobs as in Enigma.GitClient (`6fe12cf`). None is ignored;
  `.wixsharp/` is.
- Solution: 0 warnings, 0 errors. Tests: 840, 839 passed, the same 1 skipped. No fix cycle.
- The worker was not run: it is a .NET Framework program and there is no Windows here.
