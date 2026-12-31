# FEATURE-107C — Desktop: small rail, lists open in place

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-107c-phaseNN-<slug>`, one per phase
**Run:** feature/2027-01-01-desktop-navigation

## Objective

On the desktop, *Open* on a list shows it inside *Lists*, with a button at the top to go back to all of them, exactly as
a catalog does inside *Catalogs*. The *Checklist* page is gone. The navigation on the left is the narrow bar of icons of
Enigma.TextEditor, with *Lists*, *Catalogs* and *Settings*.

## Context & constraints

- **The desktop application only.** The phone and what `Enigma.Tasks.Core` does stay as they are.
- `CatalogsPageView` is the model: the cards (`OverviewPageView`) and the open one's editor (`ChecklistPageView`) in one
  page, one of them shown. "Open" is `IKnownLists.Current`, "back" is `Open(null)`.
- **The desktop never had "no list open" while there were lists.** `LastListService` opens the last one, or the first,
  each time nothing is open, *and that includes every refresh*: `F5`, the arrows, and the attempt every 30 seconds while
  offline. Left as it is, each of them would throw the user back from the cards into a list.
- `DatabaseSwitcher` empties the application before it reads the other database: that closes the open list too, and must
  not make the application forget which one it was (`AfterADatabaseThatFailed_TheListThatWasOpenOpensAgain`).
- The navigation service finds the rail's entry by the type of the page's view, so *Lists* and *Catalogs* each need a
  view of their own.

## PHASE01 — Lists open in place, like catalogs

**Status:** DONE

1. `ListsPageView`: the cards, and the open list in their place. `IsOpen` and `IsBrowsing` move up from
   `CatalogsPageViewModel` to `OverviewPageViewModel`; `ListsPageViewModel` gets the open list's `Editor`.
2. `ChecklistPageViewModel` always has its way back, called "Back to the lists" or "Back to the catalogs". Its "no list
   open" state goes, with its texts: nothing shows it any more.
3. `ShellPage.Checklist`, its entry in the rail and its texts go. Whatever led there leads to *Lists*: `Ctrl+N`,
   `Ctrl+O`, a file dropped on the window, the end of a pick.
4. `LastListService`: opens the list that was open last, never another. Going back to the cards is remembered as well.
5. The bar that marks the open one among the cards goes: the cards are never on screen while one is open.
6. The README's *Using it on the desktop*.

Acceptance criteria:

- The rail offers *Lists*, *Catalogs*, and *Settings* in its footer. No page is called *Checklist*.
- *Open* on a card, a new list, an import, a paste and a pick show the list with *Lists* selected in the rail. The button
  at the top goes back to the cards, whose progress is up to date.
- Going to *Settings* and back to *Lists* finds the list still open.
- A refresh on the cards stays on the cards. A list that is gone at a refresh gives the cards.
- The application starts on the list that was open when it was left, or on the cards.
- A database that fails, then the first one again: the list that was open opens again.
- Tests for each of these; zero new warnings, `AVLN*` included; a green suite.

## PHASE02 — Small navigation rail

**Status:** TODO

1. `MainWindow`: the theme of `NavigationItem` from Enigma.TextEditor's window, an icon of 20 without its label, and
   `PaneSize="44"`. The name is the tooltip and what a screen reader says, and follows the language.
2. *Lists* takes the phone's icon, `ListChecks`, in the rail and on the empty page.

Acceptance criteria:

- A test on the real window: 44 wide, three icons of 20, no text, the name as tooltip and accessible name, in English and
  in French; *Settings* at the bottom.
- Zero new warnings; a green suite.

## Out of scope

- The phone. A keyboard shortcut to go back, which *Catalogs* does not have either.
- Renaming `ChecklistPageView` and its ViewModel.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What is shown at the start | The list that was open, inside *Lists*, or the cards when the user had gone back to them | Today's behaviour, minus the page: the application goes on where it was left | Always the cards: takes away something nobody asked to lose |
| No list remembered, or it is gone | The cards | What *Catalogs* does. "The first list" is one nobody chose | The first list, as before |
| Where "went back to the cards" is kept | `LastListId` is emptied | The setting already means "the list to open"; no new one, and 3.5 reads it | A second setting; a flag in memory only, lost at the next start |
| `ChecklistPageView`'s name | Kept | It is the open list or catalog, and has been inside the *Catalogs* page since 2.0. A rename would hide the change in noise | `ChecklistView` |
| The mark of the open card | Removed | It could never be seen again | Keeping it for the last list opened, which nobody asked for |
| The rail's measures | Those of Enigma.TextEditor: 44, icons of 20, margin 1 | The request | Measures of our own |
| *Lists*' icon | `ListChecks` | Without a label, the icon has to say it, and the phone uses it. It was taken by *Checklist* until now | `Cards`, as before |
