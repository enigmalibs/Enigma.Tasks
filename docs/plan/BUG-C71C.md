# BUG-C71C — Phone: Settings cut off in portrait

**Status:** DONE
**Type:** BUG
**Branch:** `bugfix/bug-c71c-phone-settings-button`

## Objective

The Settings page, and the remote database behind it, can be reached on a phone held upright. Released as 3.0.1.

## Context & constraints

- Avalonia's `NavigationPage` limits its top command bar to half the page's width (`MeasureOverride`,
  `UpdateTopCommandBarMaxWidth`), and cuts off the rest. The Lists page has five buttons of 48, plus a margin of 4: 244,
  where a phone 411 wide leaves 205. Settings, the last one, is not drawn. In landscape it is.
- The fifth button is Refresh, added by FEATURE-02E1-PHASE06 (`11ed3c4`). On a phone 360 wide, half is 180: four
  buttons did not fit either.
- `CatalogRenderTests` checks that the five buttons are in the bar, not that they are visible.
- While the lists are on the phone, the database switch only says "On this phone". "Use a remote database", which the
  README names, is its accessible name and is not shown.
- 3.0.0 is tagged and pushed, so the fix needs a version of its own.

## Steps

1. A render test, at 320, 360 and 411 wide: every button of each page's command bar is inside the bar and the window.
   See it fail on the Lists page first.
2. `ListsPage.axaml`: keep **+** and Refresh in the bar, and add a **⋮** menu, as on the Checklist page, with Catalogs,
   Import lists and Settings. Three buttons take 148, and the narrowest phone leaves 160.
3. `SettingsPage.axaml`: show "Use a remote database" with the switch.
4. The existing tests that look for the moved buttons.
5. `<Version>` 3.0.1, and a 3.0.1 section on top of `RELEASENOTES.md`.
6. Build the `.apk` from a copy of the branch outside the repository, signed with this machine's debug key as 3.0.0 was.
   Check it (`apksigner`, `aapt2`), try it on the emulator over 3.0.0, and copy it to
   `artifacts/Enigma.Tasks-3.0.1.apk`, which git ignores.

## Acceptance criteria

- The new test fails before step 2 and passes after it.
- On the emulator in portrait: Lists → ⋮ → Settings → the switch → *Set up* opens the Remote database page.
- The Release build has zero warnings and the suite passes; the Android project builds with zero warnings.
- The `.apk` verifies, says 30001 / 3.0.1, has the certificate of 3.0.0, and updates 3.0.0 in place.

## Out of scope

- The desktop's switch, which is labelled the same way but whose Settings page can always be reached.
- Committing, merging, tagging, pushing. Creating a release key.

## Decisions

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the actions go | A ⋮ menu (agreed with the user) | Fits the narrowest phone, and the menu says each action in words | Moving one button only, which does not fit at 360; overriding Avalonia's limit, which leaves the title no room |
