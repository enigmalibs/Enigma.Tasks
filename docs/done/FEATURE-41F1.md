# FEATURE-41F1 — Import a file button

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-41f1-import-button`
**Run:** feature/2026-09-19-release-1-0-0

## Summary

The lists page's first toolbar button now reads **"Import a file…"** and carries the
`TrayArrowDown` glyph instead of `FolderOpen`. The command behind it was already called
`ImportFileCommand`; only the words and the picture still described the old mental model, in which
the button looked like it would show you the workspace folder rather than copy a file into it.

The rename went through the constants rather than their values alone, so the dialog the button
opens is titled "Import a list" too — a tooltip saying *Import* that opens a window saying *Open*
would have moved the confusion one step along instead of removing it.

## Files/modules touched

**Modified**

- `src/Enigma.Tasks.App/Resources/Strings.cs` — `OpenFile` → `ImportFile` (`"Import a file…"`),
  `OpenFileTitle` → `ImportFileTitle` (`"Import a list"`), with a remark recording why the verb
  changed.
- `src/Enigma.Tasks.App/Services/FilePicker.cs` — follows the `ImportFileTitle` rename.
- `src/Enigma.Tasks.App/Views/Pages/ListsPageView.axaml` — `ToolTip.Tip` and
  `AutomationProperties.Name` point at `Strings.ImportFile`; icon `Kind` `FolderOpen` →
  `TrayArrowDown`.
- `README.md` — the keyboard table's `Ctrl+O` row now reads "Import a file into your lists"
  (documentation sweep).
- `docs/roadmap.md`, `docs/plan/FEATURE-41F1.md` — statuses.

**Created**

- `tests/Enigma.Tasks.App.UnitTests/ListsPageViewTests.cs` — two tests pinning the button's
  accessible name, its tooltip, its glyph, and the dialog title.

## Deviations & follow-ups

- **No deviation from the plan.** Every step landed as written.
- The empty-state hint `Strings.ListsEmptyHint` still says "Create a list, or open a file saved
  from the web app." That sentence describes the workspace, not this button, and was declared out
  of scope in the plan. It reads correctly as it stands; if it is ever re-worded, "import" would
  now be the consistent verb.
- The only remaining `OpenFile` token in the solution is
  `IStorageProviderService.ShowOpenFileDialogAsync`, which belongs to `Enigma.Avalonia.Desktop`.
- **Line endings:** nothing to report — `.gitattributes` already pins `* text=auto eol=lf`, and the
  diff carries no CRLF churn.

## Build/test evidence

```
dotnet build Enigma.Tasks.slnx    Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test --solution Enigma.Tasks.slnx   total: 221  failed: 0  succeeded: 221  skipped: 0
```

219 tests before, 221 after — the two added here.

**The new test was proved to have teeth** rather than assumed to: reverting the XAML to
`Kind="FolderOpen"` and re-running the class produced

```
failed ListsPageViewTests.TheImportButtonSaysImportAndCarriesAnImportGlyph
  Expected: TrayArrowDown
  Actual:   FolderOpen
```

after which the glyph was restored and the full suite re-run green. This mattered because
`Icon.Render` never throws — a wrong `Kind` paints a different picture in silence, and a test that
cannot fail would have documented nothing.

`IconScaleTests.EveryIconOnAPageTakesAScaleSize` passes unchanged: the button kept
`IconSizeMedium`, so the page still declares `[16, 20, 20, 20, 20, 48]`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where to assert the glyph? | A new `ListsPageViewTests` class | `IconScaleTests` is about the size scale and `ShellRenderTests` about the window coming up; a third concern — what a specific button says and shows — deserved its own file rather than a tenant in either. |
| How to find the button? | `Single()` on the accessible name | It asserts uniqueness as a side effect: two buttons claiming the same accessible name would be an accessibility bug, and this fails on it instead of picking the first. |
| Assert the literal string as well as the constant? | Yes | `Assert.Equal(Strings.ImportFile, ToolTip.GetTip(button))` alone would still pass if the constant were changed to anything at all. One assertion pins the wording; the other pins that the button uses it. |
