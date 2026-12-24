using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IActiveListService"/>, over the workspace store and the save scheduler.
/// </summary>
/// <remarks>
/// Not sealed so <see cref="ActiveCatalogService"/> can keep the catalogs with the very same code.
/// </remarks>
public class ActiveListService : IActiveListService
{
    private readonly IWorkspaceStore _store;
    private readonly SaveScheduler _scheduler;
    private readonly ISettingsService _settings;
    private readonly List<WorkspaceEntry> _entries = [];

    // Counts what the user did, so that a read it overtook is done again rather than undoing it.
    private int _changes;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The lists.</param>
    /// <param name="scheduler">Writes a changed list shortly after it stops changing.</param>
    /// <param name="settings">Remembers which list was open.</param>
    public ActiveListService(IWorkspaceStore store, SaveScheduler scheduler, ISettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(settings);

        _store = store;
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
    public event EventHandler<WorkspaceSaveFailedEventArgs>? SaveFailed;

    /// <inheritdoc />
    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        Replace(await _store.LoadAsync(cancellationToken).ConfigureAwait(true));

        await OpenAsync(ChooseFirst(), cancellationToken).ConfigureAwait(true);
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

        string? open = Current?.Id;
        Replace(entries);

        await OpenAsync(Find(open) ?? ChooseFirst(), cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public void Clear()
    {
        // Counted as a change: a read that is still running started before this, and must not undo it.
        _changes++;

        _entries.Clear();
        EntriesChanged?.Invoke(this, EventArgs.Empty);

        if (Current is not null)
        {
            Current = null;
            CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public async Task OpenAsync(WorkspaceEntry? entry, CancellationToken cancellationToken = default)
    {
        if (ReferenceEquals(entry, Current))
        {
            return;
        }

        Current = entry;
        CurrentChanged?.Invoke(this, EventArgs.Empty);

        await RememberAsync(entry, cancellationToken).ConfigureAwait(true);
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
    }

    /// <inheritdoc />
    public void Resort()
    {
        _entries.Sort(static (left, right) =>
        {
            int byName = string.Compare(
                left.List.Name,
                right.List.Name,
                StringComparison.InvariantCultureIgnoreCase);

            return byName != 0
                ? byName
                : string.CompareOrdinal(left.Id, right.Id);
        });

        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Touch(WorkspaceEntry? entry = null)
    {
        if ((entry ?? Current) is { } target)
        {
            _changes++;
            _scheduler.Schedule(target);
        }
    }

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default)
        => _scheduler.FlushAsync(cancellationToken);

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
        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    private WorkspaceEntry? Find(string? id)
        => _entries.Find(entry => string.Equals(entry.Id, id, StringComparison.Ordinal));

    /// <summary>
    /// Says what is opened once everything is loaded.
    /// </summary>
    /// <returns>The list, or <see langword="null"/> to open none.</returns>
    protected virtual WorkspaceEntry? ChooseFirst()
    {
        string? wanted = _settings.Current.LastListId;

        // A list that has gone away since last time is not an error: fall back to the first one,
        // which is what a user who opens the application expects to see anyway.
        return _entries.FirstOrDefault(entry => string.Equals(entry.Id, wanted, StringComparison.Ordinal))
            ?? _entries.FirstOrDefault();
    }

    /// <summary>
    /// Keeps what is open for the next start.
    /// </summary>
    /// <param name="entry">What was just opened, or <see langword="null"/> for nothing.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once it is remembered.</returns>
    protected virtual Task RememberAsync(WorkspaceEntry? entry, CancellationToken cancellationToken)
        => _settings.UpdateAsync(settings => settings with { LastListId = entry?.Id }, cancellationToken);
}
