# FEATURE-2B3B — Rename the app to Enigma.Tasks.Desktop

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-2b3b-rename-desktop`
**Run:** feature/2026-12-22-android-sqlite-catalogs

## Objective

Rename `Enigma.Tasks.App` to `Enigma.Tasks.Desktop` — project, folder, namespaces, assembly, tests —
like the other Enigma applications (GitClient, Draw, Launchpad, Backup…), so the repository can hold
an `Enigma.Tasks.Android` beside it.

## Context & constraints

- The assembly name is also the Linux launcher's executable, the `StartupWMClass` and what
  `uninstall.sh` recognises its symlink by. An installation made by 1.0.0 must still upgrade and
  uninstall cleanly.
- `avares://` URIs and `InternalsVisibleTo` carry the assembly name.
- History under `docs/plan` and `docs/done` is a record and is not rewritten.

## Steps

1. `git mv` both projects and rename every reference (sources, XAML, `.slnx`, packaging, README, RELEASE.md).
2. `uninstall.sh` accepts the 1.0.0 symlink target as well as the new one.

## Acceptance criteria

- No `Enigma.Tasks.App` left outside `docs/plan`, `docs/done`, the 1.0.0 symlink check.
- Build at zero warnings, the 221 tests pass, `install.sh` / `uninstall.sh` work in a scratch home,
  over a 1.0.0-shaped installation too.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Rename the test project too? | Yes, `Enigma.Tasks.Desktop.UnitTests` | House rule: `<ProjectUnderTest>.UnitTests` | Keep the old name |
| Rename the `enigma-tasks` command, the "Lists" launcher name, the data folder? | No | Installed identity and the user's data; not asked for | Rename everything |

## Out of scope

Any behaviour change.
