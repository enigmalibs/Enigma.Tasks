# FEATURE-E350-PHASE02 — Phone: share, stop sharing, leave

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

The phone does what the desktop does since PHASE01: *Share…*, *Stop sharing* and *Leave* in a list's menu, and a line
on the card that says who has the list.

## Files touched

- Created: tests `SharedListRenderTests.cs`
- Modified: Mobile `IListActions.cs`, `ListActions.cs`, `ListCardViewModel.cs`, `ListsPageViewModel.cs`,
  `ListsPage.axaml`, `Strings.cs`; tests `TempApp.cs`, `ListsPageViewModelTests.cs`, `ListActionsTests.cs`,
  `AddFromCatalogRenderTests.cs`; `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- As on the desktop: leaving says `You left "Groceries".`, and a failure to leave has its own words; *Stop sharing* on
  a list that is gone or not one's own says so.
- The *Leave* button is painted as a loss, like *Delete*: only the owner can give the list back.
- An existing test listed a card's whole menu. It now lists the entries that are shown, with *Share…* among them.

## Deviations & follow-ups

- The question before a deletion says that the list "is removed from this phone", also when it is in the remote
  database, where it is removed for everybody. That sentence is older than the remote database and was left alone.
- **To try on two phones** with a real PostgreSQL server: sharing, changing the same list, stopping.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 808 (Core 384, Desktop 193, Mobile 231), 807 passed, the same 1 skipped.
  `dotnet build src/Enigma.Tasks.Android -c Release`: 0 warnings, 0 errors.
- Two fix cycles: a wrong property name in a new test; then two tests that expected other menu texts.
- New tests: sharing, stopping and leaving seen from both phones; an unknown name, one's own, a second time, by
  somebody who is not the owner; a server that fails; a list on the phone; the card and its menu in both themes, for
  the owner and for the other person.
