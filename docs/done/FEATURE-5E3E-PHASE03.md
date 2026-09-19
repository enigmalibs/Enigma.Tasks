# FEATURE-5E3E-PHASE03 — Markdown import/export

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase03-markdown`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The second text format is in: `MarkdownListSerializer` reads the `# Titre` / `## Catégorie` /
`- [ ] élément` shape as forgivingly as the web app does — `*` and `+` bullets, a missing
checkbox, `###`/`####` headings, CRLF and lone CR, prose around the list, items written before
any heading — and writes the one canonical form back, so a round trip tidies a hand-written
file up instead of preserving its quirks.

`ListTextReader` is what the paste box and the file drop will call: it looks at the first
character that matters, reads JSON when it is `{` and Markdown otherwise, and reports the JSON
problem rather than the Markdown one when a JSON payload is broken. `ListFormat` names the two
formats for the export commands PHASE06 will add.

## Files/modules touched

Created:

- `src/Enigma.Tasks.Core/Serialization/MarkdownListSerializer.cs`
- `src/Enigma.Tasks.Core/Serialization/ListTextReader.cs`
- `src/Enigma.Tasks.Core/Serialization/ListFormat.cs`
- `tests/Enigma.Tasks.Core.UnitTests/Fixtures/liste-judith.md` — the web app's own sample,
  committed verbatim
- `tests/Enigma.Tasks.Core.UnitTests/MarkdownListSerializerTests.cs`,
  `tests/Enigma.Tasks.Core.UnitTests/ListTextReaderTests.cs`

Modified: `tests/…/Infrastructure/TestLists.cs` (the Markdown fixture accessor),
`docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Which Markdown fixture? | The web app's own `samples/liste-judith.md`, unchanged | It is a real hand-written file, and asserting against a fixture this phase generated itself would prove nothing about the parser |
| How to prove Markdown loses nothing but identifiers? | A JSON → Markdown → parse test comparing the shape | The two fixtures are different vintages of the same list, so the honest statement is about the transformation, not about the two files matching |
| Regex or hand-rolled scanning? | `[GeneratedRegex]` source-generated patterns | Same two patterns as the web app, checked at compile time, with no startup cost or allocation per line |
| Where does the trailing newline go? | The canonical form ends with exactly one `\n` | That is what the web app's `lines.join('\n')` produces, and the committed sample confirms it |
| Detect the format by extension or by content? | By content | A `.txt` full of bullets and a JSON payload pasted out of a chat window both have to work; the extension is the least reliable signal available |

## Deviations & follow-ups

- **Deviation from the plan's acceptance criterion.** It read "`Parse(judithMarkdown)` yields
  the same 8 categories and item counts as the JSON fixture". The web app's Markdown sample is
  an *earlier vintage* of the same list — 8 categories and 87 items (16/13/6/10/4/18/13/7),
  against the JSON's 94 (18/13/6/13/4/18/14/8) — because items were added in the app after the
  Markdown was written. Asserting equality between the two files would have meant editing a
  reference file to fit a test. The criterion is met in the form that is actually meaningful:
  the Markdown fixture parses to its own exact counts, and a separate test takes the JSON
  fixture through Markdown and back and asserts the shape survives.
- `MarkdownListSerializer.Parse` throws on `null` and on empty text, with the web app's
  `empty-markdown` message — the paste dialog in PHASE06 will show it as-is.
- No line-ending action taken: the parser accepts CRLF and lone CR on input and always writes
  `\n`, which is a format requirement, not a repository one.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 88, failed: 0** (26 new). No fix
  cycle was needed.
- Acceptance criteria: reference Markdown parses to its 8 categories and exact counts ✔ ·
  `Write(Parse(md))` reproduces the file exactly and a second round trip is idempotent ✔ ·
  tolerance covered for CRLF, lone CR, `*`/`+` bullets, missing checkbox, `###`/`####`
  headings, prose, headingless category, second title, empty bullet ✔ · zero warnings ✔.
