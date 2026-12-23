# FEATURE-E350 — Share a list with another person

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-e350-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-23-feature-02e1-plus-3

## Objective

On the remote database, somebody shares one of their lists with another person by typing that person's name;
from then on both see it and work on it. The owner can stop sharing; the other person can leave. Each card
says who a list is shared with, or who shared it.

## Context & constraints

- Build after FEATURE-02E1 and FEATURE-3FE9. FEATURE-02E1 already provides everything below the screens:
  `WorkspaceEntry.Sharing` (`ListSharing`: `IsOwner`, `OwnerName`, `Members`, `IsShared`),
  `IWorkspaceStore.ShareAsync` returning a `ShareResult` (`ShareOutcome`: `Shared`, `AlreadyShared`,
  `UnknownUser`, `Self`, `NotOwner`), `IWorkspaceStore.StopSharingAsync`, and a `DeleteAsync` that, for a
  member, only removes the membership. It also reloads a list somebody else changed, and offers *Refresh*.
- FEATURE-3FE9 gives each person a name, in the remote form of the settings.
- A person exists in a database once they have opened the application with their name on it. Sharing with
  a name nobody has used is an error with a sentence, not an invitation.
- In the local file there is one profile, so there is nobody to share with. The command is not hidden
  there: its "nobody called …" answer explains what is needed.
- Catalogs are not shared: this item touches the lists pages only.

**Rules for every phase**

- `dotnet build Enigma.Tasks.slnx` ends with zero warnings and zero errors, XAML warnings included.
  `dotnet test --solution Enigma.Tasks.slnx` passes.
- Every `using` at file scope. No MVVM source generators. XML documentation on public members. The
  applications do not use `ConfigureAwait(false)`. Public async methods end with
  `CancellationToken cancellationToken = default`.
- Every word on screen is a constant in the application's `Resources/Strings.cs` (Desktop: formatted ones
  in `Resources/Messages.cs`; Mobile: format strings in `Strings.cs`).
- In tests the shared database is one temporary SQLite file opened under two names
  (`new SqliteDatabase(path, "Anna")`, `new SqliteDatabase(path, "Bob")`); no network.
- `README.md`'s test count is set to the number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How is the other person chosen? | Their name is typed in the prompt both applications already have | Two or three people know each other's names; no new dialog to build | A list of everybody with check boxes (a custom dialog on each application) |
| A name nobody uses | An error saying they must open the application once with that name | No half-made users, no typo turned into a ghost | Creating the user on the spot |
| Sharing with several people | One name per *Share…*, as often as wanted | Covers "me and one or two others" | A multi-select |
| Stopping | *Stop sharing* removes everybody at once, after a confirmation | One command, no member list to manage | Removing one member at a time |
| What a member can do | Everything on the content and the name; *Delete* is *Leave* for them; no *Share…* | FEATURE-02E1's rule, shown as it is | Read-only members |
| Where does it show? | A caption on the card: `Shared with Anna, Bob` for the owner, `Shared by Jo` for a member | Visible where lists are chosen, nowhere else to clutter | A badge on the checklist page too |
| Local database | The command stays; its answer says nobody of that name uses this database | One code path, and the answer teaches what sharing needs | Hiding the command by database kind (more plumbing through three layers) |
| Is a name enough to protect a list? | It is not, and the README says so | Whoever has the connection string can read every row | Promising privacy the storage cannot give |

## Design

**Outcomes of *Share…***, the sentence both applications show (Desktop as an info bar with the title
`Strings.ShareTitle`, Mobile as a notification):

| `ShareOutcome` | Severity | Sentence |
|---|---|---|
| `Shared` | success | `"Groceries" is now shared with Anna.` — every member is named: `Anna, Bob` |
| `AlreadyShared` | information | `"Groceries" is already shared with Anna.` — the name as typed |
| `UnknownUser` | error | `Nobody called "Ana" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.` |
| `Self` | error | `That is you: type the other person's name.` |
| `NotOwner` | error | `Only the person who shared this list can share it further.` |

A prompt dismissed, or left blank, does nothing. An `IOException` is reported with its message.

**The card**, from `Entry.Sharing`:

| Member of the card's view model | Value |
|---|---|
| `IsOwner` | `Sharing.IsOwner` |
| `CanStopSharing` | `IsOwner && Sharing.IsShared` |
| `SharingText` | owner of a shared list: `Shared with ` + the members joined by `, `; member: `Shared by ` + `OwnerName`; otherwise empty |
| `HasSharingText` | `SharingText` is not empty |
| `DeleteLabel` | `Delete` for the owner, `Leave` for a member |

