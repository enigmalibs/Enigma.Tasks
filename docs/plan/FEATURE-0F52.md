# FEATURE-0F52 — Desktop: the name Enigma Tasks

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-0f52-enigma-tasks-name`
**Run:** feature/2027-01-01-desktop-navigation

## Objective

The desktop application is called "Enigma Tasks" wherever it is installed, as Enigma.TextEditor is "Enigma Text Editor":
in the Linux launcher, in both Windows shortcuts, and in what the packaging scripts say.

## Context & constraints

- **The desktop application only.** The phone's name, "Enigma tasks", does not change.
- The scripts call it "Lists" because its window does: `buildmsi.ps1` says so, and
  `TheShortcuts_AreNamedLikeTheApplicationAndItsLinuxLauncherEntry` ties the three together through `Strings.AppName`.
- In Enigma.TextEditor, `buildmsi.ps1` has one `$ProductName` for the product, its folder and its shortcuts.
- Identities do not change: `enigma-tasks` (folder, command, desktop entry, icons), the MSI's upgrade code, its product
  name, which is "Enigma Tasks" already, and `StartupWMClass`. An installed version is upgraded in place, and the "Lists"
  shortcuts go with the MSI that made them.

## Steps

1. `packaging/linux`: `Name=Enigma Tasks`, and the texts of the three scripts.
2. `packaging/windows`: the shortcuts take `$ProductName`; `$ShortcutName` goes; the texts of the four scripts.
3. `Strings.AppName`: "Enigma Tasks", the same in both languages, which the window's title ends with.
4. The tests that pin those names, the README and `docs/RELEASE.md`.

## Acceptance criteria

- Nothing in `packaging/` calls the application "Lists".
- `install.sh --from` into a temporary `XDG_DATA_HOME` writes an entry called "Enigma Tasks" that
  `desktop-file-validate` accepts, and `uninstall.sh` removes everything it wrote.
- The window's title is "Enigma Tasks", and "Rome — Enigma Tasks" with a list open, in English and in French.
- The PowerShell scripts stay ASCII. Zero new warnings; a green suite.

## Out of scope

- The phone, the repository's and the assemblies' names, the released notes of earlier versions.
- Building the MSI, which needs Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The window's title | "Enigma Tasks" too | It is where the scripts took "Lists" from, and Enigma.TextEditor's window carries its name. A launcher called "Enigma Tasks" that opens a window called "Lists" would be two names | The packaging alone |
| In French | "Enigma Tasks" as well | A product's name is not translated; the launcher entry and the shortcuts have one name only | "Listes", as before |
| `GenericName=Checklists` and the keywords | Kept, `lists` included | They say what it is, and still find it for who looks for "Lists" | Changing them |
