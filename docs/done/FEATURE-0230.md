# FEATURE-0230 — Phone: names start with a capital

**Run:** feature/2026-12-25-capital-first-letter

## Summary

On the phone, the keyboard opens in capitals when a name is asked for: an item, a category, a list or a catalog, created
or renamed. After the first letter it goes back to lowercase, and shift turns the capital off. The application changes
nothing in what is typed.

## Files touched

- Created: tests — `CapitalLetterRenderTests.cs`
- Modified: `src/Enigma.Tasks.Mobile/Views/ShellView.axaml`, `Views/Pages/PickItemsPage.axaml`; `README.md`

## Decisions taken at build time

- The emulator was started with `-read-only`, so nothing of these checks stays in the virtual phone.
- Documentation sweep: the README's test count. Its *On Android* section does not describe how a name is typed.

## Deviations & follow-ups

- The prompt that asks for the person to share with has the capital too, as planned. It was not tried on the emulator,
  which has no remote database: it is the same box.

## Build/test evidence

- **Baseline of the run** (`dd9f989`): 0 warnings, 0 errors. 912 tests (Core 399, Desktop 231, Mobile 282), 911 passed,
  1 skipped (Windows only).
- After: 0 warnings, 0 errors. 915 tests (Mobile 285), 914 passed, the same 1 skipped. No fix cycle. Two of the three
  new tests failed before the change; the third says that the connection string and the password are as before.
- Emulator (API 36, Gboard), tapping the keys and never shift. 3.1.0 opens *Add an item* in lowercase
  (`initialCapsMode=0x0`); this build in capitals (`0x4000`). "socks" gives *Socks*, as an item and as a category;
  with shift turned off first, "ok" stays *ok*; renaming *Socks* to "ko" gives *Ko*.
