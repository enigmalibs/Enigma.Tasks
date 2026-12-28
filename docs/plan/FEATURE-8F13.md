# FEATURE-8F13 — Offline mode for the remote database

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-28-offline-mode

## Objective

In a shop without a network, the phone shows no list when the lists are in the remote database. From now on both
applications keep a copy of the remote lists on the device. When the server does not answer they work from it: lists
are read, ticked, changed, created and deleted as usual. What was done is sent once the server answers again, merged
with what others did meanwhile. The interface says when it is offline.

## Context & constraints

- `ActiveListRepository` picks the local or the remote `IListRepository` at each call. The remote one is a
  `SqlListRepository` over `PostgresDatabase`. FEATURE-02E1 left working offline out of scope: a server that does not
  answer means empty lists and a message.
- A save names the version it was made from; the server refuses it when somebody else saved first. Nothing merges.
- `tasks.db` holds the lists *of this device*, which are other lists: the copy must not go there. Its schema version
  cannot be raised either, as a file of an earlier version is set aside.
- The PostgreSQL tables are made by hand by the user: they do not change.
- `SqlListRepository` is the only writer, and gives categories and items identities that survive a rename and a move:
  they are what a merge can go by.
- Npgsql waits up to 15 seconds for a connection. Without any network it fails at once.
- The Android build is trimmed: JSON goes through source-generated contexts.

**Rules for every phase**: the solution builds with zero warnings and its suite passes; `README.md`'s test count is the
number the run prints; every text exists in English and in French; Core awaits with `ConfigureAwait(false)`, except the
services that say they live on the user interface's thread.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Is a local database beside the remote one the right idea? | Yes, with two additions: it remembers what the server last had, and changes are merged on the way back | The queries of the draft cover the way out. The way back needs a common ancestor, or one side's changes are lost | Reading only while offline: ticking is the point in a shop |
| Where the copy is | A second SQLite file, `remote.db`, beside `tasks.db` | Other lists, another life: it can be made again from the server | `tasks.db`; the settings file |
| Its shape | One row per list, its content as JSON, with the server's version and content beside it | Always read and written whole; "changed here" is then a comparison of two columns | The server's six tables again, twice: once for here, once for the ancestor |
| When it is written | Before the server, always | Android can end the process while a server is waited for; an answer that is lost costs nothing | After the server; only once offline, when it is too late to have a copy |
| Versions | The application sees the copy's, which only grow when the content here changes; the copy knows the server's | What is on screen stays valid when a change is sent later | The server's, wrong after the first save offline |
| Two changes to one list | Three-way merge, by identity, field by field; a change wins over a deletion; when both changed the same field, the one being sent wins | Ticking in the shop while somebody adds milk at home must keep both | Refusing the later one, as until now; last writer wins |
| Online conflicts | Merged the same way, and the lists read again | One path. A change must not fare worse with a network than without | Keeping the refusal for them |
| A list deleted by its owner meanwhile | Stays deleted, and the user is told | The existing rule: a deleted list is not brought back | Making it again under the user's name |
| What counts as offline | The server did not give the lists, whatever the reason | An expired password must not hide the lists in a shop either. The reason is shown | Only network failures |
| When the server is asked again | Every 30 seconds while a network failure lasts, on *Refresh*, when the phone's application comes back, after a change of connection | No permission, no platform code. A refused password is not tried in a loop | Android's connectivity events: a permission, and a network is not a server |
| A server that just failed | Not asked again for 5 seconds | Lists and catalogs are read one after the other: one timeout, not two | — |
| Start of the application | The copy at once, then the server | 15 seconds of an empty page is the very problem | Waiting for the server first |
| Whose copy | Kept per server, port, database and name. Another connection's is dropped once the new one was read, but for what was never sent | Nothing typed for one database may ever go to another | One copy, whatever the connection |
| Removing the connection | Drops the copy, but for what was never sent | The user asked to forget it | Leaving other people's lists on the device |
| Sharing offline | Refused, with a sentence | Only the server knows who there is | Queuing it |
| Offline before the server ever answered | As before: no lists, and the reason | There is nothing to work from | Accepting new lists that could not be shown after a restart |
| Android's backup | Leaves the copy out | It comes back from the server; an old one would send old changes again | Backing it up |
| How it is shown | A strip on every page that shows lists, for as long as it lasts, with *Try again* | A message that goes away is not a state | A snackbar; an icon alone |

## Design

`Enigma.Tasks.Core`:

- `Operations/ListMerge.cs` — `Merge(origin, mine, theirs)`, pure.
- `Storage/Offline/ServerCopy.cs` — the file: one row per list and per connection.
- `Storage/Offline/ServerSync.cs` — the conversation with the server: sends what changed here, merges, takes what
  changed there.
- `Storage/Offline/OfflineListRepository.cs` — the `IListRepository` the application uses: the copy first, then the
  server if it answers.
- `Storage/Offline/ServerStatus.cs` — whether the server answers, and why not; raises `Changed`.
- `Services/Reconnector.cs` — asks again.

A row of the copy is *pending* when the server does not have the list yet, when its content is not what the server has,
or when the list was deleted here.

## PHASE01 — Merge two versions of a list

**Branch:** `feature/feature-8f13-phase01-merge-lists`
**Status:** DONE

