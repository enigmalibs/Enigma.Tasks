# FEATURE-D52B — English interface

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-d52b-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-09-19-english-ui-bigger-icons

## Objective

Put every word the application shows in front of a user into **English**. Today the interface is
French by design — `Strings`'s own `<remarks>` says so — and the request is to change that
decision. The translation covers both layers: the App layer's labels and notifications, **and**
the Core layer's error and warning messages, which surface verbatim in the InfoBar.

## Context & constraints

- **The wording already has a seam.** `src/Enigma.Tasks.App/Resources/Strings.cs` holds every
  fixed label and `Messages.cs` every sentence that takes a value. That is the file pair the
  original plan called "a one-file decision rather than a rewrite", and this item is the proof.
- **The seam leaks in four places**, all of which format `« file » : message` inline rather than
  through `Messages`: `ListActions.RefreshAsync`, `ListActions.ImportOneAsync`,
  `MainWindowViewModel.Describe` and `MainWindowViewModel.OnSaveFailed`. They are pulled back
  into `Messages` as part of the translation.
- **Core also speaks to the user.** `ListValidator`, `ListJsonSerializer`, `MarkdownListSerializer`,
  `SettingsService` and `WorkspaceStore` all build French sentences that the App layer shows
  unchanged (`exception.Message`, `problem.Message`). `ListSchema` and `ListFileName` hold the
  default names the app invents (`Nouvelle liste`, `Nouvelle catégorie`, `Sans catégorie`,
  `liste`), and `WorkspaceStore` appends `" (copie)"` when duplicating.
- **Compatibility is not at risk.** The byte-for-byte guarantee is about the JSON *format*, and
  the fixtures (`tests/**/Fixtures/liste-judith.{json,md}`) contain none of the invented default
  names. Lists already on disk keep the names stored in them — nothing is rewritten.
- **Validation error codes are an API, not UI.** `bad-json`, `schema-too-new`,
  `item-text-missing` and the rest stay exactly as they are; only `ListValidationError.Message`
  changes.
- Test data stays French where it is *data* (`Liste Judith`, `Vêtements`, `Zéro`, the fixture file
  names). Only assertions on strings the **application** produces are translated.
- No localization framework is introduced: the request is English, not multi-language.

## Decisions

| Area | Decision |
|---|---|
| Mechanism | The existing `Strings` / `Messages` static pair, values rewritten in English |
| Reach | App layer **and** Core layer user-facing messages; log messages are already English |
| Error codes | Unchanged — `ListValidationError.Code` is a stable contract |
| Invented default names | Translated (`New list`, `New category`, `Uncategorized`, `list`, `" (copy)"`) |
| Inline `« … » : …` strings | Moved into `Messages.FileProblem` / `Messages.MoreFiles` |
| Quotation marks | English double quotes `"…"` replace the French guillemets `« … »` |
| Tests | Each assertion moves in the same phase as the string it asserts |
| Splitting | Two phases, bottom-up: Core first, then App — the App phase depends on nothing Core changes, but reviewing them apart keeps each commit one layer |

## Phases

### PHASE01 — Core messages & default names

**Status:** DONE
**Branch:** `feature/feature-d52b-phase01-core-messages`

Translate everything `Enigma.Tasks.Core` puts in front of a user, and the default names it
invents.

**Steps**

1. `Model/ListSchema.cs` — `DefaultListName`, `DefaultCategoryName`, `LooseCategoryName`.
2. `Workspace/ListFileName.cs` — the `Fallback` slug.
3. `Workspace/WorkspaceStore.cs` — the duplicate suffix and the "no workspace folder" message.
4. `Serialization/ListValidator.cs` — every `ListValidationError` message (codes untouched).
5. `Serialization/ListJsonSerializer.cs` — the unreadable-JSON prefix.
6. `Serialization/MarkdownListSerializer.cs` — the "nothing that looks like a list" message,
   including the grammar it quotes.
7. `Settings/SettingsService.cs` — both warnings.
8. Update the Core suite's assertions on those strings: `ListSchemaTests`, `ListFileNameTests`,
   `ListValidatorTests`, `ListJsonSerializerTests`, `MarkdownListSerializerTests`,
   `SettingsServiceTests`, `WorkspaceStoreTests`.

