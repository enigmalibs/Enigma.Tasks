# FEATURE-B17A — Packaging scripts for Windows and Linux

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** bugfix/2026-12-24-icons-packaging-release

## Objective

The desktop application is packaged as Enigma.GitClient is: one-command publish scripts on both platforms, and
on Windows one command that builds an MSI, with the new icon.

## Context & constraints

- **What Enigma.GitClient has** (`packaging/`): `linux/install.sh`, `uninstall.sh`, `publish.sh`;
  `windows/publish.ps1`, `publish.bat`, `buildmsi.ps1`, `buildmsi.bat`, and `Enigma.Msi.Worker/`, a committed
  copy of Enigma.Msi 1.7.0's worker. Every sibling application has the same set, with the same worker files.
- **What is here**: `linux/install.sh` and `uninstall.sh`, which already are Enigma.GitClient's but for the
  names. Everything else is missing.
- `buildmsi.ps1` takes `app.ico` from the publish folder, where Enigma.GitClient's project copies it.
- `buildmsi.ps1` runs `git clean -dxf`: BUG-46AE comes first.
- `.ps1` files are ASCII, because Windows PowerShell 5.1 reads one without a byte-order mark as ANSI;
  `*.bat` are CRLF (`.gitattributes`).
- **This machine is a Linux one, with neither Windows nor the WiX CLI**: the MSI cannot be built here. What can
  be checked is: the win-x64 publish (cross-compiled), the script's syntax and everything before the worker.
- On the desktop the application is called "Lists" (`Strings.AppName`, the launcher entry); its Linux
  directory and command are `enigma-tasks`.

**Rules for every phase**: the solution builds with zero warnings and its suite passes; `README.md`'s test
count is the number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The model | Enigma.GitClient's scripts, with this application's names | The request | Other options or switches |
| The worker | The same files, copied from Enigma.GitClient | What every sibling builds its MSI with, tried on Windows | Enigma.Msi 1.9.0's, which no sibling has tried; building it, which needs Windows |
| Product name in the MSI | `Enigma Tasks`: *Installed apps* and `%ProgramFiles%\Enigma Tasks` | As the siblings; "Lists" says nothing in a list of programs | `Lists` everywhere |
| Shortcut name | `Lists` | What the window's title and the Linux launcher say. Linux makes the same difference: `enigma-tasks` on disk, "Lists" in the launcher | `Enigma Tasks`, a shortcut that opens a window called something else |
| Upgrade code | A new one, `0d438bd4-a95a-4227-b0fa-4b499fe2adc0`, pinned by a test | No MSI of this application exists yet. It can never change once one is installed | — |
| Runtime | Framework-dependent, ReadyToRun | Enigma.GitClient's publish. The installed application needs the .NET 10 runtime | Self-contained |
| The profile | Written by the script on each build | Enigma.GitClient's way; nothing to edit per release | A committed `msiProfiles/` |
| `install.sh`, `uninstall.sh` | Not rewritten | Already the same scripts | — |
| Phases | Three | Where binaries come from and whether a script is right are separate reviews | One |

## PHASE01 — Publish scripts

**Branch:** `feature/feature-b17a-phase01-publish-scripts`
**Status:** DONE

1. `packaging/windows/publish.ps1` and `publish.bat`, `packaging/linux/publish.sh` (mode 100755), after
   Enigma.GitClient's: `dotnet publish <Desktop> -c Release -r <rid> -p:PublishReadyToRun=true`.
2. `Enigma.Tasks.Desktop.csproj` copies `Assets/app.ico` beside the executable as `app.ico`.
3. Tests: `AssemblyNameConsistencyTests` (the scripts, the installer, the launcher entry and the Windows
   manifest name the assembly the build makes), and in `AppIconTests` the copy of the icon in the output.
4. `README.md` and `docs/RELEASE.md`: the three scripts.

**Acceptance criteria**: `publish.sh` runs from another directory and leaves the launcher and `app.ico` in
`bin/Release/net10.0/linux-x64/publish/`; the win-x64 command does the same with the `.exe`; the published
Linux application starts; `publish.bat` is CRLF.

## PHASE02 — Vendor the Enigma.Msi worker

**Branch:** `feature/feature-b17a-phase02-vendor-msi-worker`
**Status:** TODO

1. Copy Enigma.GitClient's `packaging/windows/Enigma.Msi.Worker/`; its `README.md` names this application.
2. `.gitignore`: `packaging/windows/Enigma.Msi.Worker/.wixsharp/`.

**Acceptance criteria**: every file but `README.md` is identical to Enigma.GitClient's committed one; none is
ignored; `.wixsharp/` is.

## PHASE03 — The Windows MSI build script

**Branch:** `feature/feature-b17a-phase03-buildmsi-script`
**Status:** TODO

1. `packaging/windows/buildmsi.ps1` and `buildmsi.bat`, after Enigma.GitClient's, with a `$ShortcutName`.
2. Tests: `WindowsInstallerIdentityTests` (the upgrade code, ASCII, the batch twin, the worker beside it), the
   assembly in `AssemblyNameConsistencyTests`, and the shortcut's name against `Strings.AppName`.
3. `README.md` and `docs/RELEASE.md`: the Windows installer; *Why there is no MSI profile* becomes the
   installer's identity.
4. Try it in a scratch clone with PowerShell, with stand-ins for `wix` and the worker.

**Acceptance criteria**

- PowerShell parses the script. In the scratch clone it checks, cleans, publishes and writes a profile whose
  version, codes, paths, icon and shortcuts are right; a missing `wix` stops it before anything is deleted.
- The done record says that no MSI was built.

## Out of scope

- Building, installing or signing the MSI. An installer for macOS. Changing Enigma.Msi.
