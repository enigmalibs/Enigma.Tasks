# FEATURE-393D-PHASE01 — Version 1.0.0 & release notes

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-393d-phase01-version-notes`
**Run:** feature/2026-09-19-release-1-0-0

## Summary

The solution now declares a version. Until this phase every assembly built as `1.0.0.0` by
accident — the MSBuild default — which is why the Settings page's About card already showed
"Version 1.0.0" while meaning nothing by it. `<Version>1.0.0</Version>` in `Directory.Build.props`
makes that number deliberate, and one number covers both projects because the model library and
the desktop application ship as a single app.

`RELEASENOTES.md`, which existed as an empty file, carries the 1.0.0 section in the
`dotnet-release` first-release shape, and the README gained the what's-new callout.

This is an **app release, not a package release**: neither project has a `PackageId`, so the
packable-library prerequisites, the pack-verify step and the NuGet push are all out of scope per
`dotnet-release` v4's *App vs library* rule.

## Files/modified

**Modified**

- `Directory.Build.props` — `<Version>1.0.0</Version>`, with the comment explaining why the two
  projects share one.
- `RELEASENOTES.md` — the 1.0.0 section: positioning paragraph, *Feature overview*,
  *Compatibility*, *Version*. It was a 0-byte file, so this is a write rather than a prepend.
- `README.md` — the what's-new callout blockquote under the intro.
- `docs/roadmap.md`, `docs/plan/FEATURE-393D.md` — statuses.

## Deviations & follow-ups

- **Deviation — the *Installation* section moved to PHASE03.** The plan had this phase write the
  whole of `RELEASENOTES.md`, and a first draft included an *Installation* section describing
  `packaging/linux/install.sh`. That script does not exist until PHASE02, so this commit would
  have shipped release notes pointing at a file the same commit does not contain. The section is
  written in PHASE03 instead, next to the README's install documentation, where both can be
  checked against what the script actually does.
- **Finding that changes PHASE02's publish command.** A plain `dotnet publish -c Release` of this
  app produces **575 MB**: with no RID, the `runtimes/` tree carries SkiaSharp and HarfBuzz natives
  for *every* platform, and the three Windows RIDs alone are 356 MB. Publishing RID-specific but
  still framework-dependent — `-r linux-x64 --self-contained false` — flattens the natives beside
  the assemblies and produces **35 MB**. PHASE02's installer must pass a RID; the plan's step text
  says only "publishes in Release", so the deviation is recorded there when it is built.
- **No test pins the version**, deliberately. `SettingsPageViewModel.Version` falls back to the
  literal `"1.0.0"` when the assembly reports none, so any test comparing the card against the
  assembly is a tautology, and a test asserting the literal `1.0.0` would have to be edited on
  every future bump. The version was verified by reading the built assemblies instead (below).
- **Follow-up: a Windows MSI profile.** `dotnet-release` offers one for apps; it was declined for
  this release because the release is explicitly about Linux/KDE distribution and there is no
  Windows `bin\Release` tree to point a profile at. When a Windows release is cut, generate the
  first profile then — its `upgradeCode` must be created once and reused verbatim afterwards.
- **Follow-up: no `SECURITY.md`.** The repository has no remote and publishes no package, so a
  vulnerability-reporting policy would point at nothing.
- **Line endings:** nothing to report.

## Redistribution check

The release distributes binaries rather than source, so what the published tree actually ships was
checked. Every runtime dependency is MIT, and redistribution is permitted with attribution:

| Shipped assembly/native | License |
|---|---|
| `Avalonia.*` (Base, Controls, Desktop, Skia, X11, Win32, Native, Themes.Fluent, Fonts.Inter, FreeDesktop, …) | MIT |
| `SkiaSharp` + `libSkiaSharp.so` | MIT (bundling Skia, BSD-3-Clause) |
| `HarfBuzzSharp` + `libHarfBuzzSharp.so` | MIT |
| `CommunityToolkit.Mvvm` | MIT |
| `Microsoft.Extensions.*` (Hosting, DI, Configuration, Logging, Options, Primitives) | MIT |
| `Tmds.DBus.Protocol`, `MicroCom.Runtime`, `System.Diagnostics.EventLog` | MIT |
| `BouncyCastle.Cryptography` (transitive, via `Enigma.Core`) | MIT |
| `Enigma.Avalonia.Desktop`, `Enigma.Core`, `Enigma.Icons`, `Enigma.Icons.Avalonia`, `Enigma.Icons.Phosphor` | MIT (each ships its own `LICENSE.md`) |

Read from each package's `.nuspec` / packed `LICENSE.md` in the local NuGet cache, not from
memory. The application itself is MIT (`LICENSE.md`).

`AvaloniaUI.DiagnosticsSupport` is Debug-only (`IncludeAssets=None` / `PrivateAssets=All` outside
Debug) and `xunit.v3` is test-only, so neither is redistributed.

## Build/test evidence

```
dotnet build Enigma.Tasks.slnx -c Release      Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test  --solution Enigma.Tasks.slnx -c Release
                                               total: 221  failed: 0  succeeded: 221  skipped: 0
```

The version was verified in the built artefacts rather than assumed: both
`Enigma.Tasks.App.dll` and `Enigma.Tasks.Core.dll` carry `1.0.0` (informational version
`1.0.0+ff22086…`, the source-revision suffix .NET adds). `GetName().Version.ToString(3)` therefore
yields `"1.0.0"` and the About card no longer relies on its fallback.

A publish was run into a scratch directory to measure the install payload (575 MB without a RID,
35 MB with `-r linux-x64 --self-contained false`) and then deleted. Nothing was packed and nothing
was pushed.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Write the *Installation* section now or in PHASE03? | PHASE03 | This commit does not contain the installer, and release notes that link to a file the same commit lacks are wrong at the moment they are written. |
| Pin the version with a test? | No | Every available assertion is either a tautology against the fallback or a literal that must be edited on each bump. Verified against the built assemblies instead, and the verification is recorded here. |
| How far to take the redistribution check? | Every assembly in an actual publish output | The release ships binaries. Listing the direct `PackageReference`s would have missed `SkiaSharp`, `HarfBuzzSharp`, `Tmds.DBus.Protocol` and `BouncyCastle.Cryptography`, all of which are in the shipped tree. |
