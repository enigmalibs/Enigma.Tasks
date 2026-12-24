# FEATURE-EAB8 — Share a catalog with another person

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-eab8-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-24-feature-eab8

## Objective

On the remote database, somebody shares one of their catalogs with another person by typing that person's
name, exactly as they share a list. Both then see it, change it and build lists from it. The owner can stop
sharing; the other person can leave. Each card says who a catalog is shared with, or who shared it.

## Context & constraints

- FEATURE-E350 did this for lists and left catalogs out. FEATURE-02E1 had decided so without asking; the
  user has now asked for it, with the other person allowed to change the catalog.
- **Everything below the screens is there already**, and is not to be written again:
  - a catalog is a row of `lists` with `kind = 'catalog'`, and `list_members` refers to that table whatever
    the kind;
  - `SqlListRepository.ShareAsync`, `StopSharingAsync`, `DeleteAsync` (which only leaves, for a member) and
    `UpdateAsync` go by the list's identity, and `GetAllAsync(ListKind.Catalog)` already returns the
    catalogs shared with the user, with their `ListSharing`;
  - `CatalogStore` inherits `WorkspaceStore`, and on both applications `CatalogActions` inherits
    `ListActions`: `ShareAsync`, `StopSharingAsync`, leaving, `RefreshAsync` and the reload of something
    changed elsewhere work on catalogs as they are.
- What is missing is on the pages: the commands, the caption, *Leave*, a way to refresh, and sentences that
  say "list".
- A list built from a catalog is a copy. It belongs to whoever built it, whoever the catalog belongs to, and
  stays when the catalog is no longer shared.
- The application is not live: nothing is converted, and there is no migration script.

**Rules for every phase**

- `dotnet build Enigma.Tasks.slnx` ends with zero warnings and zero errors, XAML warnings included.
  `dotnet test --solution Enigma.Tasks.slnx` passes.
- Every `using` at file scope. No MVVM source generators. XML documentation on public members. The
  applications do not use `ConfigureAwait(false)`.
- Every word on screen is a constant in the application's `Resources/Strings.cs` (Desktop: formatted ones in
  `Resources/Messages.cs`; Mobile: format strings in `Strings.cs`).
- In tests the shared database is one temporary SQLite file opened under two names; no network.
- `README.md`'s test count (808 today) is set to the number the run prints.

## Decisions

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What may the other person do? | Everything on the content and the name, as on a list. *Delete* is *Leave* for them; no *Share…* | The user's choice; the rule the storage already applies | Read-only catalogs: a right the storage does not have |
| The database schema | No table, column or index changes, and it stays at version 2. The comments of `create-database.sql` say that catalogs are shared too, and so do those of `SqliteDatabase.cs` | The tables already hold it. Another version number would set every local file aside for nothing | A `catalog_members` table: the same thing twice |
| The sentences that say "list" | One neutral sentence for both kinds | No second set of strings, and nothing to choose at run time | A catalog variant of each: four more strings per application, and a way to pick them |
| Seeing what somebody else shared or changed | A *Refresh* button on the Catalogs page of both applications | On the phone, *Refresh* on the Lists page reads the lists only: a catalog just shared would wait until the application comes back to the foreground | Having the Lists page read both: the button would still be missing where the user looks |
| Two catalogs of the same name when picking | Somebody else's says `Shared by Anna` in the selector (Desktop) and in the chooser (Mobile) | Two people both having a "Holidays" is likely, and nothing else tells them apart | Renaming one of them automatically |
| The caption's text | One method per application, used by both cards | It would otherwise be written a second time | A base class for the two cards: they share little else |

## Design

**On the card**, from `Entry.Sharing`: the five members the list's card has, with the same names and values
(`IsOwner`, `CanStopSharing`, `SharingText`, `HasSharingText`, `DeleteLabel`).

**The catalog card's menu**, entries that are shown:

| | Desktop | Phone |
|---|---|---|
| Owner, not shared | Rename… · Duplicate · Share… · Export as JSON… · Export as Markdown… · Delete… | Rename · Duplicate · Share… · Export as JSON · Delete |
| Owner, shared | the same, with *Stop sharing* after *Share…* | the same, with *Stop sharing* after *Share…* |
| Member | Rename… · Duplicate · Export as JSON… · Export as Markdown… · Leave | Rename · Duplicate · Export as JSON · Leave |

**The sentences that change**, on both applications, for lists as well. Those not listed here (`Shared`,
`AlreadyShared`, `UnknownUser`, `Self`, the titles, `You left "…"`) already suit both kinds.

