using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Default <see cref="IActiveListService"/>, over the workspace store and the save scheduler.
/// </summary>
/// <remarks>
/// Not sealed: <see cref="ActiveCatalogService"/> keeps the catalogs with the very same code, and an
/// application says what it opens by itself. Every await comes back to the caller's thread, which is the UI's.
/// </remarks>
public class ActiveListService : IActiveListService
{
    private readonly IListReader _store;
    private readonly SaveScheduler _scheduler;
    private readonly ISettingsService _settings;
    private readonly BackgroundTasks _background;
    private readonly List<WorkspaceEntry> _entries = [];

    // Counts what the user did, so that a read it overtook is done again rather than undoing it.
    private int _changes;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored lists.</param>
    /// <param name="scheduler">Writes a changed list shortly after it stops changing.</param>
    /// <param name="settings">Remembers the order the user put the lists in.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public ActiveListService(
        IListReader store,
        SaveScheduler scheduler,
        ISettingsService settings,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(background);

        _store = store;
        _background = background;
        _scheduler = scheduler;
        _settings = settings;
        _scheduler.SaveFailed += (_, e) => SaveFailed?.Invoke(this, e);
    }

    /// <inheritdoc />
    public IReadOnlyList<WorkspaceEntry> Entries => _entries;

    /// <inheritdoc />
    public WorkspaceEntry? Current { get; private set; }

    /// <inheritdoc />
    public event EventHandler? EntriesChanged;

    /// <inheritdoc />
    public event EventHandler? CurrentChanged;

    /// <inheritdoc />
    public event EventHandler<WorkspaceEntry>? Touched;

    /// <inheritdoc />
    public event EventHandler<WorkspaceSaveFailedEventArgs>? SaveFailed;

    /// <inheritdoc />
    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        Replace(await _store.LoadAsync(cancellationToken).ConfigureAwait(true));
    }

    /// <inheritdoc />
    public async Task<bool> ShowKeptAsync(CancellationToken cancellationToken = default)
    {
        int changes = _changes;

        if (await _store.LoadKeptAsync(cancellationToken).ConfigureAwait(true) is not { } kept)
        {
            return false;
        }

        if (changes == _changes)
        {
            Replace(kept);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<WorkspaceEntry> entries;
        int changes;

        do
        {
            changes = _changes;
            await FlushAsync(cancellationToken).ConfigureAwait(true);
            entries = await _store.LoadAsync(cancellationToken).ConfigureAwait(true);
        }
        while (changes != _changes);

        Replace(entries);
    }

    /// <inheritdoc />
    public void Clear()
    {
        // Counted as a change: a read that is still running started before this, and must not undo it.
        _changes++;

        _entries.Clear();
        EntriesChanged?.Invoke(this, EventArgs.Empty);
        Open(null);
    }

    /// <inheritdoc />
    public void Open(WorkspaceEntry? entry)
    {
        if (ReferenceEquals(entry, Current))
        {
            return;
        }

        Current = entry;
        CurrentChanged?.Invoke(this, EventArgs.Empty);

        if (entry is not null)
        {
            OnOpened(entry);
        }
    }

    /// <inheritdoc />
    public void Track(WorkspaceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        _changes++;

        if (!_entries.Contains(entry))
        {
            _entries.Add(entry);
        }

        Resort();
    }

    /// <inheritdoc />
    public void Forget(WorkspaceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        _changes++;

        if (_entries.Remove(entry))
        {
            EntriesChanged?.Invoke(this, EventArgs.Empty);
        }

        if (ReferenceEquals(entry, Current))
        {
            Open(ChooseNext());
        }
    }

    /// <inheritdoc />
    public void Resort()
    {
        Sort();
        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool Move(WorkspaceEntry entry, int delta)
    {
        ArgumentNullException.ThrowIfNull(entry);

        int from = _entries.IndexOf(entry);

        return from >= 0 && MoveTo(from, from + delta);
    }

    /// <inheritdoc />
    public bool MoveToSlot(WorkspaceEntry entry, int slotIndex)
    {
        ArgumentNullException.ThrowIfNull(entry);

        int from = _entries.IndexOf(entry);

        // The gaps below the list all move up by one once it has left its place.
        return from >= 0 && MoveTo(from, slotIndex > from ? slotIndex - 1 : slotIndex);
    }

    /// <inheritdoc />
    public void Touch(WorkspaceEntry? entry = null)
    {
        if ((entry ?? Current) is { } target)
        {
            _changes++;
            _scheduler.Schedule(target);
            Touched?.Invoke(this, target);
        }
    }

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default)
        => _scheduler.FlushAsync(cancellationToken);

    /// <summary>
    /// Says what is opened when nothing is, or when the open list is gone.
    /// </summary>
    /// <returns>The list, or <see langword="null"/>, the default, to open none.</returns>
    protected virtual WorkspaceEntry? ChooseNext() => null;

    /// <summary>
    /// Called once a list is open.
    /// </summary>
    /// <param name="entry">Which one.</param>
    protected virtual void OnOpened(WorkspaceEntry entry)
    {
    }

    /// <summary>
    /// Puts what the store read in the place of what was known, keeping the entries that did not change.
    /// </summary>
    /// <param name="read">What the store read.</param>
    private void Replace(IReadOnlyList<WorkspaceEntry> read)
    {
        WorkspaceEntry[] entries =
            [.. read.Select(entry => Find(entry.Id) is { } known && known.TryRefreshFrom(entry) ? known : entry)];

        _entries.Clear();
        _entries.AddRange(entries);
        Sort();
        EntriesChanged?.Invoke(this, EventArgs.Empty);

        // The page showing the open list gets the entry that took its place.
        Open(Find(Current?.Id) ?? ChooseNext());
    }

    /// <summary>
    /// Puts the lists in the user's order, then by name those that have no place in it.
    /// </summary>
    private void Sort()
    {
        Dictionary<string, int> places = new(StringComparer.Ordinal);

        foreach (string id in _settings.Current.ListOrder)
        {
            // The settings are a file: the same identity twice must not stop the lists from being shown.
            places.TryAdd(id, places.Count);
        }

        _entries.Sort((left, right) =>
        {
            int byPlace = places.GetValueOrDefault(left.Id, int.MaxValue)
                .CompareTo(places.GetValueOrDefault(right.Id, int.MaxValue));

            if (byPlace != 0)
            {
                return byPlace;
            }

            int byName = string.Compare(
                left.List.Name,
                right.List.Name,
                StringComparison.InvariantCultureIgnoreCase);

            return byName != 0
                ? byName
                : string.CompareOrdinal(left.Id, right.Id);
        });
    }

    private bool MoveTo(int from, int to)
    {
        if (to == from || to < 0 || to >= _entries.Count)
        {
            return false;
        }

        _changes++;

        WorkspaceEntry entry = _entries[from];
        _entries.RemoveAt(from);
        _entries.Insert(to, entry);
        EntriesChanged?.Invoke(this, EventArgs.Empty);

        // Not waited for: the lists are already where the user put them, and the settings service writes
        // one change at a time. An order that could not be written is logged, and not worth interrupting anyone
        // over.
        string[] ids = [.. _entries.Select(known => known.Id)];
        _background.WatchQuietly(_settings.UpdateAsync(settings => settings.WithListOrder(ids)));

        return true;
    }

    private WorkspaceEntry? Find(string? id)
        => _entries.Find(entry => string.Equals(entry.Id, id, StringComparison.Ordinal));
}
