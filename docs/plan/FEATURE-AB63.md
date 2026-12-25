# FEATURE-AB63 — Phone: tabs at the bottom

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-25-phone-tabs-french

## Objective

On the phone, a bar at the bottom of the screen goes to the three main pages, Lists, Catalogs and Settings, from
anywhere in one tap.

## Context & constraints

- Today the application has one navigation stack rooted at the Lists page. Catalogs and Settings are in that page's ⋮
  menu, where BUG-C71C moved them because the top bar has no room.
- Avalonia's `TabbedPage` draws the bar, gives the bottom safe area to it and none to the page above, and forwards the
  system back button to the current page. `Page`'s own handler runs first, so an override sees the back button before
  the current stack does.
- ViewModels are singletons and views transient. One pick session exists at a time, and it always starts in the Lists
  tab.
- **New with tabs**: the open list can be under another tab while the database is changed in Settings. Left there, its
  page, or a pick in progress, would act on entries of the database just left.
- **New with tabs**: something awaited (saving the connection, creating a list) can end while another tab is in front.
  "Go back" therefore has to name its tab.

**Rules for every phase**: the solution builds with zero warnings and its suite passes; `README.md`'s test count is the
number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The bar | A `TabbedPage` at the root, one `NavigationPage` per tab | Built in: safe areas, back button, accessibility; each tab keeps its place | A hand-made bar under the host, which would redo the safe areas; tabs inside one stack, with one title bar for three pages |
| Tab names | Lists, Catalogs, Settings | The titles of the pages they open, and the desktop's rail. "Tasks" in the request is the Lists page | "Tasks", over a page called "Lists" |
| On inner pages | The bar stays | One tap from an open list to its catalogs | Hiding it |
| Back | Dialog, then inner page, then the Lists tab, then out of the application | What Android applications with such a bar do | Leaving the application from any tab |
| Tapping the current tab | Goes back to its first page | Otherwise tapping "Lists" from an open list does nothing | — |
| Changing database | Every tab goes back to its first page | See above | Checking every command of every page |
| Swiping between tabs | Off, Avalonia's default | A swipe from the edge already goes back | On |

## PHASE01 — Three tabs, each with its pages

**Branch:** `feature/feature-ab63-phase01-tabs`
**Status:** DONE

1. `Navigation/ShellTab.cs` (Lists, Catalogs, Settings) and `Navigation/ShellTabbedPage.cs`, a `TabbedPage` with the bar
   at the bottom and the back button's order. It replaces `ShellNavigationPage`: the stacks are plain
   `NavigationPage`s.
2. `NavigationService`: `CreateRoot` builds the three stacks; `PushAsync` selects the page's tab, and for a tab's first
   page goes back to it; `GoBackAsync` takes the tab; `ResetToAsync` works in the page's tab without selecting it.
3. `DatabaseSwitcher` sends the Lists and Catalogs tabs back to their first page when it empties them. `ShellViewModel`
   does so for the tab whose content is gone.
4. `Themes/Styles.axaml`: the bar in the Enigma colours, 64 high, with an icon over each name. The snackbar is above it.
5. Tests: the three tabs and their pages; back in each case, with a dialog, on an inner page, on another tab, on the
   first page; a page opened in one tab stays there; changing the database; the bar's colours, its height and its place;
   the existing tests that look for the single stack.

**Acceptance criteria**: at 320, 360 and 411 wide each tab is inside the window and at least 48 by 48; one tap on a tab
shows its page; an open list is still open after a look at Settings, and closed after a change of database.

## PHASE02 — Lighter menus, tap again to go back

**Branch:** `feature/feature-ab63-phase02-menus`
**Status:** TODO

1. `ShellTabbedPage`: a tap on the current tab goes back to its first page.
2. `ListsPage`: the ⋮ menu only held one thing more, *Import lists*. Catalogs and Settings leave it, and
   `CatalogsCommand` and `SettingsCommand` leave `ListsPageViewModel`; *Import lists* becomes the bar's third button, as
   on the Catalogs page.
3. `README.md` (*On Android*).
4. Tests: tapping the current tab, and another one; the buttons of the Lists page.

**Acceptance criteria**: no page's menu repeats a tab; tapping *Lists* from an open list shows the lists.

## Out of scope

- The desktop, whose rail already does this.
- Remembering the tab between two starts.