1. `ListMerge.Merge(TaskList origin, TaskList mine, TaskList theirs)`: a new list; the three are left as they are.
2. Name, category name, item text, item tick, item's category: whoever changed it wins; both, then `mine`.
3. An item or a category only one side has: added there, or deleted on the other. Deleted, it goes, unless the side
   that still has it changed it. A category stays as long as an item of the result is in it.
4. Order: that of `theirs`, unless `mine` moved something; what only the other side has goes after what it followed
   there.
5. Tests: each rule from both sides; the shop case; no identity twice; merging again changes nothing.

**Acceptance criteria**: ticks made on one side and items added on the other are all in the result. A list changed on
one side only comes out as that side has it.

## PHASE02 — Keep a copy of the remote lists

**Branch:** `feature/feature-8f13-phase02-server-copy`
**Status:** TODO

1. `SqliteDatabase` can be given another schema and version (internal constructor).
2. `DataLocation.ServerCopyPath`: `remote.db` beside the database.
3. `ServerCopy`: read a kind (nothing when it was never read whole), add, save, delete, list what is pending, settle
   what was sent, receive what the server has, set the sharing, remove, forget other connections.
4. A change made while another one was being sent is not lost: settling merges it.
5. Tests, over a real file.

**Acceptance criteria**: a list saved in the copy is pending until it is settled; receiving the server's lists never
touches a pending one; one connection's lists are never seen by another.

## PHASE03 — Work from the copy when offline

**Branch:** `feature/feature-8f13-phase03-offline-repository`
**Status:** TODO

1. `ServerUnavailableException`, for the failures that can end by themselves; `ListRefusedException`, for a content the
   server will never take.
2. `ServerStatus`, `ServerSync`, `OfflineListRepository`, registered for both applications.
3. `UpdateResult.Merged`, which the store reports as a list to read again; the sentence says that both were kept.
4. `ConnectionEditor.RemoveAsync` drops the copy. The Android backup rules leave it out.
5. Tests: read, change, add and delete offline; sent on the next read; merged; gone; an answer that was lost; a refused
   content; the connection changed in between; sharing refused; never read before.
6. `README.md`: *Remote database*, *Sharing*.

**Acceptance criteria**: with a server that stops answering, everything but sharing works, and the server has it all
after the first read that succeeds. Without a saved connection nothing changes.

## PHASE04 — Start from the copy, reconnect

**Branch:** `feature/feature-8f13-phase04-reconnect`
**Status:** TODO

1. `IListRepository.GetKeptAsync`, `IListReader.LoadKeptAsync`, `IActiveListService.ShowKeptAsync`: what is on the
   device, without asking anybody.
2. `Library.LoadAsync` and `DatabaseSwitcher.ReloadAsync` show it first. The two shells then read the server.
3. `DatabaseSwitcher.ReloadAsync` returns why the server did not answer, and keeps the lists of the copy.
4. `Reconnector`: every 30 seconds while the status says that it is worth it; paused with the phone's application.
5. Tests, with the manual clock.

**Acceptance criteria**: with a copy and a server that hangs, the lists are on screen before it answers. Once a server
answers again, the lists are up to date within 30 seconds without a gesture.

## PHASE05 — Phone: show the offline mode

**Branch:** `feature/feature-8f13-phase05-phone-offline`
**Status:** TODO

1. A strip above the tabs of the shell, or at the top of the pages that show lists: an icon, a sentence, *Try again*.
2. *Try again* and *Refresh* say why when the server still does not answer.
3. Tests, on the headless platform: shown and hidden with the status, in both languages, covering nothing.
4. `README.md`: *On Android*.

**Acceptance criteria**: offline, every page that shows lists says so. Online, nothing takes room. The Android project
builds in Release with zero warnings.

## PHASE06 — Desktop: show the offline mode

**Branch:** `feature/feature-8f13-phase06-desktop-offline`
**Status:** TODO

1. The same strip above the page, with the reason: there is room for it.
2. *Try again* and `F5` say why when the server still does not answer.
3. Tests, on the headless platform. `README.md`: *Using it on the desktop*.

**Acceptance criteria**: as for the phone.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authentication/authorization | The copy is in clear, as `tasks.db` is, in the same private folder. No password in it. Said in the README |
| Input validation & abuse cases | Every statement has parameters. A content the server refuses is kept, reported, and does not hold up the others |
| Performance & scalability targets | A save adds one local transaction, about a millisecond. A read sends as many statements as before, and one more read only when something was sent |
| Concurrency | One conversation with the server at a time; local writes never wait for it. Each change of the copy is one immediate transaction, so two windows of the desktop can share the file |
| Error handling & resilience | The subject. An answer that is lost, a process that is ended and a change made while sending each have a test |
| UX edge cases | Never read, offline, still offline after *Try again*, back, merged, gone |
| Accessibility & internationalization | The strip has text, not only a colour; its button has a name. English and French |
| Observability | Each failure is logged once when it changes the status; neither names of lists nor connection strings |
| Data migration & compatibility | No change to `tasks.db`, to the server's tables or to exported files. 3.3 and this version can use the same server |
| Deployment & operations | None. The first start with a network fills the copy |
| Licensing & third-party dependencies | None added |
| Testing | Files stand in for the server, as in the existing suites. There is no PostgreSQL server here |
| Documentation | `README.md`. The release notes belong to the release |

## Out of scope

- Sending from the background, with the application closed: Android's job scheduler, for a later item.
- Marking each list that still has to be sent.
- Live updates while online.
- Sharing offline.
- A release: version number and release notes.
