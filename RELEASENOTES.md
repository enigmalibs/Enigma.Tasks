# Enigma.Tasks v3.6.0 Release Notes

The desktop application is simpler to find one's way in: a list opens where the lists are, and the navigation takes less
room. The phone application does the same as in 3.5.0, and has the same number.

## New Features

- **On the desktop, a list opens inside *Lists***, as a catalog does inside *Catalogs*. The arrow beside its name goes
  back to all of them. The *Checklist* page is gone: the navigation has *Lists*, *Catalogs* and *Settings*.
- **The navigation on the left is a small bar of icons**, as in Enigma.TextEditor. Point at an icon to read its name.
- **The desktop application is called Enigma Tasks**, in the Linux launcher, in the Windows shortcuts and in its window's
  title. It was "Lists".

## Changes

- **The desktop application starts where you left it**: on the list that was open, or on all your lists if you had gone
  back to them. When the open list is deleted, or another database is chosen, all the lists are shown. It used to open
  the first one.

## Compatibility

- Lists, databases, settings and exported files are the same as in 3.5, which can use the same remote database.
- Installing over 3.5 replaces it. On Linux, run `packaging/linux/install.sh` again: the launcher then has the new name.
  On Windows, the new MSI replaces the version installed, and its shortcuts.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.

# Enigma.Tasks v3.5.0 Release Notes

Everything the applications are built on is up to date, and the desktop's dialogs work from the keyboard. The phone
application does the same as in 3.4.0.

## New Features

- **On the desktop, a dialog that asks for a name is ready to type in.** The cursor is in the box, with the old name
  selected: the first letter replaces it. It used to take a click first.
- **A question opens on its *Cancel* button**, so that *Enter* deletes nothing by accident, and *Escape* closes any
  dialog at once. The keyboard then goes back to where it was.
- **Messages are easier to read in the dark theme** of the desktop: softer colours, and a lighter text.

## Bug Fixes

- **Two dialogs asked for at once are shown one after the other**, on the desktop. The second used to take the place of
  the first, and one answer counted for both.

## Dependencies

- The Avalonia packages: 12.1.6 → **12.2.2**, as one set, with `Avalonia.Android`.
- `Enigma.Avalonia.Desktop` 1.0.0 → **1.4.0**, `Enigma.Avalonia.Mobile` 1.3.0 → **1.4.0**, `Enigma.Icons.Avalonia`
  1.0.0 → **1.1.1**. `Enigma.Core` and `BouncyCastle.Cryptography` no longer come along.
- `Microsoft.Extensions.*` 10.0.15 → **11.0.1**, `Microsoft.Data.Sqlite` and
  `System.Security.Cryptography.ProtectedData` 10.0.16 → **11.0.1**. The applications still run on .NET 10.
- `Npgsql` 10.0.4 → **11.0.0**.
- `SQLite`, the native library, is now chosen here: 3.54.0 → **3.55.0**.
- Tests: `xunit.v3` 4.0.3 → **4.0.4**.

## Compatibility

- Lists, databases and exported files are the same as in 3.4. The PostgreSQL tables do not change, and 3.4 and 3.5 can
  use the same remote database.
- A remote connection that has `Multiplexing` or `Write Coalescing Buffer Threshold Bytes` among its parameters is
  refused: Npgsql no longer knows them. Take them out under *Settings*. What was not sent yet is kept meanwhile.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.

# Enigma.Tasks v3.4.0 Release Notes

Lists in the remote database are there without a network too. Work on them as usual, in a shop for instance: what you
did is sent later, and put together with what others did meanwhile.

## New Features

- **Working offline**, on the desktop and on the phone. A copy of the remote lists and catalogs is kept on the device.
  When the server gives no answer, read, tick, change, create and delete as usual. All of it is sent once the server
  answers again. Only sharing needs the server.
- **A strip above your lists says that you are offline**, for as long as it lasts. *Try again*, in it, asks the server
  at once. The application also asks by itself, every 30 seconds while it is open.
- **The application opens on your lists at once**, and asks the remote database meanwhile. It used to wait for it.
- **Changes that cross are put together**, where the later one used to be refused: you tick in the shop, somebody adds
  milk at home, and both are there. A change wins over a deletion. Where both changed the same thing, the change that
  arrives last wins.
- **What fails is written to a log**, with its technical details: a small file on the desktop, the phone's own log on
  Android. It never holds a password, a connection string, nor what your lists say, and is sent nowhere. The README says
  where it is.

## Bug Fixes

- **The desktop application no longer hangs when it is closed right after a change.** The change is saved, and it
  leaves.
- **After an import or a paste, the desktop shows the list at once**, without waiting for the message to be closed.
- **Nothing fails in silence any more.** A theme or a language that cannot be saved says so, and so does an unexpected
  error, after which the application goes on.