| Constant | Today | Becomes |
|---|---|---|
| `Strings.ShareNotOwner` | `Only the person who shared this list can share it further.` | `Only the person who shared it can share it further.` |
| `StopSharingMessage` | `Bob will no longer see it. It stays in your lists.` | `Bob will no longer see it. It stays with you.` |
| `NotYours` (Desktop), `ListNotYours` (Mobile, renamed `NotYours`) | `"Holidays" is not one of your own lists any more.` | `"Holidays" is not yours any more.` |
| `LeaveMessage` | `It disappears from your lists and stays with Anna, who shared it.` | `You will no longer see it. It stays with Anna, who shared it.` |
| `LeaveFailed` (Mobile only) | `The list could not be left: {0}` | `"{0}" could not be left: {1}` |

**The comments of the two schemas**, `create-database.sql` and `SqliteDatabase.Schema`, the same words in both:

```sql
-- Who the lists and the catalogs belong to. The key is the name as it is compared: trimmed and in lower case.
CREATE TABLE users (

-- The lists and, by their kind, the catalogs: both are owned and shared the same way.
CREATE TABLE lists (

-- Who else sees a list or a catalog, its owner aside.
CREATE TABLE list_members (
```

## PHASE01 — Desktop: share a catalog, stop sharing, leave

**Status:** DONE
**Branch:** `feature/feature-eab8-phase01-desktop-catalog-sharing`

1. `database/postgresql/create-database.sql` and `src/Enigma.Tasks.Core/Storage/Sqlite/SqliteDatabase.cs`:
   *Design*'s comments. No statement changes, `SchemaVersion` stays 2, and `PostgresCreationScriptTests`
   passes untouched.
2. `src/Enigma.Tasks.Desktop/Resources/Strings.cs` and `Messages.cs`:
   - *Design*'s sentences;
   - `Strings.SharedByFormat = "Shared by {0}"`, which `Messages.SharedByCaption` formats with;
   - `Messages.SharingCaption(ListSharing sharing)`: what `ListCardViewModel.SharingText` computes today
     (somebody else's: `SharedByCaption`; one's own and shared: `SharedWithCaption`; otherwise empty). The
     list's card calls it.
3. `ViewModels/Pages/CatalogCardViewModel.cs`: `ShareCommand`, `StopSharingCommand`, the five members, and a
   `Refresh()` that raises `Name`, `Composition` and the five.
4. `ViewModels/Pages/CatalogsPageViewModel.cs`, after `ListsPageViewModel`:
   - `public async Task ShareAsync(CatalogCardViewModel card)` and
     `public async Task StopSharingAsync(CatalogCardViewModel card)`: the same prompt and question, the
     catalogs' actions, then `card.Refresh()`;
   - `DeleteAsync`: when `!card.IsOwner`, the *Leave* question, confirmed with `Strings.Leave`;
   - `RefreshCommand`: `_actions.RefreshAsync()`.
5. `Views/Pages/CatalogsPageView.axaml`:
   - *Refresh* first in the header's buttons, as on the lists page (`ArrowsClockwise`, `Strings.Refresh` as
     tooltip and accessible name);
   - under the composition line, the lists page's caption: a `Grid` shown when `HasSharingText`, the `Users`
     icon and `SharingText`;
   - in the menu, after *Duplicate*: *Share…* (`UserPlus`, shown when `IsOwner`) and *Stop sharing*
     (`UserMinus`, shown when `CanStopSharing`); the last entry's `Header` becomes `{Binding DeleteLabel}`.
6. `Views/Pages/PickItemsPageView.axaml`: in the catalog selector's item template, after the name, a caption
   shown when `!Sharing.IsOwner`: `Sharing.OwnerName` with `Strings.SharedByFormat`.
7. `README.md`:
   - *Sharing a list* becomes *Sharing a list or a catalog*, with the reference to it in *On Android*. It
     says that a catalog's menu has the same *Share…*, that everybody it is shared with can change it, and
     that a list built from it is a copy which belongs to whoever built it and stays when the sharing stops;
   - its last sentence keeps only that nothing is shared from a database kept on one computer;
   - the backup file holds "your lists and catalogs, and those shared with you"; `F5` reads "the lists and
     the catalogs".

   `RELEASENOTES.md`, 3.0.0: the sharing bullet names catalogs, on the desktop.
8. Tests.
   - Core, `CatalogStoreTests`, with Anna and Bob over one file: a catalog Anna shares is in Bob's catalogs
     with `OwnerName` Anna, and not in his lists; what Bob saves, Anna reads; Bob's delete only leaves; after
     *Stop sharing* Bob has no catalog, and the list he built from it is still there.
   - `CatalogsPageViewModelTests`, over the stand-in remote file, after the cases of `ListsPageViewModelTests`:
     sharing with ` bob ` gives `Shared with Bob` and one success report, and Bob's page shows
     `Shared by Anna` after `RefreshCommand`; an unknown name and a server that fails share nothing and say
     why; a dismissed prompt does nothing; *Stop sharing* asks first; on Bob's side the label is *Leave*, the
     question is the *Leave* one, and Anna keeps the catalog.
   - A render test of the page: the caption, and *Design*'s menu, for the owner before and after sharing and
     for the member.
   - `PickItemsPageViewModelTests`: with a catalog of the same name on each side, the selector says
     `Shared by Anna` on hers only.
   - The two assertions of `ListsPageViewModelTests` on sentences that changed.

