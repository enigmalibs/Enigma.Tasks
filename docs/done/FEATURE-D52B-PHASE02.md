# FEATURE-D52B-PHASE02 — App strings, messages & README

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-d52b-phase02-app-strings`
**Run:** feature/2026-09-19-english-ui-bigger-icons

## Summary

The interface itself is now English: every label, tooltip, accessible name, dialog title, button,
placeholder and notification. **No view file was edited** — the XAML already binds
`{x:Static res:Strings.…}` everywhere, which is exactly what the original design was for, and the
change is 130-odd constant values plus two new helpers.

Three things worth a reviewer's attention:

- **The rail no longer says "Liste" next to "Listes".** In French the two pages were one letter
  apart; a literal translation would have put *List* beside *Lists* in a 96-pixel rail. The open
  list's page is now **Checklist** (the name its view, ViewModel and `ShellPage` member already
  carry) and the library stays **Lists**.
- **The wording seam is closed.** Four places formatted `« file » : message` with an inline
  interpolated string rather than going through `Messages` — the exact way a French fragment
  survives a translation of everything else. They now call `Messages.FileProblem`, and
  `MainWindowViewModel.Describe`'s "(et N autre(s) fichier(s))" calls `Messages.MoreFiles`.
- **Plurals are English plurals, not transliterated French ones.** French pluralises on `> 1`
  (`0 catégorie`), English on `!= 1` (`0 categories`). `Composition` now reads
  `1 category · 1 item` / `8 categories · 94 items`, and `MoreFiles` says *1 more file* /
  *3 more files* instead of the French-style *autre(s) fichier(s)*.

## Files touched

**Modified — `src/Enigma.Tasks.App`**

- `Resources/Strings.cs` — every constant value, and the `<remarks>` that used to explain why the
  interface was French. Constant **names** are unchanged, which is why no XAML moved.
- `Resources/Messages.cs` — every sentence, plus two new members: `FileProblem(fileName, message)`
  and `MoreFiles(head, others)`.
- `Services/ListActions.cs` — `RefreshAsync` and `ImportOneAsync` now report through
  `Messages.FileProblem`.
- `ViewModels/MainWindowViewModel.cs` — `Describe` and `OnSaveFailed` likewise; the local
  `CultureInfo` formatting they did by hand moved into `Messages` with the sentence.
- `ViewModels/Pages/ChecklistPageViewModel.cs` — the one comment quoting a default category name.

**Modified — tests (`tests/Enigma.Tasks.App.UnitTests`)**

`CompositionRootTests`, `SettingsPageViewModelTests`, `ListsPageViewModelTests`,
`ChecklistPageViewModelTests`, `MainWindowViewModelTests`, and a quoted example in a
`UiThreadAffinityTests` comment.

**Modified — documentation (freshness sweep)**

- `README.md` — *Paramètres* → **Settings**, *Tout décocher* → *Untick everything*,
  *Exporter en Markdown* → *Export as Markdown*. The web app is still called *Listes*, because
  that is its name.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| `PageChecklist`: *List* or *Checklist*? | **Checklist** | *List* beside *Lists* in the rail is a reading hazard the French pair did not have; *Checklist* is the name the page already carries in code |
| `AppName` | **Lists** | It is the product name the window title shows; the *Listes* web app keeps its own name where the README and the format card refer to it |
| Straight `"` or typographic `“ ”` for quoting names? | Straight `"` | `Messages.FileProblem` wraps Core's messages, which quote JSON keys with straight quotes — one sentence with two quoting conventions reads as a bug. Straight quotes also survive a copy-paste into a search box or a bug report |
| Keep the French `> 1` plural rule? | No — `!= 1` | `0 catégorie` is right in French and `0 category` is wrong in English; the rule had to move with the words |
| `SaveFailedTitle`: *Could not save* or *Save failed*? | **Save failed** | Matches the three sibling titles (*Import failed*, *Export failed*, *Delete failed*), which is what makes a notification recognisable at a glance |
| Translate the fixture lists (`Liste Judith`, `Habits`, `Chaussettes`)? | No | That is a user's list, not the application; and the JSON fixture is the byte-for-byte compatibility reference against the web app's own export |
| Add `FileProblem`/`MoreFiles` to `Messages`, or translate in place? | Add them | The file exists so a translation touches one place; four inline sentences are four future misses |

## Deviations & follow-ups

- **No deviation from the plan.** All six steps done as written, and the plan's prediction held:
  not one `.axaml` file needed editing.
- French literals **without an accented character** were again what the initial sweep missed —
  `"Modifier la liste"`, `"Terminer les modifications"`, `"Aucune liste ouverte"`, `"Liste"`,
  `"Listes"`, `"Supprimer cette liste ?"`, `"nouvelle-liste.json"`, `"2 listes"`. The test suite
  found all of them. Fix budget used: **2 of 3 cycles.**
- **Line endings:** nothing to recommend — `.gitattributes` already pins LF and no touched file is
  CRLF.
- **Follow-up, not taken:** `Strings` is now a single-language table again, in English instead of
  French. If a second language is ever wanted, this is still the one file to replace — but it
  would want `.resx` and an `IStringLocalizer`, which is a feature, not a translation.

## Build & test evidence

```
dotnet build Enigma.Tasks.slnx --no-incremental     0 Warning(s)  0 Error(s)
dotnet test  --solution Enigma.Tasks.slnx           total: 215  failed: 0  succeeded: 215
```

No `AVLN` line in the build output — read rather than inferred, since XAML warnings from the
MSBuild task are not promoted by `TreatWarningsAsErrors`. `ShellRenderTests` builds and renders the
real window, so the translated labels are proven to lay out rather than only to compile.

Acceptance criteria: every rendered string is English (verified by sweeping both projects for
French orthography and by reading `Strings` and `Messages` end to end); no view file changed; the
README describes the application as it now reads.