**Leaving**: a member's *Leave* asks `Leave "Groceries"?` / `It disappears from your lists and stays with Jo, who shared it.`
and then runs the existing delete action, which the store turns into leaving.

**Stopping**: `Stop sharing "Groceries"?` / `Anna, Bob will no longer see it. It stays in your lists.`

## PHASE01 — Desktop: share, stop sharing, leave

**Status:** DONE
**Branch:** `feature/feature-e350-phase01-desktop-sharing`

1. `src/Enigma.Tasks.Desktop/Services/IListActions.cs` and `ListActions.cs`:
   - `Task<bool> ShareAsync(WorkspaceEntry entry, string userName, CancellationToken cancellationToken = default)`:
     the store's `ShareAsync`, then *Design*'s report; `true` for `Shared` and `AlreadyShared`.
   - `Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)`:
     the store's; a failure is reported like the other actions' (`IsExpected`, `ReportAsync`).
2. `ViewModels/Pages/ListCardViewModel.cs`: `ShareCommand` and `StopSharingCommand`, built like the
   others, and *Design*'s five members. `Refresh()` also raises them.
3. `ViewModels/Pages/ListsPageViewModel.cs`:
   - `public async Task ShareAsync(ListCardViewModel card)`:
     `Dialogs.PromptAsync(_dialogs, Messages.ShareWith(card.Name), null, Strings.Share)`; `null` or blank →
     return; `_actions.ShareAsync(card.Entry, name.Trim())`; `card.Refresh()`.
   - `public async Task StopSharingAsync(ListCardViewModel card)`: `Dialogs.ConfirmAsync` with *Design*'s
     question and `Strings.StopSharing`; then the action and `card.Refresh()`.
   - `DeleteAsync`: when `!card.IsOwner`, the confirmation is *Design*'s *Leave* one, confirmed with
     `Strings.Leave`.
4. `Views/Pages/ListsPageView.axaml`:
   - on the card, under the composition line: a `StackPanel` shown when `HasSharingText`, an
     `ei:Icon Kind="Users"` at `IconSizeSmall` and a `TextBlock Classes="caption"` bound to `SharingText`;
   - in the card's menu, after *Save as catalog*: `MenuItem` `Strings.ShareMenu`, `ShareCommand`,
     `IsVisible="{Binding IsOwner}"`, icon `UserPlus`; `MenuItem` `Strings.StopSharing`,
     `StopSharingCommand`, `IsVisible="{Binding CanStopSharing}"`, icon `UserMinus`;
   - the last item's `Header` becomes `{Binding DeleteLabel}`.
5. `Resources/Strings.cs`: `ShareTitle = "Sharing"`, `ShareMenu = "Share…"`, `Share = "Share"`,
   `StopSharing = "Stop sharing"`, `Leave = "Leave"`, and the two fixed sentences of *Design*
   (`ShareSelf`, `ShareNotOwner`). `Resources/Messages.cs`: `ShareWith(string list)` →
   `Share "Groceries" with — type their name`; `SharedWith(string list, IReadOnlyList<string> members)`;
   `AlreadyShared(string list, string name)`; `ShareUnknown(string name)`;
   `SharedWithCaption(IReadOnlyList<string> members)`; `SharedByCaption(string owner)`;
   `StopSharingTitle(string list)`; `StopSharingMessage(IReadOnlyList<string> members)`;
   `LeaveTitle(string list)`; `LeaveMessage(string owner)`.
6. `README.md`: a new section **Sharing a list**, after the Database account:
   - everybody uses the same remote database — the same connection string — each with their own name; the
     same name on the phone and the computer is the same person;
   - *Share…* on a list's menu and the name of somebody who has already opened the application on that
     database; what the card then says; *Stop sharing*; *Leave*;
   - both can change the list; when two changes cross, the later one is refused, the list is read again
     and the application says so; *Refresh* (F5) reads what the other did;
   - **names are not passwords**: anyone who has the connection string can read and change every list in
     the database, with or without the application. Share the database only with people you trust;
   - catalogs are not shared.

   `RELEASENOTES.md`, 3.0.0, *New Features*: a bullet for names on a shared database and for sharing a
   list.
7. Tests. The desktop `TempApp` can be opened under a name over the stand-in remote file.
   `ListsPageViewModelTests`: after Bob has read his lists once, Anna sharing with `bob` gives the caption
   `Shared with Bob`, one success report, and Bob's store then loads the list with `Shared by Anna`;
   an unknown name reports *Design*'s sentence and shares nothing; a dismissed prompt reports nothing;
   *Stop sharing* empties the caption and Bob no longer loads the list; on Bob's side the card has
   `IsOwner` false, `DeleteLabel` `Leave`, and leaving removes his card while Anna still loads the list.
   `ListsPageViewTests`: the two menu items exist, and the caption is rendered for a shared list.

