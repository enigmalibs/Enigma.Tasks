# FEATURE-393D — Release 1.0.0 & Linux installer

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-393d-phase01-version-notes`
**Run:** feature/2026-09-19-release-1-0-0

## Objective

Cut version **1.0.0** of the application, and make it installable on Linux with one command: the
binaries under `~/.local/share`, a launcher symlink in `~/.local/bin`, and a `.desktop` entry with
its icon so the application appears in the KDE Plasma application launcher.

## Context & constraints

- **This is an app, not a package.** Neither project carries a `PackageId`; the repository has no
  remote and no tags. Per `dotnet-release` v4's *App vs library* rule the version bump, the release
  notes and the tag apply, while `dotnet pack` / `dotnet nuget push` and the whole packable-library
  prerequisite list do not.
- There is no `<Version>` anywhere today, so every assembly builds as `1.0.0.0` by accident. The
  Settings page's About card already reads `Assembly.GetExecutingAssembly().GetName().Version` —
  setting the version properly is what makes that number mean something.
- `RELEASENOTES.md` exists at the repository root and is **empty** (0 bytes), so the first release
  section is written into it rather than prepended to anything.
- `Assets/app.ico` contains **six PNG-encoded frames** at 16, 32, 48, 64, 128 and 256 pixels —
  precisely the hicolor icon-theme sizes. Extraction is a byte copy, not a conversion.
- The README documents "It needs the .NET 10 runtime (the SDK is pinned in `global.json`)", which
  is what makes a framework-dependent publish the right default for the installer.
- `.gitattributes` already declares `*.sh text eol=lf` and `*.png binary`, so the new files need no
  line-ending work.
- `docs/RELEASE.md` does not exist; the `dotnet-release` template is created rather than diffed.

## Decisions

| Decision | Rationale |
|---|---|
| `<Version>1.0.0</Version>` in `Directory.Build.props` | Core and App ship as one application; there is no packable library to version independently, and one number cannot drift from another. |
| Framework-dependent publish by default | Matches the runtime requirement the README already documents and keeps `~/.local/share` small; `--self-contained` is available for a runtime-free install. |
| XDG paths read from the environment | `$XDG_DATA_HOME`, `$XDG_BIN_HOME` and `$XDG_CONFIG_HOME` with the spec's defaults. Spec-correct, honours a customised root, and makes the script testable against a scratch directory. |
| Commit the six extracted PNGs | The hicolor theme wants PNG or SVG; `.ico` is not portable there. Extracting at install time would put ImageMagick or `icotool` between the user and their launcher entry. |
| Ship `uninstall.sh` alongside | A hand-rolled installer that writes to four directories needs a reversal, and it is the only way to *prove* the install is reversible. |
| No Windows MSI profile this release | `dotnet-release` offers one for apps; this release is explicitly about Linux/KDE distribution and there is no Windows `bin\Release` tree to point it at. Recorded as a follow-up. |
| No `SECURITY.md` | The skill offers it for publicly published packages. This repository has no remote and publishes nothing. |

## PHASE01 — Version 1.0.0 & release notes

**Status:** DONE
**Branch:** `feature/feature-393d-phase01-version-notes`

### Steps

1. `Directory.Build.props` — add `<Version>1.0.0</Version>` with a comment explaining that the two
   projects version together because they ship as one application.
2. `RELEASENOTES.md` — write the first-release section in the `dotnet-release` first-release shape:
   title, *Feature overview*, *Compatibility*, *Version*.
3. `README.md` — add the what's-new callout blockquote under the intro.
4. Record, in the completion doc, a short redistribution check of what a published tree actually
   ships (the runtime dependencies of the app), now that binaries are being distributed.

### Acceptance criteria

- `dotnet build Enigma.Tasks.slnx -c Release` is clean with zero warnings.
- The built `Enigma.Tasks.App.dll` reports assembly version `1.0.0.0`, so the About card shows
  "Version 1.0.0" without a fallback.
- `RELEASENOTES.md` is no longer empty and carries a single `1.0.0` section.
- The README carries the what's-new callout.
- The whole test suite is green.

## PHASE02 — Linux install & uninstall scripts

**Status:** DONE
**Branch:** `feature/feature-393d-phase02-linux-installer`

### Steps

1. Extract the six PNG frames from `src/Enigma.Tasks.App/Assets/app.ico` into
   `packaging/linux/icons/enigma-tasks-<N>.png` (16, 32, 48, 64, 128, 256).
2. `packaging/linux/enigma-tasks.desktop.in` — the desktop-entry template with an `@EXEC@`
   placeholder the installer substitutes:
   `Type=Application`, `Name=Lists`, `GenericName`, `Comment`, `Icon=enigma-tasks`,
   `Categories=Utility;Office;`, `Keywords=`, `Terminal=false`,
   `StartupWMClass=Enigma.Tasks.App`.
3. `packaging/linux/install.sh` — POSIX-ish bash with `set -euo pipefail`:
   - refuses to run as root; `--help`, `--from DIR`, `--self-contained` options;
   - publishes `src/Enigma.Tasks.App` in Release to a staging directory (or takes `--from`);
   - replaces `$XDG_DATA_HOME/enigma-tasks` by swapping the staged tree in, so a failed build
     never leaves a half-replaced install;
   - symlinks `$XDG_BIN_HOME/enigma-tasks` at the installed apphost;
   - installs the six icons under `$XDG_DATA_HOME/icons/hicolor/<N>x<N>/apps/enigma-tasks.png`;
   - writes `$XDG_DATA_HOME/applications/enigma-tasks.desktop` with `@EXEC@` substituted for the
     real installed apphost path;
   - refreshes the desktop and icon caches best-effort (`update-desktop-database`,
     `gtk-update-icon-cache`, `kbuildsycoca6`) and warns when the bin directory is off `PATH`.
4. `packaging/linux/uninstall.sh` — removes exactly what the installer wrote, and **never** the
   user's lists or settings; says so in its output.
5. Make both scripts executable (mode 755 in the index).

### Acceptance criteria

- `bash -n` parses both scripts.
- `desktop-file-validate` accepts the entry the installer writes, with no errors and no warnings.
- A dry run against a scratch XDG root installs the application, and afterwards: the install
  directory holds a runnable apphost, the symlink resolves to it, all six icons are in their
  hicolor directories, and the `.desktop` file's `Exec` is the absolute installed path.
- Re-running the installer over an existing install replaces it and leaves no stale files.
- `uninstall.sh` removes all four locations and leaves the scratch `$XDG_CONFIG_HOME` untouched.
- Neither script contains `sudo`, and neither writes outside the XDG directories.

## PHASE03 — Release runbook & README

**Status:** TODO
**Branch:** `feature/feature-393d-phase03-release-docs`

### Steps

1. `docs/RELEASE.md` from the `dotnet-release` template, adapted to an app that publishes nothing
   to NuGet: pre-flight build/test in Release, tag, publish, install, verify. The pack and push
   steps are dropped, and their absence is explained rather than silently omitted.
2. `README.md` — an *Install on Linux* section covering `install.sh`, what it writes where, and
   `uninstall.sh`; keep it summary-length and point at `docs/RELEASE.md` for the full checklist.
3. Print the release runbook to the console for the user to run. Nothing is tagged or pushed by
   the run itself.

### Acceptance criteria

- `docs/RELEASE.md` exists and every command in it is one the user can run against this repository
  (no NuGet steps, no remote-dependent step presented as mandatory while the repository has no
  remote).
- The README documents the Linux install, and every path it names matches what `install.sh`
  actually writes.
- Nothing in the phase runs `git tag`, `git push` or `dotnet nuget push`.
- Build clean, suite green.

## Out of scope

- Packaging formats beyond the plain script: no `.deb`, no `.rpm`, no Flatpak, no AppImage.
- A system-wide (`/usr/local`) install, and anything requiring `sudo`.
- Windows and macOS packaging, including the MSI profile `dotnet-release` offers for apps.
- Registering MIME types or file associations for `.json` / `.md` lists.
- Publishing anywhere: no remote is configured, and a run never pushes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where does `<Version>` live? | `Directory.Build.props`, solution-wide | The two projects are one shipped application; one version cannot drift from the other. | Per-csproj `<Version>` (two numbers to keep in step); a `Version.props` file (infrastructure for a two-project solution). |
| Framework-dependent or self-contained? | Framework-dependent by default, `--self-contained` flag | The README already states the .NET 10 runtime is required; a default self-contained publish would contradict it and put ~80 MB in `~/.local/share`. | Self-contained by default; offering no flag at all. |
| Install root | `$XDG_DATA_HOME/enigma-tasks` (`~/.local/share/enigma-tasks`) | Exactly what the draft asked for, spelled through the env var so a customised XDG root is honoured and the script can be dry-run. | `~/.local/lib` (not where the draft pointed); hard-coded `~/.local/share` (untestable). |
| `.desktop` location | `$XDG_DATA_HOME/applications` | The draft's guess is right — it is what the Desktop Entry Specification mandates for a per-user entry. | `~/.config/autostart`, `/usr/share/applications` (needs root). |
| Icon delivery | Six PNGs committed under `packaging/linux/icons/`, installed into hicolor | The icon theme spec wants PNG/SVG; the `.ico`'s frames are already PNG, so committing them is lossless and keeps the installer dependency-free. | Convert at install time (ImageMagick/`icotool` dependency); `Icon=` an absolute `.ico` path (works in KDE, dead in GNOME and in the spec). |
| Desktop entry name | File `enigma-tasks.desktop`, `Name=Lists` | Matches `Strings.AppName`, which is what the window title and the application call themselves. | A reverse-DNS filename (no application id is configured anywhere in the app). |
| `Exec=` the symlink or the real path? | The real installed apphost path | Does not depend on `~/.local/bin` existing or being on `PATH`, which is exactly what fails silently in a launcher. | `Exec=enigma-tasks` (breaks when the bin dir is absent from the launcher's `PATH`). |
| Ship an uninstaller? | Yes | Four write locations need a reversal, and it is what makes the install verifiable end to end. | Install-only; a `--uninstall` flag on the same script (conflates two intents). |
| Windows MSI profile? | No, this release | The release is explicitly Linux/KDE; there is no Windows Release tree to point a profile at. Logged as a follow-up. | Generate one (Windows-only infrastructure nobody asked for). |
| `SECURITY.md`? | No | Offered by `dotnet-release` for publicly published packages; this repository has no remote and publishes nothing. | Add it, pointing at a repository that does not exist. |
| How is a shell script verified? | `bash -n`, `desktop-file-validate`, and a real install/uninstall into a scratch XDG root | Satisfies the Definition of Done for an artefact with no build or test step, without adding a shell-test framework the draft did not ask for. | A `bats` suite (new test infrastructure); inspection only (weaker evidence than an actual run). |
| Tag now, or print the command? | Print it | `dotnet-release` and `vibe-workflow` both keep tagging, merging and pushing with the user. | Run `git tag 1.0.0` inside the run. |
