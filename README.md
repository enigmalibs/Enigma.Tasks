# Enigma.Tasks

A desktop application and an Android application for the lists that get reused: packing lists,
shopping lists, anything with categories you tick off and then reset for the next time.

They are the counterparts of the [Listes](../Lists) web app, and they read and write **the same
files**, byte for byte. A list exported by one opens in the others and comes back out unchanged. That compatibility is not a claim — it is a test, run against the
web app's own export on every build.

> **What's new in 3.6** — on the desktop, a list opens inside *Lists*, with an arrow back to all of them, and the
> navigation is a small bar of icons. The application is called *Enigma Tasks*. See [RELEASENOTES.md](RELEASENOTES.md).

What the desktop gives you that a browser cannot: the system's own open and save dialogs,
files you can drop on the window, and lists that are saved as you tick them.

## Installing the desktop application on Linux

One command, and "Enigma Tasks" is in your application launcher with its icon — KDE Plasma, GNOME, or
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
| the icon, eight sizes | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-tasks.png` |

By default it bundles the .NET runtime, so the application starts whatever the machine has
installed — about 115 MB. That is deliberate: a desktop launcher starts a program from a bare
environment, and a build that expects to find .NET through your shell's `PATH` is a launcher entry
that does nothing when clicked. If you would rather use a runtime you already have,
`--framework-dependent` gives you a 35 MB install instead, and the launcher entry then carries the
runtime's location with it.

```bash
packaging/linux/uninstall.sh        # removes all four; your lists are not touched
```

## Installing the desktop application on Windows

An MSI installs it for all users, as **Enigma Tasks** in *Installed apps* and `%ProgramFiles%\Enigma Tasks`, with a
shortcut on the desktop and one in the program menu. It needs the .NET 10 runtime. A newer MSI replaces the
version installed, and uninstalling leaves your lists in `%APPDATA%\Enigma.Tasks`.

One command builds it, `artifacts\Enigma.Tasks.X.Y.Z.msi`, on Windows, with git, the .NET 10 SDK and the WiX CLI
(`dotnet tool install --global wix`):

```powershell
packaging\windows\buildmsi.ps1         # or buildmsi.bat, from a cmd prompt
```

> **It starts with `git clean -dxf`**, which deletes every file git does not track: build output, IDE folders, and any
> new file you have not added yet. Only keystores (`*.keystore`, `*.jks`) are kept.

Then it publishes, as `publish.ps1` below does, and packages the result with a copy of Enigma.Msi's worker, which is in
`packaging\windows\Enigma.Msi.Worker\`.

## Running the desktop application from the source tree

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

The publish scripts do it in one command, from any directory: a build that starts faster (ReadyToRun), runs
on an installed .NET 10 runtime, and has its icon beside the executable, as `app.ico`.

| Platform | Script | Result |
|---|---|---|
| Windows | `packaging\windows\publish.ps1`, or `publish.bat` from a cmd prompt | `src\Enigma.Tasks.Desktop\bin\Release\net10.0\win-x64\publish\` |
| Linux | `packaging/linux/publish.sh` | `src/Enigma.Tasks.Desktop/bin/Release/net10.0/linux-x64/publish/` |

## Where your lists live

On the desktop, the **Database** section of the *Settings* page says where all your lists and catalogs are: in a file on
this computer, or in a PostgreSQL database that several devices and people can reach. *Use a remote database* goes from
one to the other at once, and back. What you had just typed is saved where you typed it, and nothing is copied: see
*Backing up, and moving between databases* below. For the phone, see *On Android*.

### On this computer

The file is always at the same place, which the page shows. It is a SQLite database, created when it is not there:

| Platform | Database |
|---|---|
| Linux | `~/.config/Enigma.Tasks/tasks.db` |
| Windows | `%APPDATA%\Enigma.Tasks\tasks.db` |

To back everything up, use *Export everything…* (see below), or copy that file while the application is closed. Do not
put it on a synced drive: two machines writing to it would damage it. Preferences are beside it, in `settings.json`.

**Coming from 1.0**, which kept one `.json` file per list: the first start imports every list from the
folder you were using, reopens the one that was open, and leaves the files exactly as they were. They
are not read or updated after that, so they are yours to keep or delete. A file that is not a list is
reported and skipped.

### Remote database

A PostgreSQL server such as [Neon](https://neon.com), Supabase or your own keeps your lists for all your devices.

**Prepare the database once**: run
[database/postgresql/create-database.sql](database/postgresql/create-database.sql) in an empty database, in your
provider's SQL editor or with `psql`. It creates the tables. Its header shows how to make the user and the database on a
server of your own, and the statement that drops the tables of an earlier version of the script: those have to be made
again.

Then turn *Use a remote database* on, and fill in three things:

- **Your name.** Everybody who uses the database has the same connection string and a different name, which is what
  tells their lists apart. Use the same name on your phone and your computer to find the same lists. It is not a
  protection: whoever has the password can use any name.
- **The connection string.** Paste the one your provider shows, such as
  `postgresql://user:password@host/database?sslmode=require`: it is rewritten as
  `Host=host;Port=5432;Database=database;Username=user;Password=%password%`, and the password moves to its own box. Or
  type it that way yourself, leaving `%password%` as it is. Additional parameters go in the same string, in
  [Npgsql's syntax](https://www.npgsql.org/doc/connection-string-parameters.html), such as `;Timeout=15` at the end. All
  but `SSL Password`: it would be saved in clear.
- **The password.**

*Test connection* tries them out and saves nothing; *Save* keeps them and reads the lists.

- **When the server cannot be reached**, you go on working: a copy of these lists and catalogs is kept on this device.
  Read them, tick, change, create and delete as usual. All of it is sent once the server answers again, together with
  what others did in the meantime: see *Working offline*. Only the very first time, before the lists were ever read, is
  there nothing to show, and a message says why.
- **The connection is encrypted, and the server's certificate checked** (`VerifyFull`), even when the
  pasted string only says `sslmode=require`. For a server without a trusted certificate, add `;SSL Mode=Require`
  yourself to the rewritten string. The password is then only given to a server that uses SCRAM,
  PostgreSQL's default since version 14, which never sends it as it is. For an older server, also set
  `Require Auth`, such as `Require Auth=MD5`.
- **The password is never in `settings.json`.** Windows encrypts it for your account (DPAPI). On Linux it
  goes to the desktop's keyring (GNOME Keyring, KWallet) through the `secret-tool` command: install
  `libsecret`, or `libsecret-tools` on Debian and Ubuntu. Without it, and on macOS, the password is kept
  until you close the application and asked for again next time.
- A saved password is only used for the host, port and user name it was entered for. Change one of them, or
  set a weaker `SSL Mode`, and it is asked for again.

### Working offline

The application opens on the copy on this device, and asks the server meanwhile: you never wait for it to see your lists.
Without an answer it asks again every 30 seconds while it is open, and catches up by itself. A refused password is not
tried again: that takes you.

What you change is written to the copy first, then sent. So nothing is lost when the network goes away, nor when the
application is closed before it is back. When the server answers again:

- **What only one side changed is taken as it is.** You ticked in the shop, somebody added milk at home: both are there.
- **A change wins over a deletion.** An item you ticked stays although somebody deleted it.
- **Where both changed the same thing**, such as the name of an item, the change that arrives last wins.
- **A list that was deleted meanwhile stays deleted**, and so does one that is no longer shared with you. The application
  says so if you had changed it.

Sharing a list, or taking it back, needs the server.

The copy is `remote.db`, beside `tasks.db`, and like it in clear. It has the lists of the connection in use only: *Remove*,
under the connection, deletes them, and so does reading those of another one. What was never sent is kept for the
connection it was made for, and never goes to another.

### Backing up, and moving between databases

*Export everything…*, in the same section, writes every list and catalog you see to one JSON file, whichever database is
in use. *Import a backup…* adds the content of such a file to the database in use. It replaces nothing: importing the
same file twice gives every list twice.

- **To back up**, export now and then, and keep the file somewhere else. That goes for the remote database too.
- **To move your lists** to the remote database, or back: export everything, turn the switch, import the file. The
  lists also stay where they were.

The file is clear text. It holds your lists and catalogs, and those shared with you, and neither names nor passwords:
what you import is yours, shared with nobody.

### When something fails

The application says what failed, and writes the technical details to a log:

| System  | Log |
|---------|-----|
| Linux   | `~/.config/Enigma.Tasks/logs/enigma-tasks.log` |
| Windows | `%APPDATA%\Enigma.Tasks\logs\enigma-tasks.log` |
| Android | the phone's own log: `adb logcat -s Enigma.Tasks` |

The file starts again at 1 MB, and the previous one stays beside it as `enigma-tasks.old.log`. An entry can name a file,
a server or a user of the database. It never holds a password, a connection string, nor what your lists say. Nothing is
sent anywhere.

## Sharing a list or a catalog

Two people, or more, can keep the same list, or the same catalog. Everybody uses the same remote database, that is the
same connection string, each with **their own name** in the *Database* section. The same name on a phone and on a
computer is the same person.

- **To share**, choose *Share…* in the menu of the list or the catalog and type the other person's name. Capitals do not
  matter. They must have opened the application on that database once, with that name. Repeat it for a third person.
- **Each card says who has it**: *Shared with Bob* on yours, *Shared by Anna* on one that somebody shared with you.
- **Everybody can change it**: tick, add, rename. When two changes cross, both are kept, as described in *Working
  offline*, and the application says so. *Refresh* (`F5`) shows what the others did.
- ***Stop sharing*** takes it back from everybody. On what somebody shared with you, *Leave* replaces *Delete*: you no
  longer see it, and it stays with its owner. An owner who deletes a list or a catalog deletes it for everybody.
- **A list made from a shared catalog is a copy.** It belongs to whoever made it, is shared with nobody to begin with,
  and stays when the catalog changes or is no longer shared.

**Names are not passwords.** Whoever has the connection string can read and change everything in the database, with or
without the application. Share the database only with people you trust.

Nothing is shared from the file on this computer: there is nobody else in it.

## Using it on the desktop

- **Tick things off.** Click a row, anywhere on it. The header counts the whole list, each card
  counts its own, and a finished category is marked.
- **Reset a list** for the next trip with *Untick everything*, on one category or on all of them.
- **Fold a category** by clicking its heading. Which cards are folded is remembered per list.
- **Edit mode** (the pencil, `Ctrl+E`) reveals everything structural: add, rename in place,
  delete, the move buttons, a quick-add box per category, and a grip to drag rows and cards
  around. The everyday view stays a clean checklist.
- **Undo** the last deletion with `Ctrl+Z`. Deleting a category that still holds items asks
  first.
- **Lists** (the first page) holds every list: create, open, rename, duplicate,
  delete, import and export. *Open* shows the list in the same place, and the arrow beside its name goes back to all of
  them. The application starts where you left it: on the open list, or on all of them.
- **Catalogs** (the second page) hold everything you might ever need, such as all you could pack for a
  holiday, with nothing to tick. They open and close like a list. *Save as catalog*, in a list's ⋮ menu, makes one from
  a list.
- **New list from a catalog**: *New list…* on a catalog, or the books icon on the Lists page, then
  pick what you need this time. The list is a copy: editing the catalog later never changes it.
- **Add from a catalog…** (the books icon on the open list) picks more items for it. What the list
  already holds is shown, and cannot be picked twice.
- **Drop a `.json` or `.md` file on the window** to add it to your lists.
- **Refresh** (`F5`, or the arrows on the Lists page) reads the lists again from the database.
- **Offline**, while the remote database gives no answer, a strip above the page says so, and why. Go on working: see
  *Working offline*. *Try again*, in the strip, does what `F5` does.
- **Language**, in *Settings*, is English until you choose *Français*, whatever language the computer is in.

### Keyboard

| Shortcut | What it does |
|---|---|
| `Ctrl+N` | New list |
| `Ctrl+O` | Import a file into your lists |
| `Ctrl+S` | Export the open list as JSON |
| `Ctrl+Shift+S` | Export the open list as Markdown |
| `Ctrl+E` | Edit mode on or off |
| `Ctrl+Z` | Undo the last deletion |
| `F5` | Read the lists and the catalogs again from the database |

Everything reachable by pointer is reachable by keyboard: the move buttons do what the drag grip
does, and every icon-only button carries an accessible name.

## On Android

The phone application is called **Enigma tasks** and needs Android 7.0 or later. It does what the
desktop does, laid out for a phone, and follows the phone's dark mode.

- **The bar at the bottom** goes to the three main pages, *Lists*, *Catalogs* and *Settings*, from anywhere. Each one
  stays where you left it; tap it again to go back to its first page.
- **Lists** holds every list with its progress. **+** creates one, the arrow into a page imports some, and each list's
  ⋮ menu renames, duplicates, exports, moves or deletes it.
- **Your own order**: hold a list or a catalog, then drag it. They are sorted by name until you move one. After that they
  stay where you put them, and a new one goes last. The order is kept on the phone: other devices, and other people, have
  their own.
- **Categories and items** are dragged the same way, in a catalog, and in a list while the pencil is on. The cards fold
  while you drag a category, and an item can go to another category. *Move up* and *Move down*, in every ⋮ menu, do the
  same one step at a time.
- **Catalogs** hold everything you might ever need, such as all you could pack for a
  holiday, with nothing to tick. *Save as catalog*, in a list's ⋮ menu, makes one from a list.
- **New list from a catalog**: **+** → *From a catalog…*, then pick what you need this time. The list is
  a copy: editing the catalog later never changes it.
- **Add from a catalog…**, in the open list's ⋮ menu, picks more items for it. What the list already
  holds is shown, and cannot be picked twice.
- **Refresh** (the arrows on the Lists page and on the Catalogs page) reads the lists, or the catalogs, again. While
  the remote database is in use, the phone also reads both by itself when the application comes back to the foreground.
- **Offline**, such as in a shop without a network, a strip above your lists and catalogs says so for as long as it lasts.
  Go on ticking, adding and deleting: it is all sent later, see *Working offline*. *Try again*, in the strip, asks the
  remote database at once, and says why when it still does not answer.

- **Language**, in *Settings*, is English until you choose *Français*, whatever language the phone is in.
- **Database**, in *Settings*, says where your lists are: on the phone, or in the remote PostgreSQL
  database you also use on your computer. Turn *Use a remote database* on, then *Set up* asks for the same
  three things as the desktop; everything said in *Remote database* above holds here too. The password is
  encrypted with a key that never leaves the phone's Android Keystore, and is left out of Android's
  backups, so a phone restored from one asks for it again. So is the copy for *Working offline*, which comes back
  from the server.
- **Back up** in the same section: *Export everything* writes every list and catalog to one file, *Import a
  backup* adds one or more such files. It is the desktop's file: see *Backing up, and moving between databases*.
- **Share a list or a catalog** of the remote database with *Share…* in its menu, as on the desktop: see *Sharing a list
  or a catalog*.

On the phone, lists and catalogs are in a SQLite database in the application's private storage, so Android asks
you nothing. The application's one permission, network access, is granted at installation and used only for
the remote database. To move one between the phone and the desktop, export it on one and import it on the other;
a catalog travels as a list file with nothing ticked. **Uninstalling the application deletes its
lists**, those of the remote database excepted: *Export everything* first.

An update over version 2 or earlier, which kept one file per list, brings its lists and catalogs into
the database the first time it starts.

### Building it

You need the Android workload, an Android SDK with platform 36, and a JDK 17 or 21:

```bash
dotnet workload install android
export ANDROID_HOME=~/Android/Sdk JAVA_HOME=/usr/lib/jvm/java-21-openjdk

dotnet build src/Enigma.Tasks.Android -t:Run        # on a connected phone or a running emulator
dotnet build src/Enigma.Tasks.Android -c Release    # an .apk to install yourself
adb install -r src/Enigma.Tasks.Android/bin/Release/net10.0-android/io.github.enigmalibs.mobiletasks-Signed.apk
```

That Release `.apk` is signed with this machine's debug key, which is fine for your own phone. Android
only updates an application with a package signed by the same key, so a release is signed with yours. One command
builds it, `artifacts/Enigma.Tasks-X.Y.Z.apk`:

```bash
packaging/android/android-signed-apk.sh          # --help lists the options
```

On Windows it is `packaging\android\android-signed-apk.bat`. Like the one that builds the MSI, it starts with
`git clean -dxf`, but it stops when that would delete a new file of yours, and it keeps `artifacts/`. Without a key of
your own, `--debug-key` signs with this machine's debug key. [docs/RELEASE-ANDROID.md](docs/RELEASE-ANDROID.md) has the
rest. A Debug `.apk` installed by hand does not start: use `-t:Run`.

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

### Backup — every list in one file

```json
{
  "format": "enigma-tasks-backup",
  "version": 1,
  "lists": [
    { "schemaVersion": 1, "name": "Groceries", "categories": [ { "id": "c1", "name": "Fruit", "items": [ { "id": "i1", "text": "Apples", "done": true } ] } ] }
  ],
  "catalogs": []
}
```

What *Export everything…* writes, indented throughout. Each entry of `lists` and `catalogs` is a list file, read with
the rules above. One bad entry and nothing is imported: the message says which one. A file of more than 16 MB, or with
a `version` greater than 1, is refused.

## Working on it

```bash
dotnet build Enigma.Tasks.slnx                 # must stay at zero warnings
dotnet test --solution Enigma.Tasks.slnx       # 1183 tests
```

```
src/Enigma.Tasks.Core     the model: categories, items, validation, JSON, Markdown, the database
src/Enigma.Tasks.Desktop  the desktop application: services, ViewModels, views, theme
src/Enigma.Tasks.Mobile   the phone's whole interface, as a plain library that needs no Android tools
src/Enigma.Tasks.Android  the Android application around it: activity, manifest, icon
database/                 the script that creates the tables on a PostgreSQL server
tests/                    xUnit v3 suites for the first three, with headless Avalonia render tests
packaging/                the icon, and a folder per platform: the Linux installer, the MSI, the signed .apk
docs/                     the roadmap, the plans, a record per completed piece of work, the runbooks
```

The solution build skips `Enigma.Tasks.Android`, so it and the tests run on any machine. Build that
project yourself after touching it.

The model layer knows nothing about the UI, and the UI layer decides nothing about what a move or
a toggle means. That is what lets the compatibility guarantee be a test rather than a hope.

Built with [Avalonia](https://avaloniaui.net), `Enigma.Avalonia.Desktop`,
`Enigma.Avalonia.Mobile` and `Enigma.Icons.Avalonia`. MIT licensed — see `LICENSE.md`.
