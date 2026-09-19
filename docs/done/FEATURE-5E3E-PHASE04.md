# FEATURE-5E3E-PHASE04 — File-backed workspace store & settings

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5e3e-phase04-workspace`
**Run:** feature/2026-09-19-avalonia-tasks-app

## Summary

The storage layer is in, and it is the answer to the complaint that started this run: there is
no store *behind* the files — the folder of `.json` files **is** the store. A list is an
ordinary file in the format the web app reads, named after the list (`Liste Judith` →
`liste-judith.json`), and the proof is a test that imports the web app's own export and
byte-compares the file the workspace wrote back.

- `ListFileName` — the web app's `suggestName` rule (accent-folded, kebab-cased, `-2` on a
  collision, and a rename does not collide with its own file).
- `AtomicFile` — every write goes to `<file>.tmp` and is then moved over the target, so a crash
  mid-save leaves the previous list or the new one, never a truncated one.
- `IWorkspaceStore` / `WorkspaceStore` — load, create, save, import (file or pasted text, either
  format), export (JSON or Markdown, anywhere), duplicate, rename (file follows) and delete.
- `SaveScheduler` — debounced autosave keyed by path, with `FlushAsync` for shutdown and a
  `SaveFailed` event so a write that fails is reported instead of swallowed.
- `ISettingsService` / `SettingsService` + `AppSettings`, `ThemePreference`, `AppPaths`,
  `SettingsLocation` — theme, workspace folder, last list, edit mode and folded categories, in
  `~/.config/Enigma.Tasks/settings.json` (or `%APPDATA%`), written atomically.

## Files/modules touched

Created in `src/Enigma.Tasks.Core/`:

- `Workspace/ListFileName.cs`, `Workspace/AtomicFile.cs`, `Workspace/WorkspaceEntry.cs`,
  `Workspace/WorkspaceProblem.cs`, `Workspace/WorkspaceLoadResult.cs`,
  `Workspace/IWorkspaceStore.cs`, `Workspace/WorkspaceStore.cs`, `Workspace/SaveScheduler.cs`,
  `Workspace/WorkspaceSaveFailedEventArgs.cs`
- `Settings/ThemePreference.cs`, `Settings/AppSettings.cs`, `Settings/AppPaths.cs`,
  `Settings/SettingsLocation.cs`, `Settings/SettingsChangedEventArgs.cs`,
  `Settings/ISettingsService.cs`, `Settings/SettingsService.cs`

Created in `tests/Enigma.Tasks.Core.UnitTests/`:

- `Infrastructure/TempWorkspace.cs`, `Infrastructure/RecordingWorkspaceStore.cs`
- `ListFileNameTests.cs`, `WorkspaceStoreTests.cs`, `SettingsServiceTests.cs`,
  `SaveSchedulerTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-5E3E.md`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What identifies a list in the workspace? | Its file path | A folder of files has no other honest identity, and the file is the thing the user syncs, sends and copies. Settings remember the last list by file name |
| Where does the store learn its folder? | From `ISettingsService.WorkspacePath`, read per call | Changing the folder in the settings page has to take effect without rebuilding the container |
| Rename: move then delete, or delete then write? | Write the new file first, delete the old one after | A failure in between leaves two readable lists rather than none |
| What happens to an unreadable file? | Reported in `WorkspaceLoadResult.Problems`, left byte-identical on disk | It is the user's data. The web app moves corrupt storage aside because `localStorage` has one slot; a folder does not need that, and not touching it is strictly safer |
| Debounce mechanism? | A cancellable `Task.Delay` per path, replaced on each change | A timer per list would be the same thing with more moving parts; the pending map is keyed by path so two lists never share a pending write |
| How do the timing tests stay reliable? | Poll with a 5 s ceiling for the automatic write; use a 30 s delay plus `FlushAsync` for the coalescing tests | A fixed sleep is the usual reason a suite goes flaky on a loaded machine |
| Corrupt settings file? | Defaults, a returned warning, and the file left alone | Same principle as a list: never destroy what you merely failed to parse |
| `AppSettings` mutable or immutable? | Immutable record, changed through `UpdateAsync(settings => …)` | Every reader holds a snapshot nobody else can change underneath them, and `==` gives the "nothing actually changed, do not write" check for free |

## Deviations & follow-ups

- The plan listed `RevealFolder` on the store. It is not there: opening a folder in the system
  file manager is a shell concern (it needs `Process.Start` and platform knowledge), and Core
  deliberately has no dependency beyond the base library. PHASE06 puts it on the app-side
  `ISystemInterop`, where the sibling `Enigma.GitClient` keeps the same thing.
- `SaveScheduler` takes its delay as a constructor argument (default 400 ms) rather than reading
  it from settings — it is a mechanical constant, not a preference, and making it one would
  invite a value that loses data.
- `AppSettings.WithCollapsed` / `CollapsedIn` were added for PHASE07's folded categories; they
  live on the settings record because the shape of that dictionary is a persistence detail.
- No line-ending action: all files LF, `.gitattributes` already covers it.

## Build/test evidence

- `dotnet build Enigma.Tasks.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test --solution Enigma.Tasks.slnx` → **Passed! total: 131, failed: 0** (43 new). No fix
  cycle was needed.
- Acceptance criteria: a workspace file is byte-identical to the web app's export ✔ · a corrupt
  file leaves the others loadable, is reported once and is not modified ✔ · every public async
  API takes and propagates a `CancellationToken` ✔ · zero warnings, all tests green ✔.
