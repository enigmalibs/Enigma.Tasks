# FEATURE-79FE — Larger icon buttons

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-79fe-icon-scale`
**Run:** feature/2026-09-19-english-ui-bigger-icons

## Objective

The icon-only buttons are too small to read and too small to hit. Give the application **one**
icon size scale instead of five ad-hoc numbers, move every glyph up a step, and give the two
icon-button styles a real minimum target so the button grows with its glyph.

## Context & constraints

- Icons come from `Enigma.Icons.Avalonia` as `<ei:Icon Kind="…" Size="…">`. The control's
  `Size` default is **16**; every use in this application sets it explicitly, at **13, 14, 16, 18
  or 40**, chosen per site. The 13–14 px ones — the per-row and per-card rename / move / delete
  buttons, the drag grips, the menu-flyout icons — are the ones being complained about.
- `Themes/Styles.axaml` owns the two icon-button styles. `Button.toolbar` is
  `Padding="8,5"` with **no minimum size**, so its hit target is whatever the glyph measures plus
  the padding: a 13 px glyph yields a 29 × 23 button. `ToggleButton.segment` is the same shape.
- `Border.draghandle` is `Padding="6,4"` around a 13–14 px grip.
- **`Foreground` inherits** on `ei:Icon` (it re-owns `TextElement.ForegroundProperty`), so the
  existing hover/disabled/theme behaviour survives a size change with no binding work.
- **`AVLN*` XAML warnings are emitted by an MSBuild task and are not promoted by
  `TreatWarningsAsErrors`** — the warning count has to be read, not inferred from
  `Build succeeded`.
- The window's `MinWidth` is 640. The checklist header strip carries the widest toolbar (progress
  text + six buttons + the edit toggle), so it is the layout the bigger targets have to survive.

## Decisions

| Area | Decision |
|---|---|
| Where the scale lives | `Themes/Styles.axaml`, as `<Styles.Resources>` doubles beside the styles that consume them |
| Keys | `IconSizeSmall` 16 · `IconSizeMedium` 20 · `IconSizeLarge` 24 · `IconSizeEmptyState` 48 |
| How views use it | `Size="{StaticResource IconSizeMedium}"` — greppable, and the next icon has an obvious size to pick |
| Button target | `Button.toolbar` and `ToggleButton.segment` get `MinWidth`/`MinHeight` **36** and centred content |
| Not done | No global `<Style Selector="ei|Icon">` default — a local `Size` in a view wins over a style setter, so the two mechanisms would silently disagree |

## Steps

1. `Themes/Styles.axaml` — add a `<Styles.Resources>` dictionary with the four `x:Double` keys,
   documented with what each step is for.
2. Same file — `Button.toolbar` and `ToggleButton.segment`: `MinWidth="36"`, `MinHeight="36"`,
   `HorizontalContentAlignment`/`VerticalContentAlignment` `Center`, padding trimmed to `6` so the
   minimum governs rather than fights the padding. `Border.draghandle` padding to `6,6`.
3. `Views/Pages/ChecklistPageView.axaml` — every `Size=` to a scale key: header toolbar and edit
   toggle → Medium; card and row action buttons, both drag grips, the fold caret, the per-category
   check/uncheck and quick-add buttons → Medium; the completed-category tick → Medium; the
   empty-state glyph → EmptyState.
4. `Views/Pages/ListsPageView.axaml` — page toolbar → Medium; the accent button's inline `+` →
   Small; the card overflow `⋮` → Large; menu-flyout icons → Small; empty-state glyph →
   EmptyState.
5. `Views/Pages/SettingsPageView.axaml` — the inline glyph on *Open folder* → Small.
6. Build, read the XAML warning count, and run the suite — `ShellRenderTests` builds and renders
   the real window at 1100 × 800, which is what proves the resource keys resolve and the layout
   still measures.

## Acceptance criteria

- No `ei:Icon` in the application carries a literal `Size`; every one references a scale key.
- No glyph is smaller than 16, and no icon-only button is smaller than 36 × 36.
- `ShellRenderTests.TheWindowShowsTheRailAndPaintsAFrame` still renders a frame — the keys resolve
  at runtime, not only at compile time.
- The checklist header still lays out at the window's 640 px minimum width.
- Build clean with **zero warnings, XAML warnings included**, and the whole suite green.

## Out of scope

- A wider density or spacing pass (card padding, row heights, font sizes).
- Changing which icon a command uses, or its weight.
- The `IconData` geometries on the settings cards — `SettingsCard` sizes those itself.
- Line endings (recommendation only, per the house workflow).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Bump each `Size=` by hand, or introduce a scale? | A named scale in one file | Five arbitrary numbers across three views is what produced 13, 14, 16 and 18 for the same kind of control; a scale makes the next icon's size a lookup rather than a guess | Hand-bumping each literal (fixes today, re-earns the problem tomorrow) |
| Where does the scale live? | `Themes/Styles.axaml`, in `<Styles.Resources>` | It is a presentation constant, and it sits beside the two styles that depend on it; `App.axaml`'s resources are reserved for the merged theme dictionaries | `App.axaml` `Application.Resources`; a C# constants class (unreachable from XAML without a converter) |
| A house `<Style Selector="ei|Icon">` default instead of per-site keys? | No | A locally-set `Size` in a view beats a style setter, so every view would still need editing *and* the style would look authoritative while being dead | Styling `ei|Icon` with `Classes` variants — more markup churn for the same result |
| Glyph only, or the button too? | Both | The complaint is legibility **and** target size; a 20 px glyph in an unpadded button is still a cramped control. 36 × 36 is the conventional desktop minimum and fits the 36 px checklist row | Glyph only; a full density pass (gold-plating) |
| How big is "bigger"? | One step each: 13/14 → 20, 16 → 20, 18 → 24, 40 → 48; menu and inline-label glyphs → 16 | Keeps the optical hierarchy (an overflow affordance still reads larger than a row action) while ending the 13-vs-14-vs-16 noise | A flat "everything 24" (breaks the hierarchy, overflows the header at 640 px) |
| Add a test asserting the sizes? | No | It would assert the constant against itself; the value of the existing render test is that the keys *resolve* and the window still lays out, which it already covers | A new XAML-measurement test (new test shape, no defect it could catch) |
| One dev or several? | One | One theme file and three views, all expressing a single decision | Splitting per view, which would leave the application visibly inconsistent between commits |
