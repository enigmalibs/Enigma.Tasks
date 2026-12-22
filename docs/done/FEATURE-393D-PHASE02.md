# FEATURE-393D-PHASE02 — Linux install & uninstall scripts

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-393d-phase02-linux-installer`
**Run:** feature/2026-09-19-release-1-0-0

## Summary

`packaging/linux/install.sh` installs the application for the current user, into the XDG
directories and nothing else:

| What | Where |
|---|---|
| the application | `$XDG_DATA_HOME/enigma-tasks` (`~/.local/share/enigma-tasks`) |
| the launcher symlink | `$XDG_BIN_HOME/enigma-tasks` (`~/.local/bin/enigma-tasks`) |
| the desktop entry | `$XDG_DATA_HOME/applications/enigma-tasks.desktop` |
| the icon, six sizes | `$XDG_DATA_HOME/icons/hicolor/<N>x<N>/apps/enigma-tasks.png` |

`uninstall.sh` removes exactly those four and nothing more — in particular never the workspace in
`~/.config/Enigma.Tasks`, which is the user's data rather than part of the installation.

No `sudo`, no root, no write outside `$HOME`. Re-running the installer upgrades in place.

## Files/modules touched

**Created**

- `packaging/linux/install.sh` (mode 755).
- `packaging/linux/uninstall.sh` (mode 755).
- `packaging/linux/enigma-tasks.desktop.in` — the desktop-entry template, with `@EXEC@`
  substituted at install time.
- `packaging/linux/icons/enigma-tasks-{16,32,48,64,128,256}.png` — the six frames, copied byte for
  byte out of `src/Enigma.Tasks.App/Assets/app.ico`. Every frame in that `.ico` is already
  PNG-encoded, so this is an extraction, not a conversion, and the PNG header of each was checked
  against the size the ICO directory claims.

**Modified**

- `docs/roadmap.md`, `docs/plan/FEATURE-393D.md` — statuses.

## Deviations & follow-ups

### The publish default is the opposite of what the plan said, and the dry run is why

The plan chose **framework-dependent** publishing by default, reasoning from the README's "needs
the .NET 10 runtime" and from install size. The dry run falsified that reasoning outright.

A framework-dependent apphost finds its runtime through `DOTNET_ROOT`, `/etc/dotnet/install_location*`
or `/usr/share/dotnet` — **never through `PATH`**. On this machine the runtime is at `~/.dotnet`
(where Microsoft's `dotnet-install` script puts it), and neither standard location exists. The
installed application therefore printed:

```
You must install .NET to run this application.
  Default location:  /usr/share/dotnet