Acceptance: the suites pass; `README.md` has a `## Sharing a list` section holding the sentence about names
not being passwords.

## PHASE02 — Phone: share, stop sharing, leave

**Status:** TODO
**Branch:** `feature/feature-e350-phase02-phone-sharing`

`Enigma.Tasks.Mobile` only: PHASE01 with the phone's services.

1. `Services/IListActions.cs` and `ListActions.cs`: the two methods of PHASE01 step 1, reporting through
   `INotificationService` with *Design*'s sentences.
2. `ViewModels/Pages/ListCardViewModel.cs`: `ShareCommand`, `StopSharingCommand`, and *Design*'s five
   members as properties set in `Refresh()`, like the others there.
3. `ViewModels/Pages/ListsPageViewModel.cs`: `internal Task ShareAsync(ListCardViewModel card)` —
   `_dialogs.PromptAsync(title, "", Strings.Share, Strings.SharePlaceholder)` with the title
   `Share "Groceries" with`; `internal Task StopSharingAsync(ListCardViewModel card)` —
   `_dialogs.ConfirmAsync(title, message, Strings.StopSharing, destructive: true)`; `DeleteAsync` asks the
   *Leave* question for a member, confirmed with `Strings.Leave`.
4. `Views/Pages/ListsPage.axaml`: the caption on the card, under the progress line, shown when
   `HasSharingText`; in the card's menu, after *Save as catalog*, *Share…* (shown when `IsOwner`) and
   *Stop sharing* (shown when `CanStopSharing`), with the icons of PHASE01; the last item's `Header`
   bound to `DeleteLabel`.
5. `Resources/Strings.cs`: `ShareMenu = "Share…"`, `Share = "Share"`, `SharePlaceholder = "Their name"`,
   `StopSharing = "Stop sharing"`, `Leave = "Leave"`, and format strings for every sentence and caption of
   *Design* (`ShareWith = "Share \"{0}\" with"`, `SharedWith = "\"{0}\" is now shared with {1}."`,
   `AlreadyShared`, `ShareUnknown`, `ShareSelf`, `ShareNotOwner`, `SharedWithCaption = "Shared with {0}"`,
   `SharedByCaption = "Shared by {0}"`, `StopSharingTitle`, `StopSharingMessage`, `LeaveTitle`,
   `LeaveMessage`).
6. `README.md`, *On Android*: one bullet pointing to **Sharing a list**. `RELEASENOTES.md`: PHASE01's
   bullet names the phone too.
7. Tests: `ListsPageViewModelTests` and `ListActionsTests` with the cases of PHASE01 step 7, the phone's
   `TempApp` opened under a name over the stand-in remote file; a render test of the lists page with a
   shared card, in both themes.

Acceptance: the suites pass; `dotnet build src/Enigma.Tasks.Android -c Release` ends with zero warnings and
zero errors.

## Out of scope

- Sharing catalogs. Read-only sharing. Handing a list over to another owner.
- Removing one member among several; seeing every person of the database; inviting somebody who has never
  opened the application.
- Notifications that a list was shared with you, or changed: it appears at the next start or *Refresh*.
- Profile pictures, colours, or any account beyond a name. Passwords for profiles.
- Showing who ticked what.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authentication/authorization | The application enforces owner and member rights; the database does not, and the README says in bold that names are not passwords |
| Input validation & abuse cases | The typed name goes through `Profiles.Key` and a parameterised lookup; blank is a dismissal; one's own name and unknown names have their sentence |
| Performance & scalability targets | One short transaction per share. Members are read with the lists, in one extra query |
| Concurrency | Sharing does not change a list's version, so it never refuses the other person's save. Crossing edits are FEATURE-02E1's concern |
| Error handling & resilience | Five outcomes, five sentences; storage failures reported like every other action's |
| UX edge cases | Prompt dismissed; already shared; sharing in the local database; a member opening the menu; the owner deleting a shared list (it goes for everybody, the member being told at their next save or refresh) |
| Accessibility & internationalization | Menu items carry text and icon; the caption is text. English only; names are compared without regard to case |
| Observability | None added |
| Data migration & compatibility | None: the tables come with FEATURE-02E1 |
| Deployment & operations | Nothing to deploy. Everybody must use the same connection string |
| Licensing & third-party dependencies | None added; the icons are in the pack already referenced |
| Testing | Two names over one temporary file, on both applications; render checks for the caption and the menu |
| Documentation | README section *Sharing a list*, Android bullet, release notes |
