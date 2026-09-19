# Enigma.Tasks v1.0.0 Release Notes

The first release of **Enigma.Tasks** — a desktop application for the lists that get reused:
packing lists, shopping lists, anything with categories you tick off and then reset for the next
time. It is the desktop counterpart of the *Listes* web app and reads and writes the same files,
byte for byte; that compatibility is a test run on every build rather than a claim.

## Feature overview

- **The lists** — one `.json` file per list in a folder you choose, created, renamed, duplicated,
  deleted, imported and exported from the library page. No database and no container file: the
  folder *is* the export.
- **The checklist** — tick a row anywhere on it, fold a category, count the progress per card and
  for the whole list, and reset a list for the next trip with *Untick everything*.
- **Edit mode** (`Ctrl+E`) — add, rename in place, delete, move with buttons or by dragging, and a
  quick-add box per category. `Ctrl+Z` undoes the last deletion; deleting a category that still
  holds items asks first.
- **Getting lists in and out** — the system's own open and save dialogs, drag a `.json` or `.md`
  file onto the window, paste a list as text, or export as JSON or Markdown.
- **The file format** — the web app's JSON (`schemaVersion 1`) written exactly as
  `JSON.stringify(list, null, 2)` writes it, plus a forgiving Markdown reader and writer. A file
  the application cannot read is reported and left exactly where it is, never overwritten.
- **The application itself** — light, dark or the system theme; a workspace folder you can point
  at a synced drive; everything reachable by pointer is reachable by keyboard, and every icon-only
  button carries an accessible name.

## Compatibility

- Targets **net10.0**, and needs the .NET 10 runtime (the SDK is pinned in `global.json`).
- Built on **Avalonia 12.1.1**, with `Enigma.Avalonia.Desktop 1.0.0` and
  `Enigma.Icons.Avalonia 1.0.0`.
- Runs on Linux, Windows and macOS.
- Lists written by this version open unchanged in the *Listes* web app, and the other way round.

## Version

- Initial release: **1.0.0**.
