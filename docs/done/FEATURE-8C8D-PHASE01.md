# FEATURE-8C8D-PHASE01 — Keep typed text above the keyboard

**Run:** feature/2026-12-25-phone-tabs-french

## Summary

When the on-screen keyboard opens, the dialog is centred in what is left of the screen, the pages end where the
keyboard starts, and the box being typed in is scrolled into view. The tab bar stays where it is, behind the keyboard.

## Files touched

- Created: `src/Enigma.Tasks.Mobile/Views/KeyboardInsets.cs`; tests — `KeyboardInsetsTests.cs`, `KeyboardRenderTests.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `Views/ShellView.axaml`, `ShellView.axaml.cs`, `Navigation/ShellTabbedPage.cs`;
  `README.md`

## Decisions taken at build time

- The insets are read again on each event of the keyboard, of the safe area and of the view's size. From Android 12, a
  keyboard that changes height without sliding only shows in the second one.
- The dialog scrolls: on a phone held sideways the keyboard leaves less height than a prompt needs. Its box is shown,
  and the keyboard's ✓ confirms.
- The insets now pad the scrim instead of the layer it is in: it covers the whole window, so nothing lights up under a
  keyboard that is still sliding in.
- Documentation sweep: the README's test count.

## Deviations & follow-ups

- Back while the *New list* menu is open leaves the application: a menu is on no stack.

## Build/test evidence

- Baseline of the run: see `FEATURE-AB63-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 877 (Core 387, Desktop 222, Mobile 268), 876 passed, the same 1 skipped. No
  fix cycle. The headless platform has no keyboard: the render tests say where it is.
- Emulator (API 36, Gboard), upright and sideways: the *New list* prompt and the last box of the Remote database form
  are whole above the keyboard while typing, and closing it puts everything back. The other two boxes: render tests.