**Acceptance criteria**

- No French remains in any string `Enigma.Tasks.Core` returns, throws or reports.
- Every `ListValidationError.Code` is byte-identical to before.
- The JSON written by `ListJsonSerializer` is unchanged — the round-trip fixtures still pass.
- Build clean (zero warnings, XAML warning count read) and the whole suite green.

### PHASE02 — App strings, messages & README

**Status:** TODO
**Branch:** `feature/feature-d52b-phase02-app-strings`

Translate the interface itself, and close the four leaks in the wording seam.

**Steps**

1. `Resources/Strings.cs` — every constant, and the `<remarks>` that explains the language choice.
2. `Resources/Messages.cs` — every sentence, including the plural forms of `ConfirmDeleteList`,
   `ConfirmDeleteCategory` and `Composition`, which must read naturally in English rather than
   transliterate the French.
3. Add `Messages.FileProblem(string fileName, string message)` and
   `Messages.MoreFiles(string head, int others)`; use them in `ListActions.RefreshAsync`,
   `ListActions.ImportOneAsync`, `MainWindowViewModel.Describe` and
   `MainWindowViewModel.OnSaveFailed`.
4. `ChecklistPageViewModel` — the one French comment that quotes a default category name.
5. Update the App suite's assertions: `CompositionRootTests`, `SettingsPageViewModelTests`,
   `ListsPageViewModelTests`, `ChecklistPageViewModelTests`, `MainWindowViewModelTests`.
6. Documentation sweep: `README.md` names French UI labels throughout (*Paramètres*,
   *Tout décocher*, *Exporter en Markdown*, *Sans catégorie*) — correct them to the new wording.

**Acceptance criteria**

- Every label, tooltip, `AutomationProperties.Name`, dialog, notification and placeholder the
  application renders is English.
- No view file needs editing: the XAML already binds `{x:Static res:Strings.…}` everywhere.
- The README describes the application as it now reads.
- Build clean (zero warnings) and the whole suite green.

## Out of scope

- A localization framework, a language setting, or `.resx` resources.
- Translating list content, fixtures, or test data that stands for a user's own list.
- Renaming the validation error codes.
- Line endings (recommendation only, per the house workflow).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How far does "translate everything" reach? | App **and** Core user-facing strings, with their tests | A half-translated app shows English labels and French errors — exactly the defect being reported, moved rather than fixed | App layer only (leaves every validation and file error French) |
| Introduce localization infrastructure? | No — keep `Strings` / `Messages`, change the values | The request is English, not multi-language; a run never adds infrastructure the prompt did not ask for, and the existing pair is already the single seam a future translation would touch | `.resx` + `IStringLocalizer` + satellite assemblies; a culture setting on the Paramètres page |
| Are `ListSchema`'s default names data or UI? | UI — translate them | They are names the *application* invents for a new list, a new category and the Markdown "no heading" bucket; they are never part of the file format, and no compatibility fixture contains one | Freezing them, which would leave "Sans catégorie" appearing inside an otherwise English app |
| Translate `ListValidationError.Code`? | No | The codes are a stable, machine-readable contract; only `Message` is shown | Anglicising the codes — churn with no user-visible gain and a broken contract |
| What about `ListFileName.Fallback = "liste"`? | Translate to `list` | It names a file for a list whose title has no usable characters; a French file name in an English app is the same defect in a smaller place | Leaving it (invisible until it happens, then wrong) |
| Guillemets or double quotes? | English double quotes | `« … »` is a French typographic convention, not a neutral one | Keeping the guillemets; using curly quotes (they read as decoration in a terminal-adjacent path column) |
| Where do the four inline `« file » : message` strings go? | Into `Messages` | It is the file that exists so a translation touches one place; leaving them inline reproduces the problem for the next translator | Translating them where they sit |
| One dev or two phases? | Two phases, Core then App | Each is one layer and one reviewable commit; the layers' test files do not overlap | One commit (two layers, ~15 files, one review); three phases (a separate "tests" commit would leave the suite red in between) |
| Order of the phases? | Core first | The App layer quotes Core's messages in its own notifications, so translating the quoted text first means no phase ever produces a mixed-language sentence | App first |
