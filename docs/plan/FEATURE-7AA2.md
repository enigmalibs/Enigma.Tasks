# FEATURE-7AA2 — Packages to their latest versions

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-7aa2-phaseNN-<slug>`, one per phase
**Run:** feature/2026-12-31-latest-packages

## Objective

Every NuGet package of the solution is at its latest stable version, `Enigma.Avalonia.Desktop` and
`Enigma.Avalonia.Mobile` first, and both applications behave as before, or better where a library now does better.

## Context & constraints

- Versions are in `Directory.Packages.props` alone (Central Package Management). Every release since 3.1 held these
  back "for a release of their own": this is it.
- Latest stable versions on nuget.org, 2026-12-31:

  | Package | From | To |
  |---|---|---|
  | `Avalonia`, `.Android`, `.Desktop`, `.Themes.Fluent`, `.Fonts.Inter`, `.Headless`, `.Skia` | 12.1.6 | 12.2.2 |
  | `Enigma.Avalonia.Desktop` | 1.0.0 | 1.4.0 |
  | `Enigma.Avalonia.Mobile` | 1.3.0 | 1.4.0 |
  | `Enigma.Icons.Avalonia` | 1.0.0 | 1.1.1 |
  | `Microsoft.Extensions.*` (4) | 10.0.15 | 11.0.1 |
  | `Microsoft.Data.Sqlite`, `System.Security.Cryptography.ProtectedData` | 10.0.16 | 11.0.1 |
  | `Npgsql` | 10.0.4 | 11.0.0 |
  | `xunit.v3` | 4.0.3 | 4.0.4 |

  Already the latest: `CommunityToolkit.Mvvm` 8.4.2, `AvaloniaUI.DiagnosticsSupport` 2.2.3,
  `Microsoft.Testing.Extensions.CodeCoverage` 18.12.0.
- **What changes in `Enigma.Avalonia.Desktop` 1.4.0 and touches this application:**
  - A dialog focuses its main button as it opens (`FocusMainButton`). `Dialogs.PromptAsync` and `PromptTextAsync` hold a
    text box that takes no focus of its own: *OK* would get it, and what is typed would go nowhere. In 1.0.0 nothing had
    the focus.
  - `IContentDialogService` shows one dialog after the other, where a second one used to replace the first.
    `Dialogs.ShowAsync` cancels with `HideAsync`, which closes the dialog on screen: for one that still waits for its
    turn, that is somebody else's. And the cancelled one would open afterwards.
  - The Dark colours of the info bar are softer. The rail opens the entry selected last.
- **What changes in `Npgsql` 11**: `Multiplexing` and `Write Coalescing Buffer Threshold Bytes` are not parameters any
  more. A test uses the first one.
- The Android application is outside the solution build: it is built by itself, in Release, for each phase.

## PHASE01 — Avalonia 12.2 and the Enigma controls

**Status:** DONE

1. The ten user-interface packages above, and the comments that name their versions (`Directory.Packages.props`,
   `Enigma.Tasks.Android.csproj`).
2. `Dialogs`: the text box of a prompt takes the focus, its text selected, as `ShellView` does on the phone.
3. `Dialogs`: a dialog cancelled before its turn never opens, and leaves the one on screen alone.
4. Whatever else the build and the suite find.

Acceptance criteria:

- Tests: a prompt has the focus in its box, text selected; a confirmation has it on *Cancel*; a dialog cancelled while
  it waits leaves the open one open, answers "dismissed", and never shows.
- Zero new warnings, `AVLN*` included; a green suite; the Android application builds in Release.

## PHASE02 — .NET 11 packages, Npgsql and xUnit

**Status:** TODO

1. The other eight packages above.
2. `PostgresDatabaseTests`: parameters that are each valid and contradict one another, without `Multiplexing`.
3. Whatever else the build and the suite find.

Acceptance criteria:

- `dotnet list package --outdated` finds nothing, and `--vulnerable --include-transitive` neither.
- Zero new warnings, a green suite, and the Android application builds in Release.

## Out of scope

- .NET 11 itself: the target frameworks, the SDK and the runtime stay at 10.
- What the libraries now offer and nobody asked for, such as `AccentPalette` or timed info bars.
- *Enter* in the box of a prompt, which does nothing, as before.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How far to go | The latest stable version of everything, majors included | "All the other nuget packages to latest version" | Staying on the 10.x packages |
| The target framework | `net10.0` | The 11.0 packages have `net10.0` assemblies, and the runtime of the users is not a package | Moving to .NET 11 |
| Phases | The user interface, then the rest | Avalonia and what is built on it move as one; the rest has nothing to do with it | One commit; one per package |
| A prompt under the new focus | Its box takes it, text selected | It is what a prompt is for, and what the phone does | `FocusMainButton = false` alone, as in 1.0.0: one more click to type |
| A confirmation under the new focus | Left to the library: it is on *Cancel*, its `DefaultButton` | *Enter* must not delete anything | Turning it off |
| A dialog cancelled before its turn | It never opens | Whoever asked has left | Letting it open, then closing it |
| A saved `Multiplexing=…` | No code; a line in the release notes | Nobody needs it here, `true` never worked, and the lists are kept until it is taken out | Dropping it in silence from what was saved |