- **Errors are told in the application's own words**, in English or in French, instead of the system's.
- **On the desktop, a refresh, a move or an undo no longer interrupts you**: the row you are on, and a name you are
  typing, stay as they are.
- **Leaving a page stops what it was still reading**, such as a refresh or a connection test.

## Packaging

- **The signed `.apk` has its own folder and lands in `artifacts/`**: `packaging/android/android-signed-apk.sh`, or
  `android-signed-apk.bat` on Windows. It replaces `scripts/publish-android`, and keeps what `artifacts/` already holds.

## Dependencies

- None changed. Avalonia 12.2, Enigma.Avalonia.Desktop 1.3 and the .NET 11 packages are held back for a release of their
  own.

## Compatibility

- Lists, databases and exported files are the same as in 3.3. The PostgreSQL tables do not change, and 3.3 and 3.4 can
  use the same remote database.
- The copy of the remote lists is a file of its own, `remote.db`, in clear like `tasks.db`, and left out of Android's
  backups. *Remove*, under the connection, deletes it, except for what was never sent.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.

# Enigma.Tasks v3.3.0 Release Notes

On the phone, hold what you want to move, then drag it. Lists and catalogs have an order of your own. The desktop
application is the same as in 3.2.0.

## New Features

- **Hold and drag, on the phone**: lists, catalogs, categories and items. Hold one until it lifts, then drag it; a line
  shows where it goes, and the page scrolls near its top and its bottom. In a list, categories and items are dragged
  while the pencil is on; out of it, a list is ticked as before.
- **An item can be dragged to another category**, and the cards fold while you drag a category, so that a long list fits
  the screen.
- **Your own order for lists and catalogs**, on the phone. They are sorted by name until you move one. After that they
  stay where you put them, and a new one goes last.
- ***Move up* and *Move down*** are now in the **⋮** menu of lists and catalogs too, to move them without dragging.

## Dependencies

- None changed. Avalonia 12.2, Enigma.Avalonia.Desktop 1.3 and the .NET 11 packages are held back for a release of their
  own.

## Compatibility

- Lists, catalogs, databases and exported files are the same as in 3.2.
- The order of lists and catalogs is kept on the phone. The desktop, other phones, and the people you share a list with
  do not see it.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.

# Enigma.Tasks v3.2.0 Release Notes

On the phone, what you add starts with a capital letter. The desktop application is the same as in 3.1.0.

## New Features

- **The phone's keyboard opens in capitals when you name something**: an item, a category, a list or a catalog, new or
  renamed. It goes back to lowercase after the first letter. For a name that starts with a small letter, tap shift first.

## Dependencies

- None changed. Avalonia 12.2, Enigma.Avalonia.Desktop 1.3 and the .NET 11 packages are held back for a release of their
  own.

## Compatibility

- Lists, catalogs, databases and exported files are the same as in 3.1. The names you already have are not changed.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.

# Enigma.Tasks v3.1.0 Release Notes

Both applications speak French as well as English, and the Android one is easier to move around in and to type in.

## New Features

- **English and French**, on the desktop and on the phone: *Settings* → *Language*. It is English until you choose
  *Français*, whatever the system's language, and the choice changes everything on screen at once.
- **A bar at the bottom of the phone's screen** goes to the three main pages, *Lists*, *Catalogs* and *Settings*, from
  anywhere. Each one stays where you left it, and a second tap goes back to its first page. *Import lists* is now a
  button at the top of the Lists page, whose **⋮** menu is gone.
- **The phone adds an item in a popup**: *Add an item*, at the end of each category of a catalog, and of a list in edit
  mode, asks for its name.

## Bug Fixes

- **The phone's keyboard no longer covers what you type.** Popups stay above it, and pages scroll to the box being typed
  in.
- **Counts are written as they are said**: "1 list" instead of "1 lists", in the messages of an export or an import.

## Dependencies

- None changed. Avalonia 12.2, Enigma.Avalonia.Desktop 1.3 and the .NET 11 packages are held back for a release of their
  own.

## Compatibility

- Lists, catalogs, databases and exported files are the same as in 3.0. The names you gave to your lists, categories and
  items are never translated.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.

# Enigma.Tasks v3.0.1 Release Notes

Settings can be reached again on a phone held upright, and the remote database with it. The desktop application is the
same as in 3.0.0.

## Bug Fixes

- **Settings was missing from the phone's Lists page** unless the phone was held sideways: the bar had one button more
  than it has room for. On the narrowest phones, *Catalogs* was cut off too. *Catalogs*, *Import lists* and *Settings*
  are now in the page's **⋮** menu.
- **The phone's switch between the two databases says what it does**: *Use a remote database*. It only said *On this
  phone*.

# Enigma.Tasks v3.0.0 Release Notes

The Android application, until now in a repository of its own, joins the desktop one, and both keep
their lists in a database. They share one version number from here on: 3.0.0 follows the desktop's
1.0.0 and the Android application's 2.0.0.

