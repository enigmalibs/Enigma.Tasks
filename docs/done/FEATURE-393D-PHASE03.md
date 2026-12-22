# FEATURE-393D-PHASE03 — Release runbook & README

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-393d-phase03-release-docs`
**Run:** feature/2026-09-19-release-1-0-0

## Summary

The release is now documented where each audience will look for it: `docs/RELEASE.md` for whoever
cuts the next version, the README for whoever wants to install this one, and `RELEASENOTES.md` for
whoever wants to know what 1.0.0 is.

`docs/RELEASE.md` is the `dotnet-release` runbook reshaped for an application that publishes
nothing: the pack and push steps are gone, replaced by *publish* and *install*, and their absence
is explained rather than silently omitted — a reader who knows the house template should not have
to wonder whether a step was forgotten.

## Files/modules touched

**Created**

- `docs/RELEASE.md` — pre-release checks · merge · tag · publish · install · post-release
  verification, plus a closing note on why there is no MSI profile.

**Modified**

- `README.md`:
  - a new *Installing it on Linux* section — the one command, the four locations as a table, why
    the runtime is bundled, and the uninstaller;
  - *Running it* renamed to *Running it from the source tree*, with the publish command corrected
    to pass `-r` and `--self-contained`;
  - the test count 219 → 221, and `packaging/linux/` added to the repository layout.
- `RELEASENOTES.md` — the *Installation* section deferred from PHASE01, and the *Compatibility*
  line corrected: the installed build bundles its runtime, so "needs the .NET 10 runtime" was only
  true of a build from source.
- `docs/roadmap.md`, `docs/plan/FEATURE-393D.md` — statuses. `FEATURE-393D` itself flips to `DONE`
  with this, its final phase.

## Deviations & follow-ups

- **The README's old publish command was wrong, and is fixed here.** It read
  `dotnet publish … -c Release -o out` with no runtime identifier, which produces 575 MB rather
  than the modest "copy you can keep" the sentence promised. Outside this phase's stated scope,
  but it was made incorrect by what PHASE01 and PHASE02 established, which is exactly what the
  documentation sweep is for.
- **`docs/RELEASE.md` §1 and §6 both check the About card.** Not duplication: §1 checks the
  version in the build before merging, §6 checks it in the *installed* application afterwards.
- **The version-reading command carries its caveats.** `strings … | grep '^X.Y.Z'` prints the
  four-part assembly version (`1.2.0.0` for `1.2.0`) and needs binutils. Both are stated in the
  runbook rather than left for the reader to discover; the primary check is the About card.
- **Follow-up: no `SECURITY.md`, no `CHANGELOG.md`.** The first is offered by `dotnet-release` for
  publicly published packages and this repository publishes none; the second is explicitly against
  the house rule — `RELEASENOTES.md` is the single release-notes source.
- **Follow-up: the MSI profile**, restated at the end of `docs/RELEASE.md` so it is found when a
  Windows release is actually cut rather than only in this run's records.
- **Line endings:** nothing to report.

## Build/test evidence

Documentation only — nothing to compile. The solution was built and the suite run anyway, since
the phase touches a repository whose build must stay clean:

```
dotnet build Enigma.Tasks.slnx             Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test  --solution Enigma.Tasks.slnx  total: 221  failed: 0  succeeded: 221  skipped: 0
```

The documents were verified against the things they describe rather than proof-read:

| Claim | Checked against |
|---|---|
| The four install locations, in the README, `RELEASENOTES.md`, `docs/RELEASE.md` and `install.sh --help` | all four agree, and match what the PHASE02 dry run actually wrote |
| Every option the docs name (`--help`, `--framework-dependent`) | present in `install.sh`; a sweep for `--*` tokens across the three documents found no flag the script lacks |
| `dotnet build … -c Release`, `dotnet test --solution … -c Release` | run, both green |
| `strings … \| grep -m1 '^1\.0\.0'` | run; prints `1.0.0.0`, which is why the runbook now says so |
| `packaging/linux/install.sh --help` | run; its *Where things go* block matches the README table |
| "221 tests" | the suite's own total |
| "575 MB without `-r`", "114 MB", "35 MB" | measured in PHASE01 and PHASE02 with `du -sh` |

Nothing was tagged, packed or pushed: those are the user's, and the runbook prints them for the
user to run.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Follow the `dotnet-release` template literally? | No — reshape it, and say what was dropped | Half the template is NuGet mechanics this repository has no use for. A runbook with inapplicable steps gets skimmed, and skimming is how a real step gets missed. |
| Where does the install documentation live? | The README for *how*, `docs/RELEASE.md` for *how to release*, `RELEASENOTES.md` for *what 1.0.0 is* | Three audiences. The README is the only one most people will read, so it carries the full table rather than a pointer. |
| Fix the README's old publish command? | Yes | It was correct before this item and is not now. Leaving a command that produces 575 MB under the words "a copy you can keep" would be the sweep failing at the one thing it is for. |
| Explain *why* the runtime is bundled, in the README? | Yes, in two sentences | Without the reason, 115 MB reads as carelessness, and the next person to touch the installer would "fix" it straight back into a launcher entry that does nothing. |
