# Enigma.Tasks

A desktop application for the lists that get reused: packing lists, shopping lists, anything
with categories you tick off and then reset for the next time.

It is the desktop counterpart of the [Listes](../Lists) web app, and it reads and writes **the
same files**, byte for byte. A list written here opens there; a list exported there opens here
and comes back out unchanged. That compatibility is not a claim — it is a test, run against the
web app's own export on every build.

> **What's new in 1.0** — the first release: the application, and a Linux installer that puts it
> in your application launcher. See [RELEASENOTES.md](RELEASENOTES.md).

What the desktop gives you that a browser cannot: the system's own open and save dialogs,
files you can drop on the window, and lists that are saved as you tick them.

## Installing it on Linux

One command, and "Lists" is in your application launcher with its icon — KDE Plasma, GNOME, or
anything else that reads the XDG directories:

```bash
packaging/linux/install.sh          # --help lists the options
```

It writes only under your home directory, never uses `sudo`, and run again it upgrades in place:

| What | Where |
|---|---|
| the application | `~/.local/share/enigma-tasks` |
| the `enigma-tasks` command | `~/.local/bin/enigma-tasks` (a symlink) |
| the launcher entry | `~/.local/share/applications/enigma-tasks.desktop` |
| the icon, six sizes | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-tasks.png` |

By default it bundles the .NET runtime, so the application starts whatever the machine has
installed — about 115 MB. That is deliberate: a desktop launcher starts a program from a bare
environment, and a build that expects to find .NET through your shell's `PATH` is a launcher entry
that does nothing when clicked. If you would rather use a runtime you already have,
`--framework-dependent` gives you a 35 MB install instead, and the launcher entry then carries the
runtime's location with it.

```bash
packaging/linux/uninstall.sh        # removes all four; your lists are not touched
```

## Running it from the source tree

```bash
dotnet run --project src/Enigma.Tasks.Desktop
```

Or build a copy you can keep:

```bash
dotnet publish src/Enigma.Tasks.Desktop -c Release -r linux-x64 --self-contained true -o out
./out/Enigma.Tasks.Desktop          # out\Enigma.Tasks.Desktop.exe on Windows, with -r win-x64
```

Pass `-r`: without a runtime identifier the publish carries the Skia and HarfBuzz natives for every
platform, which is 575 MB instead of 114. Without `--self-contained` you get 35 MB and need the
.NET 10 runtime (the SDK is pinned in `global.json`) where the application can find it. Windows,
Linux and macOS.

## Where your lists live

All of them are in one SQLite database:

| Platform | Database |
|---|---|
| Linux | `~/.config/Enigma.Tasks/tasks.db` |
| Windows | `%APPDATA%\Enigma.Tasks\tasks.db` |

The **Settings** page shows it and opens its folder. To back everything up, copy that file while the
application is closed. Do not put it on a synced drive: two machines writing to it would damage it.
To take a list elsewhere, export it. Preferences are beside it, in `settings.json`.

**Coming from 1.0**, which kept one `.json` file per list: the first start imports every list from the
folder you were using, reopens the one that was open, and leaves the files exactly as they were. They
are not read or updated after that, so they are yours to keep or delete. A file that is not a list is
reported and skipped.

## Using it

- **Tick things off.** Click a row, anywhere on it. The header counts the whole list, each card
  counts its own, and a finished category is marked.
- **Reset a list** for the next trip with *Untick everything*, on one category or on all of them.
- **Fold a category** by clicking its heading. Which cards are folded is remembered per list.
- **Edit mode** (the pencil, `Ctrl+E`) reveals everything structural: add, rename in place,
  delete, the move buttons, a quick-add box per category, and a grip to drag rows and cards
  around. The everyday view stays a clean checklist.
- **Undo** the last deletion with `Ctrl+Z`. Deleting a category that still holds items asks
  first.
- **Lists** (the second page) holds every list: create, open, rename, duplicate,
  delete, import and export.
- **Drop a `.json` or `.md` file on the window** to add it to your lists.

### Keyboard

| Shortcut | What it does |
|---|---|
| `Ctrl+N` | New list |
| `Ctrl+O` | Import a file into your lists |
| `Ctrl+S` | Export the open list as JSON |
| `Ctrl+Shift+S` | Export the open list as Markdown |
| `Ctrl+E` | Edit mode on or off |
| `Ctrl+Z` | Undo the last deletion |

Everything reachable by pointer is reachable by keyboard: the move buttons do what the drag grip
does, and every icon-only button carries an accessible name.

## The file format

### JSON — what a list *is*

```json
{
  "schemaVersion": 1,
  "name": "Liste Judith",
  "categories": [
    {
      "id": "c-mtzxeu79-2-2lsj",
      "name": "Habits",
      "items": [
        { "id": "i-mtzxeu79-3-9zk2", "text": "Bodys", "done": true }
      ]
    }
  ]
}
```

Written exactly as `JSON.stringify(list, null, 2)` writes it: that property order, two-space
indentation, `\n` line endings, no trailing newline, UTF-8 without a byte-order mark, and accents
written literally rather than escaped.

Reading is forgiving in the same ways the web app is:

- `schemaVersion` may be absent; a version **greater than 1 is refused** with an explanation
  rather than half-read.
- `id` is optional everywhere — a file written by hand loads fine and is given identifiers.
- `done` may be absent and defaults to `false`; text is trimmed.
- A category needs a name and an item needs text; anything else is refused with a message that
  says which category and which item.

### Markdown — what a list is usually *typed* in

```markdown
# Liste Judith

## Habits

- [ ] Bodys
- [x] Chaussettes
```

Accepted on import (also `*` and `+` bullets, missing checkboxes, `###` headings, Windows line
endings, and prose around the list; items before the first heading land in *Uncategorized*), and
produced by *Export as Markdown*. Markdown carries no identifiers, which is why JSON is what a
list is saved as.

## Working on it

```bash
dotnet build Enigma.Tasks.slnx                 # must stay at zero warnings
dotnet test --solution Enigma.Tasks.slnx       # 221 tests
```

```
src/Enigma.Tasks.Core     the model: categories, items, validation, JSON, Markdown, the database
src/Enigma.Tasks.Desktop  the Avalonia application: services, ViewModels, views, theme
tests/                    xUnit v3 suites for both, including headless Avalonia render tests
packaging/linux/          the installer, the desktop entry and the icons
docs/                     the roadmap, the plans, a record per completed piece of work, RELEASE.md
```

The model layer knows nothing about the UI, and the UI layer decides nothing about what a move or
a toggle means. That is what lets the compatibility guarantee be a test rather than a hope.

Built with [Avalonia](https://avaloniaui.net), `Enigma.Avalonia.Desktop` and
`Enigma.Icons.Avalonia`. MIT licensed — see `LICENSE.md`.
