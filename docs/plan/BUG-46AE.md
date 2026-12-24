# BUG-46AE — Backup sources missing from git

**Status:** DONE
**Type:** BUG
**Branch:** `bugfix/bug-46ae-track-backup-sources`
**Run:** bugfix/2026-12-24-icons-packaging-release

## Objective

The five source files of `src/Enigma.Tasks.Core/Backup/` are in the repository, so that a fresh clone builds
and a script that cleans the working tree cannot delete them.

## Context & constraints

- `.gitignore` line 260, `Backup*/`, comes from the Visual Studio template (the folder its project-upgrade
  wizard writes). It also matches `src/Enigma.Tasks.Core/Backup/`, added by FEATURE-9720-PHASE01 (`d58491c`),
  whose commit therefore carries the tests and the registrations but not the sources.
- Nothing noticed: the files are on this disk, so the build is green here and only here. No commit since
  `d58491c` builds from a clone.
- `scripts/publish-android.sh` and `.ps1` run `git clean -dxf`, which deletes ignored files: running one
  would have deleted the only copy. Found while planning this run; FEATURE-B17A adds `buildmsi.ps1`, which
  cleans the same way, so this comes first.
- They are the only ignored files that are not build output (`git ls-files -o -i --exclude-standard`).

## Steps

1. `.gitignore`: right under `Backup*/`, an exception for `src/Enigma.Tasks.Core/Backup/`, with a comment.
2. Add the five files, unchanged.
3. Clone the dev branch into a scratch directory, and build and test the clone.

## Acceptance criteria

- `git ls-files src/Enigma.Tasks.Core/Backup` lists the five files, byte for byte those on disk.
- `git ls-files -o -i --exclude-standard` lists nothing outside `bin/` and `obj/`.
- A fresh clone builds with zero warnings and its whole suite passes.

## Out of scope

- Rewriting the commits that lack the files.
- Changing what `scripts/publish-android.*` cleans.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fix it in this run? | Yes, first | The user did not ask for it, but the requested MSI script would delete the files, and no release can be built from a clone without them | Only reporting it |
| How | An exception for the one folder | The template's rule stays as it is in the sibling repositories | Removing `Backup*/`; renaming the folder and its namespace; `git add -f` alone, which leaves the next new file of the folder ignored |
