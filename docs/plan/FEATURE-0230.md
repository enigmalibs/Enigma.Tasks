# FEATURE-0230 — Phone: names start with a capital

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-0230-capital-first-letter`
**Run:** feature/2026-12-25-capital-first-letter

## Objective

On the phone, the keyboard opens in capitals when a name is asked for, so an item or a category starts with an uppercase
letter without touching shift.

## Context & constraints

- Two boxes take every name: `PromptInput` in `ShellView.axaml`, the popup that creates and renames items, categories,
  lists and catalogs, and `NameBox` in `PickItemsPage.axaml`, the name of a list made from a catalog.
- `TextInputOptions.AutoCapitalization` is off by default. Avalonia.Android 12.1.6 turns it into
  `TextFlagCapSentences`, and its input connection answers `GetCursorCapsMode` from the text before the cursor.
- `PromptInput` also asks for the name of the person to share with. Names are compared without case (`Profiles.Key`).
- The headless platform has no keyboard: tests can check the option, and only a device shows the capital.

## Steps

1. A render test, seen to fail first: the popup's box and the picker's name box ask for capitals; the connection string
   and the password do not.
2. `TextInputOptions.AutoCapitalization="True"` on both boxes.
3. `README.md`: the *On Android* section, if it describes naming, and the test count.
4. On the emulator, with its keyboard: a category and an item typed without touching shift; shift turned off for one; a
   rename.

## Acceptance criteria

- On the emulator, "socks" typed on the keyboard in the popups that add an item and a category gives "Socks".
- Turning shift off before the first letter keeps it lowercase.
- The connection string and password boxes are as before.
- The solution builds with zero warnings, its suite passes, and `README.md`'s test count is the number the run prints.

## Out of scope

- The desktop, where a physical keyboard has no such mode.
- *Your name* on the Remote database page, which creates nothing.
- Names that already exist, imported or typed.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Force or suggest | Suggest, with the keyboard's own mode | The user sees it and can turn it off: "iPhone cable" can still be typed | Changing the text as it is typed or saved, which leaves no way out |
| Which names | All four kinds, created or renamed | One box serves them all, and names that behave differently from one popup to the next would surprise | Items and categories only, with a parameter on `PromptAsync` |
| Sentences or words | Sentences | The first letter is what was asked for, and Avalonia offers nothing else | Each word |
| The *Share with* prompt | Same as the others | A person's name starts with a capital, and case does not matter there | A parameter to leave it out |
| The desktop | Unchanged | The request is about the keyboard, and only the on-screen one can do it | Capitalizing on save, for both |