Acceptance: the suites pass; `git diff` on `create-database.sql` shows comment lines only; the README no longer
says that catalogs are not shared.

## PHASE02 — Phone: share a catalog, stop sharing, leave

**Status:** TODO
**Branch:** `feature/feature-eab8-phase02-phone-catalog-sharing`

`Enigma.Tasks.Mobile` only: PHASE01 with the phone's services.

1. `Resources/Strings.cs`: *Design*'s sentences. `Services/ListActions.cs`: `NotYours` under its new name, and
   `LeaveFailed` given the name, then the reason. `ListActionWording` does not change.
2. `ViewModels/Pages/ListCardViewModel.cs`: the caption's text moves to
   `internal static string FormatSharing(ListSharing sharing)`, as `CatalogCardViewModel.FormatItemCount` is
   shared today.
3. `ViewModels/Pages/CatalogCardViewModel.cs`: `ShareCommand`, `StopSharingCommand`, and the five members, set
   in `Refresh()`.
4. `ViewModels/Pages/CatalogsPageViewModel.cs`: `ShareAsync` and `StopSharingAsync` as on the Lists page,
   `DeleteAsync` with the *Leave* question for a member (`destructive: true`), and `RefreshCommand` over
   `_actions.RefreshAsync()`.
5. `Views/Pages/CatalogsPage.axaml`: `RefreshButton` first in the top bar, as on the Lists page; the caption
   under the name and the count; *Share…* and *Stop sharing* after *Duplicate*; the last entry's `Header`
   bound to `DeleteLabel`.
6. `ViewModels/Pages/CatalogChoiceViewModel.cs` and `Views/Pages/ChooseCatalogPage.axaml`: `SharedByText`
   (`Shared by Anna` for somebody else's catalog, otherwise empty) and `HasSharedByText`, set in `Refresh()`;
   the caption under the name.
7. `README.md`, *On Android*: the sharing bullet and *Refresh* name catalogs. `RELEASENOTES.md`: PHASE01's
   bullet names the phone too.
8. Tests: `CatalogsPageViewModelTests` with PHASE01's cases, through `TempApp.StartSharedAsync`;
   `NewListFromCatalogTests` for the chooser's caption; `SharedListRenderTests` gains the Catalogs page, in
   both themes, with *Design*'s menu and the *Refresh* button; the assertions of `ListsPageViewModelTests` and
   `ListActionsTests` on sentences that changed.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors.

## Out of scope

- Read-only sharing. Handing a catalog over to another owner. Removing one member among several.
- Sharing a catalog along with the lists built from it, or updating those lists when the catalog changes.
- Notifications that a catalog was shared or changed: it appears at the next start or *Refresh*.
- The question asked before an owner deletes something shared does not say that the others lose it too, and
  the phone's says "removed from this phone" even on the remote database. Both are true of lists today
  (`docs/done/FEATURE-E350-PHASE01.md`, `-PHASE02.md`) and are better settled for both kinds at once.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authentication/authorization | As for lists: the application enforces owner and member rights, the database does not, and the README's warning that names are not passwords covers both |
| Input validation & abuse cases | The typed name takes the path it takes for a list: `Profiles.Key`, then a parameterised lookup |
| Performance & scalability targets | No query added: a catalog's members are already read with it |
| Concurrency | A save made from an old version is refused, the catalog is read again and the user told, as for lists. Somebody picking from a catalog that changes meanwhile gets what is on their screen |
| Error handling & resilience | The actions already report a server that fails; tested on the catalogs too |
| UX edge cases | Prompt dismissed; already shared; one's own name; the local database; two catalogs of the same name; a catalog open while its owner takes it back (the editor closes, as for one that was deleted) |
| Accessibility & internationalization | Menu entries carry text and icon, *Refresh* has an accessible name, the captions are text. English only |
| Observability | None added |
| Data migration & compatibility | None: the application is not live and no table changes |
| Deployment & operations | Nothing to run again: a database made with today's script already works |
| Licensing & third-party dependencies | None added |
| Testing | Two names over one temporary file, in Core and on both applications; render checks of the caption and the menu |
| Documentation | README, release notes, the comments of `create-database.sql` |
