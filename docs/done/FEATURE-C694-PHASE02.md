# FEATURE-C694-PHASE02 — Android launcher icon

**Run:** bugfix/2026-12-24-icons-packaging-release

## Summary

The phone application has the final3 icon. On Android 8 and later it is an adaptive icon, the drawing on the dark tile
of the Enigma icons, so each launcher cuts it to its own shape. Android 7 gets the picture as it is.

## Files touched

- Created: `src/Enigma.Tasks.Android/Resources/drawable/icon.xml`, `drawable-anydpi-v26/icon.xml`
- Replaced: `Resources/drawable/icon.png` by `icon_foreground.png`
- Modified: `Resources/values/colors.xml`; `AppIconTests.cs`; `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- The plate is a colour of its own, `icon_background`, not `enigma_background`, which changes with the dark mode.
- Documentation sweep: the notes of 3.0.0 said "same icon" of the phone application; no longer.

## Deviations & follow-ups

- Not looked at on Android 7: `aapt2` shows that the package has the version for it.
- No themed (monochrome) icon, as planned: a launcher set to themed icons shows this one in its colours.

## Build/test evidence

- Baseline of the run: see `BUG-46AE.md`.
- Solution: 0 warnings, 0 errors. Tests: 832 (Core 387, Desktop 206, Mobile 239), 831 passed, the same 1 skipped. No
  fix cycle.
- `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors.
- `aapt2`: an icon for every density; `drawable/icon` in its two versions; `icon_background` is `#ff1e1f22`.
- Emulator (Pixel 6, API 36, changes not kept): installed over the 1.0.0 that was there, the application starts and
  shows its list; the launcher draws the whole icon on the dark plate, nothing cut by the round mask.
