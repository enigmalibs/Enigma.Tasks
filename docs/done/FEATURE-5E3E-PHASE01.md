# FEATURE-5E3E-PHASE01 — Solution bootstrap & shared config

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase01-bootstrap`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The repository went from one `README.md` to a buildable .NET 10 solution with every root
artifact the house bootstrap checklist names, in its order: git hygiene files, the full C#
`.editorconfig`, solution-wide build defaults, Central Package Management, the SDK pin with
the Microsoft Testing Platform runner, the licence, the `.slnx`, the model library and its
xUnit v3 test project.

`Directory.Packages.props` already pins the **whole** coupled Avalonia set — Avalonia 12.1.1
with its Desktop/Fluent/Inter companions, `Enigma.Avalonia.Desktop` 1.0.0,
`Enigma.Icons.Avalonia` 1.0.0, `CommunityToolkit.Mvvm` 8.4.2 — plus the test packages, so the
later phases add `<PackageReference>` entries without ever touching a version. The versions
are the exact set `Enigma.GitClient` uses, which is the set `Enigma.Avalonia.Desktop` 1.0.0
was built against.

`ListSchema` is the first type of the model library: the schema version and the three default
names that are part of the file format the Listes web app defines.

## Files/modules touched

Created:

- `.gitignore`, `.gitattributes` (git-repo-hygiene templates, unmodified)
- `.editorconfig` (dotnet-solution-config template, unmodified)
- `Directory.Build.props` (template, placeholders filled: Josué Clément / 2026)
- `Directory.Packages.props` (written for this solution: hosting, the Avalonia set, tests)
- `global.json` — SDK 10.0.100 `latestFeature`, `test.runner: Microsoft.Testing.Platform`
- `LICENSE.md` (MIT, template, placeholders filled), `RELEASENOTES.md` (empty placeholder)
- `Enigma.Tasks.slnx` with `/src/` and `/tests/` folders
- `src/Enigma.Tasks.Core/Enigma.Tasks.Core.csproj`, `src/Enigma.Tasks.Core/Model/ListSchema.cs`
- `tests/Enigma.Tasks.Core.UnitTests/Enigma.Tasks.Core.UnitTests.csproj`,
  `tests/Enigma.Tasks.Core.UnitTests/ListSchemaTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md` (statuses).

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Which package versions? | The exact set `Enigma.GitClient` pins (Avalonia 12.1.1, Enigma.\* 1.0.0, CommunityToolkit.Mvvm 8.4.2, xunit.v3 4.0.1) | It is the set `Enigma.Avalonia.Desktop` 1.0.0 was built against, and all of it is already in the local NuGet cache — the build never needs the network |
| Pin the Avalonia packages now or in PHASE05? | Now, all of them | CPM is where a coupled ecosystem stays visibly coupled; adding half the set later invites a version bump of one package |
| Something in the library, or an empty project? | `ListSchema` | The schema version and the three default names are the root of the compatibility contract, and they give the smoke test something real to assert |
| `GenerateDocumentationFile` on the model library? | Yes | Matches the sibling app; under `TreatWarningsAsErrors` it makes an undocumented public member a build failure, which is the intent |

## Deviations & follow-ups

- No deviation from the plan.
- The test project's fixture copy-glob is `**/*.json` and `**/*.md` rather than the template's
  CSV/PEM/BIN set: those are the two formats this suite loads from disk, and PHASE02 commits
  the reference list in both.
- **Line endings:** the repository is LF throughout and `.gitattributes` now declares
  `* text=auto eol=lf`. Nothing needs renormalising today; if a CRLF file ever turns up,
  `git add --renormalize .` is the one command, and it is the user's to run.
- `README.md` is still its one-line placeholder; PHASE10 writes it.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 2, failed: 0** (net10.0|x64,
  Microsoft Testing Platform).
- Acceptance criteria: build clean ✔, suite green ✔, no `Version=` in any csproj ✔, no
  `LangVersion`/`Nullable`/`ImplicitUsings`/`TreatWarningsAsErrors` outside
  `Directory.Build.props` ✔.
