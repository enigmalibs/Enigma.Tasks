# Release runbook

Reusable checklist for cutting a new **Enigma.Tasks** version.

Replace `X.Y.Z` with the version being released (e.g. `1.1.0`) throughout. The version lives in
`Directory.Build.props` (`<Version>`) and covers the whole solution: the desktop and
Android applications share their model and are released together, so they never carry separate
numbers. It stays a plain `major.minor.patch`: Android's versionCode is derived from it.

**Nothing here is published to NuGet.** No project has a `PackageId`, so there is no `pack`
step, no `nuget push`, and no package metadata to keep in order. What a release produces is a
tag, an installed desktop application, and the Android `.apk`, which has its own runbook for the
signing: [RELEASE-ANDROID.md](RELEASE-ANDROID.md). Steps 4 and 5 replace what would be the
pack-and-push steps for a library.

## 1. Pre-release checks

Run from the repository root, on the branch that will be merged:

- [ ] `<Version>X.Y.Z</Version>` set in `Directory.Build.props`.
- [ ] `RELEASENOTES.md` has a top `X.Y.Z` section describing the release (newest-first; any
      `(unreleased)` heading renamed to `X.Y.Z`).
- [ ] The README's *what's new* callout reflects `X.Y.Z`.
- [ ] Clean, warning-free build:
      ```bash
      dotnet build Enigma.Tasks.slnx -c Release
      ```
- [ ] Full test suite green:
      ```bash
      dotnet test --solution Enigma.Tasks.slnx -c Release
      ```
- [ ] *Settings → About* shows the new version in the running application. To read it off the
      build instead (needs `strings`, from binutils; it prints the four-part assembly version, so
      `1.2.0` shows as `1.2.0.0`):
      ```bash
      strings src/Enigma.Tasks.Desktop/bin/Release/net10.0/Enigma.Tasks.Desktop.dll | grep -m1 '^X\.Y\.Z'
      ```

- [ ] The Android application builds, which the solution build does not check:
      ```bash
      dotnet build src/Enigma.Tasks.Android -c Release
      ```

## 2. Merge into `develop`, then into `main`

Work is integrated on `develop`; `main` is the default branch and carries the releases:

```bash
git switch develop
git merge --no-ff <release-branch>
git switch main
git merge --no-ff develop
```

## 3. Tag the release

**Bare `X.Y.Z`**, no `v` prefix. 1.0.0 was never tagged, so 3.0.0 sets the convention: run `git tag` before
tagging a later release and match what you find.

```bash
git tag X.Y.Z
git push origin develop main X.Y.Z
```

## 4. Publish the desktop application

A release build for a specific platform, with the .NET runtime bundled so the result runs on a
machine that has no .NET installed:

```bash
dotnet publish src/Enigma.Tasks.Desktop -c Release -r linux-x64 --self-contained true -o ./artifacts
```

Substitute the runtime identifier for the target platform — `linux-arm64`, `win-x64`, `osx-arm64`.

**Always pass `-r`.** A publish with no runtime identifier carries the Skia and HarfBuzz natives
for *every* platform in a `runtimes/` tree: 575 MB, of which 356 MB is Windows. With a runtime
identifier the natives are flattened beside the assemblies and the result is 114 MB
self-contained, or 35 MB against an installed runtime (`--self-contained false`).

The publish scripts do it from any directory, compiled ReadyToRun, against an installed .NET 10 runtime:
`packaging/windows/publish.ps1` and `publish.bat` for `win-x64`, `packaging/linux/publish.sh` for `linux-x64`.

```powershell
packaging\windows\publish.ps1
# Under Windows PowerShell's default execution policy, which refuses local scripts:
powershell -ExecutionPolicy Bypass -File packaging\windows\publish.ps1
# Or, from a cmd prompt, with no execution policy involved:
packaging\windows\publish.bat
```

```bash
packaging/linux/publish.sh
```

The result is in `src/Enigma.Tasks.Desktop/bin/Release/net10.0/<rid>/publish/`, with the application icon beside
the executable as `app.ico`.

## 5. Install it

On Linux, the installer does the publish and the installation in one step, and is what puts the
application in the desktop launcher:

```bash
packaging/linux/install.sh              # --help lists the options
```

It writes only under `$HOME`:

| What | Where |
|---|---|
| the application | `~/.local/share/enigma-tasks` |
| the launcher symlink | `~/.local/bin/enigma-tasks` |
| the desktop entry | `~/.local/share/applications/enigma-tasks.desktop` |
| the icon, eight sizes | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-tasks.png` |

`packaging/linux/uninstall.sh` removes exactly those and leaves the lists in
`~/.config/Enigma.Tasks` alone.

On Windows, build the MSI and install it:

```powershell
packaging\windows\buildmsi.ps1          # or buildmsi.bat, from a cmd prompt
```

It runs `git clean -dxf` first, which deletes every file git does not track, keystores excepted: commit or move
anything new before. That goes for `artifacts\` too: on a machine that builds both, build the MSI before the `.apk`.
Then it publishes (step 4) and packages the result with Enigma.Msi into `artifacts\Enigma.Tasks.X.Y.Z.msi`, beside the
`.msipkg.json` profile it was built from. It needs git, the .NET 10 SDK and the WiX CLI
(`dotnet tool install --global wix`).

| What | Where |
|---|---|
| the application, for all users | `%ProgramFiles%\Enigma Tasks` (32-bit package: `Program Files (x86)` on 64-bit Windows) |
| the shortcuts, "Enigma Tasks" | the desktop and the program menu |
| the entry in *Installed apps* | "Enigma Tasks", publisher "Josué Clément" |

Installing it replaces an earlier version installed from an MSI, and uninstalling it leaves the lists in
`%APPDATA%\Enigma.Tasks` alone. The installed application needs the .NET 10 runtime.

macOS has no installer: publish as in step 4 and run the result.

## 6. Post-release verification

The desktop application; the `.apk` is checked in RELEASE-ANDROID.md, step 4.

- [ ] "Enigma Tasks" appears in the application launcher, with its icon, and starts when clicked.
      A launcher starts a process from a bare environment, so this is not the same test as
      starting it from a terminal — check the launcher, not just the shell.
- [ ] On Windows, after installing the MSI, *Installed apps* lists one **Enigma Tasks**, at `X.Y.Z`, and both
      shortcuts start it.
- [ ] *Settings → About* shows `Version X.Y.Z`.
- [ ] An existing list still opens, and a list exported from this version still opens in the
      *Listes* web app.
- [ ] `git tag` lists `X.Y.Z` on the merge commit on `main`, and the tag is on the remote.

## The Windows installer's identity

There is no committed MSI profile. `buildmsi.ps1` writes it on every build from `Directory.Build.props` (the version)
and its own constants, so a release changes nothing for the installer.

- **`upgradeCode`** is `0d438bd4-a95a-4227-b0fa-4b499fe2adc0`, written once in `buildmsi.ps1`. It must never change: an
  MSI with another code installs beside the old version instead of replacing it. `WindowsInstallerIdentityTests` pins it.
- **`productId`** is new for every build.