```

A launcher entry starts a process from a bare environment, not from the user's shell, so the
result would have been a launcher entry that looks right, carries the right icon, and does nothing
at all when clicked — the exact opposite of what this item is for.

So the default is now **self-contained**, and `--framework-dependent` is the opt-in:

| | Size | Launches from a bare environment |
|---|---|---|
| self-contained (default) | 114 MB | yes — verified |
| `--framework-dependent` | 35 MB | yes, via the rescue below — verified |

Both were verified by running the installed binary under `env -i` with only `HOME`, `USER`,
`PATH=/usr/bin:/bin`, `DISPLAY`, `XAUTHORITY` and `XDG_RUNTIME_DIR` — no `DOTNET_ROOT`, no `dotnet`
on `PATH`.

**The rescue:** when the installed tree does not bundle a runtime *and* no runtime sits where an
apphost would look, the installer resolves the one on `PATH` and writes it into the entry as
`Exec=env DOTNET_ROOT="/home/jo/.dotnet" "/…/Enigma.Tasks.App"`. If there is no `dotnet` at all it
says so instead of writing an entry that silently fails.

**The rescue keys off the installed tree, not the flag.** `--from` takes a directory somebody else
published, and the flag says nothing about how. The check is `libcoreclr.so` beside the
application — present in a self-contained publish, absent in a framework-dependent one. A first
version keyed off the flag and produced a broken entry for `--from <framework-dependent tree>`;
that was caught in the dry run and fixed.

### Other notes

- **A `set -e` bug of my own, caught by the dry run.** `[[ -f … ]] && bundles_runtime=true` as a
  whole statement returns 1 when the test fails, which under `set -euo pipefail` aborts the script
  — so the framework-dependent path would have exited silently just before writing the entry. It
  is spelled as an `if` now, with a comment saying why.
- **The plan said `--self-contained`; the flag is `--framework-dependent`.** Same two behaviours,
  opposite default, so the flag had to be the other one.
- **The plan did not mention a RID.** A publish with no runtime identifier produces **575 MB**,
  because `runtimes/` then carries the Skia and HarfBuzz natives for every platform (the three
  Windows RIDs alone are 356 MB). The installer always passes one — detected from `uname -m`
  (`x86_64` → `linux-x64`, `aarch64` → `linux-arm64`), overridable with `--rid`. An unrecognised
  machine is an error telling the user to pass `--rid`, rather than a guess.
- **`Categories=Utility;` only.** `Utility;Office;` drew a `desktop-file-validate` hint — two main
  categories means the application can appear twice in the menu.
- **The `Exec` path is quoted.** The Exec key is word-split, so a `$HOME` containing a space would
  otherwise become two arguments. Both forms were put through `desktop-file-validate`.
- **`@EXEC@` is substituted in bash, not with `sed`.** There is no `sed` delimiter that a filesystem
  path cannot contain.
- **The uninstaller leaves the `hicolor/<N>x<N>/apps` directories in place**, empty or not: they are
  shared with every other application's icons and are not ours to remove.
- **`~/.local/bin` is not created as a side effect only.** The installer makes it, and says so when
  it is not on `PATH` rather than assuming the user will notice.
- **Follow-up: no `.deb`, `.rpm`, Flatpak or AppImage**, and no system-wide install — all declared
  out of scope in the plan. A Flatpak is the natural next step if this is ever distributed to
  people who do not have the repository.
- **Follow-up:** `shellcheck` is not installed on this machine, so the scripts were checked with
  `bash -n` and exercised end to end instead. Worth a `shellcheck` pass if it is ever available.
- **Line endings:** nothing to report — `.gitattributes` already pins `*.sh text eol=lf` and
  `*.png binary`, so the new files needed no handling.

## Build/test evidence

There is nothing to compile in this phase and no test harness that fits a shell script, so it was
verified by running it. A scratch XDG root (`XDG_DATA_HOME`, `XDG_BIN_HOME`, `XDG_CONFIG_HOME` all
pointed into a temporary directory) stood in for `$HOME` throughout; nothing was written to the
real one.

| Check | Result |
|---|---|
| `bash -n` on both scripts | parses |
| `desktop-file-validate` on the generated entry | clean — no errors, no hints |
| Default install into a scratch root | 114 MB installed, symlink resolves, 6 icons in hicolor, entry written |
| The installed binary, launched under `env -i` | started and stayed up; log reads `Application started` |
| `--framework-dependent` install | 35 MB, `DOTNET_ROOT` pinned into the entry, launched under `env -i` |
| `--from <framework-dependent tree>` | rescue applied (detected from the tree) |
| `--from <self-contained tree>` | no rescue, plain `Exec` |
| Re-run over an existing install | replaced; a planted stale file was gone; no `.staging.*` or `.previous.*` residue |
| Error paths: `--bogus`, `--from` with no value, `--from /nonexistent`, `--rid` with no value, a relative `XDG_DATA_HOME` | each a clear message and a non-zero exit, before anything was written |
| `uninstall.sh` | removed all four locations; `~/.config/…/lists/judith.json` untouched |
| `uninstall.sh` a second time | "Nothing to remove", exit 0 |
| `uninstall.sh` with a foreign symlink of the same name | left it alone, and said why |
| `grep sudo` | only in comments |

The solution still builds clean and the suite is unaffected:

```
dotnet build Enigma.Tasks.slnx             Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test  --solution Enigma.Tasks.slnx  total: 221  failed: 0  succeeded: 221  skipped: 0
```

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Self-contained or framework-dependent by default? | Self-contained | Reversed from the plan. The framework-dependent build cannot find a runtime installed in `$HOME`, and a launcher starts a process from a bare environment — the entry would have done nothing when clicked. 114 MB is the price of the application actually starting. |
| Rescue a framework-dependent install, or just refuse? | Rescue, by pinning `DOTNET_ROOT` in the entry | The flag exists for people who want the small install; making it work is more useful than making it a footgun. It warns when there is no runtime to pin. |
| Detect bundling from the flag or the tree? | The tree (`libcoreclr.so`) | `--from` accepts a directory published by someone else, so the flag is not evidence of anything. |
| Where to stage the new install? | A hidden sibling inside `$XDG_DATA_HOME` | Same filesystem, so the swap is a rename rather than a copy, and a failed build leaves the previous install untouched. A `mktemp -d` in `/tmp` would have been a cross-device copy. |
| Remove the previous install before or after the swap? | After, through an `EXIT` trap that restores it if the swap failed | The window in which neither tree is in place is one `mv`. |
| Guess a RID for musl or 32-bit ARM? | No | Untested code paths in an installer are worse than a clear error plus `--rid`. |
| Delete empty `hicolor` size directories on uninstall? | No | They are shared with every other application's icons. |
| Remove a symlink that shares the name but points elsewhere? | No — leave it and say so | It is the user's file, not part of this installation. |
