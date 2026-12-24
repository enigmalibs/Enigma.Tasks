# BUG-C71C — Phone: Settings cut off in portrait

## Summary

The phone's Lists page had five buttons in a bar that shows four at most: Settings, and the remote database behind it,
could only be reached in landscape. The bar now has **+**, Refresh and a **⋮** menu with Catalogs, Import lists and
Settings, and the database switch shows its label. Version 3.0.1.

## Files touched

- Created: `tests/Enigma.Tasks.Mobile.UnitTests/CommandBarRenderTests.cs`
- Modified: `src/Enigma.Tasks.Mobile/` — `Views/Pages/ListsPage.axaml`, `Views/Pages/SettingsPage.axaml`,
  `Resources/Strings.cs`; `tests/Enigma.Tasks.Mobile.UnitTests/` — `CatalogRenderTests.cs`,
  `RemoteDatabaseRenderTests.cs`, `ShellRenderTests.cs`; `Directory.Build.props`, `RELEASENOTES.md`, `README.md`,
  `docs/RELEASE-ANDROID.md`

## Deviations & follow-ups

- The label is above the switch, whose own text still says where the lists are.
- The `.apk` was built before the commit, from a copy without `.git`: its version is `3.0.1`, with no commit in it.
- The `.apk` is signed with this machine's debug key, as 3.0.0 was: back that key up (`FEATURE-2274.md`).
- The desktop's switch does not show its label either.
- With the remote database on and not set up, the Lists page says "No lists yet", which reads as if the phone's lists
  were gone. They come back when the switch is turned off.
- No connection to a real server was tried.

## Build/test evidence

- Baseline (`898c10d`), Release: 0 warnings, 0 errors. 848 tests (Core 387, Desktop 222, Mobile 239), 847 passed, 1
  skipped (Windows only).
- `CommandBarRenderTests` before the fix: failed at 320, 360 and 411. Settings was outside the bar at all three, and
  Catalogs at 320 and 360.
- After, Release: 0 warnings, 0 errors. 851 tests (Mobile 242), 850 passed, the same 1 skipped.
- `dotnet publish src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors. `apksigner`: verifies (v2 and v3), the
  certificate `383058ab…6503dcb3`. `aapt2`: versionCode 30001, versionName 3.0.1.
- Emulator (API 36), portrait: updates 3.0.0 in place and keeps its list; Lists → ⋮ → Settings → the switch → *Set up*
  opens the Remote database page. The three buttons also show at 360 wide.
