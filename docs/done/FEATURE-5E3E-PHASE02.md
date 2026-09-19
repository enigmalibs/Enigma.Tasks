# FEATURE-5E3E-PHASE02 — Core model, validation & JSON compatibility

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase02-core-model`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

`Enigma.Tasks.Core` now holds the whole model layer, ported rule for rule from the Listes web
app's `js/core.js`, and the serializer that makes the compatibility claim testable.

- **Model** — `TaskItem`, `TaskCategory`, `TaskList`, `ListProgress` (a `readonly record
  struct` that counts a list or a category), and `ListRemoval` with its `CategoryRemoval` /
  `ItemRemoval` cases, which is what an undo will be built on.
- **Identity** — `IListIdGenerator` / `ListIdGenerator`, producing identifiers shaped exactly
  like the web app's (`i-mtzxeu79-3-9zk2`: prefix, base-36 time, base-36 counter, base-36
  random tail), so a file cannot be told apart by which program wrote it.
- **Operations** — `ListOperations`: create, rename, add, remove, restore, toggle,
  `SetAllDone`, and the six move methods, including the drop-slot convention and the
  neighbour-hopping `MoveItemBy` that lets two buttons move an item anywhere in the list.
- **Serialization** — `ListValidator` (the web app's eleven error codes and its French
  messages, over the raw `JsonElement`), `ListValidationError` / `ListValidationResult` /
  `ListValidationException`, and `ListJsonSerializer`.

**The contract holds**: `Serialize(Deserialize(liste-judith.json))` is byte-identical to the
file the web app exported.

## Files/modules touched

Created in `src/Enigma.Tasks.Core/`:

- `Model/TaskItem.cs`, `Model/TaskCategory.cs`, `Model/TaskList.cs`, `Model/ListProgress.cs`,
  `Model/ListRemoval.cs`
- `Identity/IListIdGenerator.cs`, `Identity/ListIdGenerator.cs`
- `Operations/ListOperations.cs`, `Operations/ItemLocation.cs`
- `Serialization/ListValidationError.cs`, `ListValidationResult.cs`,
  `ListValidationException.cs`, `ListValidator.cs`, `ListJsonSerializer.cs`

Created in `tests/Enigma.Tasks.Core.UnitTests/`:

- `Fixtures/liste-judith.json` — the reference export, committed verbatim
- `Infrastructure/SequentialIdGenerator.cs`, `Infrastructure/TestLists.cs`
- `ListJsonSerializerTests.cs`, `ListValidatorTests.cs`, `ListOperationsTests.cs`,
  `ListProgressTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md` (statuses).

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How is byte-identical output actually obtained? | `Utf8JsonWriter` with `IndentSize = 2`, `NewLine = "\n"` and `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` | The default encoder escapes every accent as `\uXXXX` and the default newline follows the platform — either one would make a Windows save look like a full-file change in the web app's diff |
| Validate a DTO or the raw JSON? | The raw `JsonElement` | Half the error vocabulary is about shapes a typed deserialiser silently coerces: a category that is a string, an `items` that is an object, a `done` that is the text `"true"` |
| Is the schema version part of the model? | No — it belongs to the file | The model is always "the current version"; the version is checked on read and written on save, and a `TaskList` carrying a stale number would be a second source of truth |
| Mutable model or immutable records? | Mutable classes | A checklist is edited in place, and the UI binds straight to it; immutability would mean rebuilding the tree on every tick for no gain |
| Static helpers or an injected service? | `ListOperations` is injected (it needs the id generator); its pure functions are `static` members of it | Follows dotnet-di-design: the generator holds a counter, so it cannot be static; the rest is stateless |
| French messages, in a model library? | Yes, verbatim from the web app | They are part of the compatibility surface — the same broken file gets the same explanation in both applications. If a second language is ever added, this is the one place to lift them from |
| Where does `ItemLocation` live? | Its own file in `Operations` | One public type per file; it is an operations concept, not a stored one |

## Deviations & follow-ups

- No deviation from the plan.
- `ListProgress.IsComplete` is an addition the plan did not name: the checklist page needs
  "this category is finished" and an empty category must not count as finished, which is a rule
  worth stating once in the model rather than in every ViewModel.
- The `bad-schema-version` check accepts any JSON number ≥ 1 and refuses `"1"` as a string —
  the web app's `typeof … !== 'number'` test, kept deliberately.
- **Line endings:** the sources are LF and `.gitattributes` normalises them; the JSON writer
  emits `\n` regardless of platform, which is a format requirement rather than a preference.
- Follow-up for PHASE04: `ListJsonSerializer.Serialize(list, Stream)` writes UTF-8 without a
  BOM; the workspace store must not wrap it in a `StreamWriter` that adds one.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 62, failed: 0** (60 new).
- One fix cycle was needed: `Clone_WithNewIds_SharesNoIdentifierWithTheOriginal` compared the
  serialised lists, which of course differ by exactly the identifiers the test is about; it now
  compares the shape and asserts the identifier sets are disjoint.
- Acceptance criteria: byte-exact round trip ✔ · 8 categories, 18/13/6/13/4/18/14/8 items ✔ ·
  every validation code covered, `schemaVersion: 2` refused, id-less payload accepted ✔ ·
  mutations, move bounds, cross-category moves, slot convention, undo and progress covered ✔ ·
  62 assertions-bearing tests, well over the 60 the plan asks for ✔.
