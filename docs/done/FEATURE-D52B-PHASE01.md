# FEATURE-D52B-PHASE01 — Core messages & default names

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-d52b-phase01-core-messages`
**Run:** feature/2026-09-19-english-ui-bigger-icons

## Summary

`Enigma.Tasks.Core` is a model library, but it is not a silent one: every validation failure,
every unreadable file and every settings warning it produces is shown to the user verbatim by the
App layer (`exception.Message`, `problem.Message`). All of it was French. It is now English.

Three kinds of string moved:

- **Diagnostics** — the eleven `ListValidationError` messages, the unreadable-JSON prefix, the
  "this text is not a list" Markdown message, both settings warnings, and the "no list folder is
  configured" `InvalidOperationException`.
- **Invented default names** — `ListSchema.DefaultListName`, `DefaultCategoryName` and
  `LooseCategoryName` (`New list`, `New category`, `Uncategorized`), `ListFileName.Fallback`
  (`list`), and the duplicate suffix `" (copy)"`.
- **Documentation that quotes the grammar** — `ListFormat.Markdown`'s XML comment now spells the
  shape as `# Title` / `## Category` / `- [ ] item`, matching the message the user is shown when
  an import fails.

**What deliberately did not move:** every `ListValidationError.Code`. `bad-json`,
`bad-schema-version`, `schema-too-new`, `bad-name`, `category-not-object`,
`category-name-missing`, `category-items-not-array`, `item-not-object`, `item-text-missing`,
`item-done-not-boolean`, `not-object`, `categories-missing` and `empty-markdown` are byte-identical
to before — they are a machine-readable contract, and only `Message` is interface.

**On the compatibility contract.** `ListSchema`'s `<remarks>` claimed all of its constants were the
contract with the Listes web app. That was true of `Version` and not of the three default names:
those are names this application *invents* for a list, a category or the Markdown "no heading"
bucket, and they are written into a file as ordinary text. A file carrying either application's
defaults opens unchanged in the other, and neither byte-for-byte fixture contains one. The remarks
now say exactly that, rather than over-claiming.

## Files touched

**Modified — `src/Enigma.Tasks.Core`**

- `Model/ListSchema.cs` — the three default names, and the `<remarks>` that framed them as part of
  the file format.
- `Workspace/ListFileName.cs` — `Fallback`.
- `Workspace/WorkspaceStore.cs` — the duplicate suffix and `EnsureRoot`'s exception message.
- `Serialization/ListValidator.cs` — eleven messages; codes and paths untouched.
- `Serialization/ListJsonSerializer.cs` — the `bad-json` message prefix.
- `Serialization/MarkdownListSerializer.cs` — the `empty-markdown` message, grammar included.
- `Serialization/ListFormat.cs` — the `Markdown` member's XML documentation.
- `Settings/SettingsService.cs` — the empty-file and unreadable-file warnings.

**Modified — tests**

- `Enigma.Tasks.Core.UnitTests`: `ListSchemaTests` (the fact is now
  `Defaults_AreTheInterfaceWording`), `ListFileNameTests`, `ListValidatorTests`,
  `ListJsonSerializerTests`, `MarkdownListSerializerTests`, `SettingsServiceTests`,
  `WorkspaceStoreTests`.
- `Enigma.Tasks.App.UnitTests`: `ListsPageViewModelTests.Duplicate_MakesASecondListWithItsOwnFile` —
  an App test asserting a **Core**-produced string (`(copie)` → `(copy)`, and the file name it
  slugs to), so it belongs with the string it asserts rather than with PHASE02.

**Modified — documentation (freshness sweep)**

- `README.md` — "items before the first heading land in *Sans catégorie*" → *Uncategorized*. The
  remaining French labels in the README (*Paramètres*, *Tout décocher*, *Exporter en Markdown*)
  name App-layer strings and are corrected in PHASE02, with the strings themselves.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Keep `ListSchema`'s "these are the compatibility contract" remarks? | Rewrite it | It was accurate for `Version` and inaccurate for the names; leaving it would have made the next reader think a rename broke interop |
| `"Sans catégorie"` → ? | `Uncategorized` | One word, the conventional English label for this bucket; "No category" reads like an error |
| `" (copie)"` → ? | `" (copy)"` | Keeps the duplicate's file name predictable (`voyage-copy.json`), which the store's slug test asserts |
| Quoting a JSON key in a message | Escaped double quotes — `The file has no "categories" array.` | The guillemets were a French typographic convention; double quotes are what an English error message uses |
| `ListFormat`'s XML comment | Translated | It quotes the same grammar the `empty-markdown` message shows the user; leaving it French would have made the two disagree |
| Where the App-layer `(copie)` assertion belongs | This phase | The string it asserts is Core's; splitting them would have left the suite red between the two commits |

## Deviations & follow-ups

- **No deviation from the plan.** All eight steps done as written.
- Two French assertions carried **no accented character** and so were invisible to the initial
  sweep (`"maximum pris en charge : 1"`, `"(copie)"`); the test run found both. Fix budget used:
  **1 of 3 cycles.**
- **Line endings:** nothing to recommend. `.gitattributes` already carries `* text=auto eol=lf`
  with explicit `*.cs text eol=lf`, and no touched file is CRLF — the diff is content only.
- **Follow-up (PHASE02):** the App layer still formats `« file » : message` inline in four places;
  those sentences are what wrap Core's now-English messages, so a user still sees French
  punctuation around an English error until PHASE02 lands.

## Build & test evidence

```
dotnet build Enigma.Tasks.slnx --no-incremental     0 Warning(s)  0 Error(s)
dotnet test  --solution Enigma.Tasks.slnx           total: 215  failed: 0  succeeded: 215
```

The warning count was read rather than inferred: `AVLN*` XAML warnings come from an MSBuild task
and are not promoted by `TreatWarningsAsErrors`, so a clean `Build succeeded` alone would not have
proved zero warnings. The build output carries no `AVLN` line.

Acceptance criteria: no French remains in any string Core returns, throws or reports (verified by
sweeping the project for French orthography and by reading every literal it holds); every
validation code is unchanged; the byte-for-byte JSON round-trip fixtures against the web app's own
export still pass.
