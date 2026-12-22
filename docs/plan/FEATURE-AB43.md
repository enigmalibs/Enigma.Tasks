# FEATURE-AB43 — Catalogs on the desktop

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-ab43-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-22-android-sqlite-catalogs

## Objective

Give the desktop the library the phone has: **catalogs**, collections of categories and items with
nothing to tick, that lists are built from.

## Context & constraints

- The rules are `CatalogOperations` in Core, shared with the phone; the desktop adds no rule.
- `ChecklistPageViewModel` is at five collaborators; services are reused over the catalog store, not copied.
- Desktop conventions: rail navigation, icon buttons with tooltip and accessible name, InfoBar for
  outcomes, ContentDialog for questions, edit in place, drag and drop.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Port to the desktop at all? | Yes | The request lists the library among what to bring here; the phone already has it | Phone only |
| Name | "Catalog", as on the phone | One word for one thing across both applications | "Library" |
| Where | A Catalogs entry in the rail, between Lists and Settings | A place of its own, one click away | A section of the Lists page |
| Editing a catalog | The checklist page's cards, always in edit mode, without ticks or progress | Same gestures (rename in place, drag, Ctrl+Z) | A second editor |
| Choosing and picking | One "pick items" page: catalog selector at the top, items beneath | A desktop has the room; the phone needs two pages | A dialog (long lists), two pages |
| Import / export | JSON and Markdown, like lists | Same file format | JSON only |

## PHASE01 — Catalogs page & editor

**Status:** DONE
**Branch:** `feature/feature-ab43-phase01-catalogs-page`

Catalog services over the catalog store, the Catalogs page (create, open, rename, duplicate, import,
export, delete, empty state) and the editor. Acceptance: every operation survives a restart; nothing
can be ticked; a list file imports as a catalog without its ticks.

## PHASE02 — New list from a catalog

**Status:** TODO
**Branch:** `feature/feature-ab43-phase02-new-list-from-catalog`

The pick page (name, select-all per category, count) reached from the Lists and Catalogs pages.
Acceptance: the new list holds only the picked items, unticked, and opens; the catalog is unchanged.

## PHASE03 — Save as & add from a catalog

**Status:** TODO
**Branch:** `feature/feature-ab43-phase03-save-and-add`

*Save as catalog* on a list, *Add from a catalog…* on the open list: items already there are shown
ticked and locked. Acceptance: the list keeps its ticks when saved as a catalog; picked items go to the
category of the same name, else a new one; README and release notes describe the feature.

## Out of scope

A link between a list and its catalog; quantities, notes, tags.
