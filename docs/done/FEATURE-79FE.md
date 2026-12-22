# FEATURE-79FE — Larger icon buttons

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-79fe-icon-scale`
**Run:** feature/2026-09-19-english-ui-bigger-icons

## Summary

The icon-only buttons were small in two separate ways, and both are fixed.

**The glyphs.** Twenty-seven `ei:Icon` uses across three views carried a size written at the call
site — 13, 14, 16, 18 or 40, picked per site, so the same kind of control came out a different
size depending on which view it lived in. They now all reference one of four named doubles
declared once in `Themes/Styles.axaml`:

| Key | Size | What takes it |
|---|---|---|
| `IconSizeSmall` | 16 | A glyph beside a label: menu entries, the `+` on *New list*, *Open the folder* |
| `IconSizeMedium` | 20 | The standard — every icon-only button, both drag grips, the fold caret, the completed-category tick |
| `IconSizeLarge` | 24 | The list card's overflow `⋮`, which has to read as more than the row actions |
| `IconSizeEmptyState` | 48 | The glyph an empty page is built around |

The smallest glyph in the application is now 16 (it was 13), and the one a row action shows went
from 13–14 to 20.

**The buttons.** `Button.toolbar` and `ToggleButton.segment` had padding and no minimum, so an
icon-only button's target was whatever its glyph happened to measure: a 13-pixel grip in `8,5` of
padding is a 29 × 23 target. Both now take `MinWidth`/`MinHeight` from `IconButtonSize` (36) with
centred content, which is the conventional desktop minimum and matches the 36-pixel checklist row
they sit beside. `Border.draghandle`'s padding is square too, so the grip no longer sits in a
letterbox.

## Files touched

**Modified**

- `src/Enigma.Tasks.App/Themes/Styles.axaml` — the `<Styles.Resources>` scale; `Button.toolbar`
  and `ToggleButton.segment` gain the 36 × 36 minimum, centred content and square `6` padding;
  `Border.draghandle` padding `6,4` → `6`.
- `src/Enigma.Tasks.App/Views/Pages/ChecklistPageView.axaml` — 20 icons onto the scale.
- `src/Enigma.Tasks.App/Views/Pages/ListsPageView.axaml` — 12 icons onto the scale.
- `src/Enigma.Tasks.App/Views/Pages/SettingsPageView.axaml` — 1 icon onto the scale.

**Added**

- `tests/Enigma.Tasks.App.UnitTests/IconScaleTests.cs` — see *Deviations*.

**Modified — documentation (freshness sweep)**

- `README.md` — the test count in *Working on it* (215 → 219). Nothing else in the README
  describes icon sizing; the accessibility sentence ("every icon-only button carries an accessible
  name") is still true and untouched.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Does the scale belong in `Styles.axaml` or `App.axaml`? | `Styles.axaml`, in `<Styles.Resources>` | Verified to resolve from views; it sits beside the two styles that consume it, and `App.axaml`'s resources stay the place where theme dictionaries are merged |
| Should `MinWidth`/`MinHeight` be a key or a literal? | A key (`IconButtonSize`) | The two styles have to agree, and a toolbar where the toggle is a different square from the buttons beside it is the defect this item is about |
| Padding `8,5` or square `6`? | Square `6` | With a minimum in place the padding no longer sets the size; an asymmetric padding only tilts the glyph off centre |
| Make `CheckBox.row`'s `MinHeight` reference `IconButtonSize` too? | No | It is 36 for its own reason (a comfortable row), not because an icon button is 36; tying them would make one change move the other |
| The overflow `⋮` at 20 like everything else? | No — 24 | It opens a menu rather than performing an action, and the hierarchy between "this does something" and "there is more here" is worth a step |
| Empty-state glyphs 40 → 48 | Yes | They are the one thing on an otherwise empty page, and 40 beside a 20-pixel toolbar had stopped reading as a different register |

## Deviations & follow-ups

- **One deviation, and it matters.** The plan said no test was needed because
  `ShellRenderTests` already proved the keys resolve. **That was wrong, and it was checked rather
  than assumed:** with a deliberately misspelled key (`IconSizeNonsense`) in
  `ChecklistPageView.axaml`, the build reported **0 warnings, 0 errors** and all **215** tests
  passed. An unresolved `{StaticResource}` in Avalonia is silent — the property simply keeps its
  default, so the icon would have rendered at `Icon`'s own 16 instead of 20 and nothing would have
  said so.

  So `IconScaleTests` was added: it asserts the five keys resolve to their documented values, and
  that each page view, shown in a **640 × 480** window (the shell's own minimum) and laid out,
  renders exactly the icon sizes the scale calls for. Re-run against the misspelled key it fails
  with `Expected: [20, 20, …] Actual: [16, 20, …]`; with the key restored, green. The 640-wide
  window also covers the plan's "still lays out at the minimum width" criterion, which nothing
  else tested.

  The four new tests are why the suite is 219 rather than 215.

- Icons inside an `ItemsControl` item template — a list card's overflow menu, a row's rename /
  move / delete buttons — are not reachable from an empty page, so the test covers the sizes the
  pages declare, not those. They are on the same scale keys, and the build would fail on a
  mistyped *name*; only a mistyped *key* would slip through, on those icons alone.
- **Line endings:** nothing to recommend — `.gitattributes` pins LF and no touched file is CRLF.
- **Follow-up, not taken:** `Border.card`'s `16`, `Button.accent`'s `14,6` and the various
  `Spacing` values are still literals. A density scale for spacing would be the same idea applied
  to a different axis, and is a separate piece of work.

## Build & test evidence

```
dotnet build Enigma.Tasks.slnx --no-incremental     0 Warning(s)  0 Error(s)   (no AVLN line)
dotnet test  --solution Enigma.Tasks.slnx           total: 219  failed: 0  succeeded: 219
```

Acceptance criteria: no `ei:Icon` in the application carries a literal `Size`
(`grep -rn 'Size="[0-9]' src/**/Views` returns only `FontSize` and the rail's `PaneSize`); no
glyph is below 16 and no icon-only button below 36 × 36; the keys resolve **at runtime** —
asserted, not inferred; and all three pages lay out in a 640-wide window.