## New Features

- **The Android application is built here**, as `Enigma.Tasks.Android`. It is the same application to
  your phone: same name, same identity, so it updates version 2 in place when signed with
  the same key.
- **Lists are kept in a SQLite database**, on the desktop and on the phone, instead of one file per
  list. The first start imports what the previous version had: lists, catalogs, folded categories, and
  the list that was open. The old files are left exactly as they were, and are not read again. A file
  that cannot be read is reported and skipped.
- **The desktop has the phone's catalogs**: a *Catalogs* page to keep everything you might need, a new
  list made from the items you pick in one, *Save as catalog* on a list, and *Add from a catalog…* on
  the open list.
- **The phone also imports Markdown lists**, as the desktop does.
- **Lists can be kept in a remote PostgreSQL database**, such as Neon, that several devices and people
  reach: turn it on in the *Database* section of *Settings*, on the desktop and on the phone. The
  password is kept by Windows, the Linux keyring or the Android Keystore, never in the settings file.
- **A list or a catalog can be shared**, on the desktop and on the phone, with other people who use the
  same remote database. Each has a name of their own there, sees what is theirs and what is shared with
  them, and can change both.
- **Everything can be exported to one JSON file, and imported again**, from the *Database* section of the
  settings, on the desktop and on the phone. It backs up whichever database is in use, and moves lists
  from one to the other.
- **A script creates the PostgreSQL tables** for lists and catalogs. Run it once, before turning the
  remote database on: `database/postgresql/create-database.sql`.
- **A new icon**, the same on the desktop and on the phone, where each launcher gives it its own shape.
- **A Windows installer**: `packaging\windows\buildmsi.ps1` builds an MSI, which installs the application for
  all users with a "Lists" shortcut on the desktop and one in the program menu. It needs the .NET 10 runtime.
- **Publish scripts** for Windows and Linux: `packaging/windows/publish.ps1` and `publish.bat`,
  `packaging/linux/publish.sh`.
- **The Android application now has the network permission** (`INTERNET`), for that connection only.
  Android grants it at installation, without a question.

## Breaking Changes

- **The desktop's lists folder is gone**, and with it *Change folder* and the file names on the
  lists page. A folder on a synced drive no longer shares lists between machines: export and
  import them.
- The desktop project and its executable are named `Enigma.Tasks.Desktop` instead of
  `Enigma.Tasks.App`. The installer, the `enigma-tasks` command and the launcher entry keep their
  names; run the installer again to upgrade.

## Dependencies

- `Microsoft.Data.Sqlite` 10.0.16 and `Enigma.Avalonia.Mobile` 1.3.0 added.
- `Npgsql` 10.0.4 and `System.Security.Cryptography.ProtectedData` 10.0.16 (desktop) added.
- The Avalonia packages: 12.1.1 → **12.1.6**, as one set, with `Avalonia.Android`.
- `Microsoft.Extensions.Hosting` **10.0.15**; `xunit.v3` **4.0.3** and
  `Microsoft.Testing.Extensions.CodeCoverage` **18.12.0** (tests).

## Compatibility

- The JSON and Markdown formats are unchanged: exported lists still open in the *Listes* web app, and
  in earlier versions.
- Desktop: Linux, Windows and macOS. Android 7.0 (API 24) and later.
- The Android application's earlier releases are described in the Enigma.MobileTasks repository.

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

## Installation

- **Linux** — `packaging/linux/install.sh` installs the application under
  `~/.local/share/enigma-tasks`, symlinks `~/.local/bin/enigma-tasks`, and registers a desktop
  entry with its icon, so "Lists" appears in the KDE Plasma (or any other XDG) application
  launcher. It writes nothing outside `$HOME`, never uses `sudo`, and upgrades in place when run
  again. `packaging/linux/uninstall.sh` reverses it and leaves your lists alone.
- The installed build **bundles the .NET runtime** (~115 MB), because a desktop launcher starts a
  program from a bare environment and a framework-dependent build looks for .NET in
  `DOTNET_ROOT`, `/etc/dotnet` or `/usr/share/dotnet` — never on `PATH`. `--framework-dependent`
  gives a 35 MB install and pins the runtime's location into the launcher entry.
- **Windows and macOS** — no installer in this release: `dotnet publish` and run the result. See
  `docs/RELEASE.md`.

## Compatibility

- Targets **net10.0**. The installed build bundles the runtime; a build from source needs the
  .NET 10 SDK, pinned in `global.json`.
- Built on **Avalonia 12.1.1**, with `Enigma.Avalonia.Desktop 1.0.0` and
  `Enigma.Icons.Avalonia 1.0.0`.
- Runs on Linux, Windows and macOS.
- Lists written by this version open unchanged in the *Listes* web app, and the other way round.

## Version

- Initial release: **1.0.0**.
