# FEATURE-DBFB — Phone: reorder by drag and drop

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-26-phone-drag-reorder

## Objective

On the phone, whatever has an order is moved with the finger: hold it, then drag it. That goes for lists, catalogs,
categories and items. Lists and catalogs, always sorted by name until now, get an order the user decides.

## Context & constraints

- `ActiveListService` sorts lists and catalogs by name. The database has no position for them: only categories and items
  have one.
- A new column is schema version 3. `SqliteDatabase` sets a file of an earlier version aside, `PostgresDatabase` refuses
  one, and the PostgreSQL tables are made by hand.
- On the phone, categories and items move with *Move up* and *Move down* in their ⋮ menu, in edit mode on a list and
  always on a catalog.
- `ListOperations.MoveCategoryToSlot` and `MoveItemToSlot` already do what a drop needs. A slot is a gap between rows as
  they are drawn, the dragged one among them.
- A list scrolls with the finger. `ScrollGestureRecognizer` takes the pointer once it has moved by the touch slop, and a
  `GestureRecognizer` that takes it first keeps it, from the scroller and from the button under the finger.
- Avalonia's own `Holding` event is no use here: it does not give the pointer, and four pixels cancel it.

**Rules for every phase**: the solution builds with zero warnings and its suite passes; `README.md`'s test count is the
number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where to keep the order of lists and catalogs | The phone's settings, by identity | No schema change, for something each person decides for themselves, shared lists included | A position in the database: local files set aside, PostgreSQL tables made again, 3.2 refused |
| One order or two | One sequence, for lists and catalogs of both databases | Identities are unique, and only the relative order counts. A move keeps the places of what is not shown | One per kind and per database |
| What the order does not name | Comes after, by name | A new category also goes last. Nothing changes for somebody who never moves a list | At the top; by name among the others, which means nothing once they are moved |
| What starts a drag | Holding the card, the heading or the row, for as long as Android says a long press is | The request | A grip, as on the desktop: a column of the narrow screen |
| The ⋮ and trash buttons | Not part of it | They keep working under a slow thumb | The whole card |
| An open list, out of edit mode | Nothing to drag | The everyday view is a checklist, on the desktop too, and a slow tick stays a tick | Everywhere |
| What the drag shows | The card follows the finger, and a line shows where it would land | The desktop's line, and nothing else moves, so cards of any height are easy to aim between | The others making way, which jumps when heights differ |
| Moving a category | Every card folds to its heading meanwhile | Open categories are often taller than the screen | Scrolling past them |
| An item over a folded category | Goes to its end | As on the desktop | Refusing it |
| *Move up*, *Move down* | Kept, and added to the menu of lists and catalogs | Dragging must not be the only way: screen readers | Removing them |
| Where the gesture lives | One control around each page's scroller | Four pages, one behaviour | Code-behind per page |

## PHASE01 — Lists and catalogs in your own order

**Branch:** `feature/feature-dbfb-phase01-own-order`
**Status:** DONE

1. `AppSettings.ListOrder`, the identities in order, and `WithListOrder`, which puts some first and keeps the rest.
2. The phone's `ActiveListService` sorts by it, then by name. `Move` and `MoveToSlot` change it, and remember it.
3. `ListsPageViewModel` and `CatalogsPageViewModel` keep their cards instead of making them again at each change.
4. *Move up* and *Move down* in the ⋮ menu of a list and of a catalog.
5. Tests: the settings; the order after a restart, a rename, a new list, a refresh and a change of database; the
   commands.

**Acceptance criteria**: a moved list or catalog keeps its place after a restart, a rename and a refresh. Until one is
moved they are sorted by name. A new one comes last once one was moved. *From a catalog…* shows the same order. The
desktop is as before.

## PHASE02 — Hold and drag lists and catalogs

**Branch:** `feature/feature-dbfb-phase02-drag-lists`
**Status:** DONE

1. `Views/HoldDragRecognizer.cs`: a finger that stays in place takes the pointer; moves, release and loss follow.
2. `Views/ReorderArea.cs`: lifts the card, moves it with the finger, shows the line, scrolls near the edges, and hands
   the drop to the ViewModel that holds the card, an `IReorderTarget`.
3. The Lists and the Catalogs pages use it.
4. Tests, with a finger on the headless platform: a drag moves the card; a tap still opens the list; a swipe still
   scrolls; a hold on ⋮ does not drag; a drag that is taken away changes nothing; the page scrolls at its edge.

**Acceptance criteria**: on the emulator, a list and a catalog are held and dragged to another place and stay there after
a restart of the application, and the pages still scroll.

## PHASE03 — Hold and drag categories and items

**Branch:** `feature/feature-dbfb-phase03-drag-categories`
**Status:** TODO

1. `IListEditor.MoveCategoryToSlot` and `MoveItemToSlot`.
2. The Checklist page, in edit mode, and the catalog editor use `ReorderArea`: headings drag categories, rows drag items,
   within a category or into another one.
3. The cards fold while a category moves, and the one that was dropped stays under the finger as they open.
4. Tests: as in PHASE02, for a category, an item, an item into another category, into an empty one and into a folded one;
   nothing moves out of edit mode.
5. `README.md`: *On Android*.

**Acceptance criteria**: on the emulator, in a long list, a category is moved from the end to the start in one gesture,
and an item into another category. Out of edit mode, holding a row and releasing it ticks it, as before.

## Out of scope

- The desktop: it already drags categories and items, and goes on sorting lists and catalogs by name.
- The same order on every device, which takes a new database schema.
- Going back to the order by name, once a list was moved.
- A vibration when a card is lifted, which Avalonia does not offer.
