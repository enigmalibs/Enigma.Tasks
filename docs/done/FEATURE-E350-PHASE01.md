# FEATURE-E350-PHASE01 — Desktop: share, stop sharing, leave

**Run:** feature/2026-12-23-feature-02e1-plus-3

## Summary

On the desktop, the menu of a list has *Share…* and *Stop sharing*, and the card says who has the list. On a list that
somebody else shared, *Leave* takes the place of *Delete*.

## Files touched

- Modified: Desktop `IListActions.cs`, `ListActions.cs`, `ListCardViewModel.cs`, `ListsPageViewModel.cs`,
  `ListsPageView.axaml`, `Strings.cs`, `Messages.cs`; the desktop's test project; `README.md`, `RELEASENOTES.md`

## Decisions taken at build time

- The report about sharing is shown without waiting for it. The info bar's task ends when the bar is closed, so the
  card would only have shown the change after that.
- Leaving a list reports `You left "Groceries".`: the existing delete action would have said that it was deleted.
- *Stop sharing* on a list that is gone, or no longer one's own, says so: `"Groceries" is not one of your own lists any
  more.` The plan had no sentence for it.
- The owner's menu entry keeps its present text, *Delete…*, where the plan's table says *Delete*.

## Deviations & follow-ups

- **Found, not changed**: the desktop's other list commands do wait for the info bar to be closed. By the code and the
  library's documentation, importing a file opens the checklist only once the message has been dismissed. This was so
  before this run. Not waiting in `ListActions.ReportAsync` would settle it for all of them.
- The question before an owner deletes a shared list does not say that the others lose it too. The README does.
- Two people on a real PostgreSQL server: not tried, there is none here. The tests use two names over one SQLite file.

## Build/test evidence

- Baseline of the run: see `FEATURE-02E1-PHASE01.md`.
- Solution: 0 warnings, 0 errors. Tests: 798 (Core 384, Desktop 193, Mobile 221), 797 passed, the same 1 skipped. No
  fix cycle. `README.md` has `## Sharing a list` and "Names are not passwords".
- New tests: sharing seen from both sides; the report left open; an unknown name, one's own, a second time, blank or
  dismissed; a list on this computer; a server that fails; stopping; leaving; the card and its menu on screen, for the
  owner and for the other person.
