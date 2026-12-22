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
public sealed class ActiveListService : IActiveListService
{
    private readonly IWorkspaceStore _store;
    private readonly SaveScheduler _scheduler;
    private readonly ISettingsService _settings;
    private readonly List<WorkspaceEntry> _entries = [];

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The workspace folder.</param>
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
    public async Task<IReadOnlyList<WorkspaceProblem>> ReloadAsync(CancellationToken cancellationToken = default)
    {
        WorkspaceLoadResult result = await _store.LoadAsync(cancellationToken).ConfigureAwait(true);

        _entries.Clear();
        _entries.AddRange(result.Entries);
        EntriesChanged?.Invoke(this, EventArgs.Empty);

        string? wanted = _settings.Current.LastListFile;

        WorkspaceEntry? reopened = wanted is null
            ? null
            : _entries.FirstOrDefault(entry =>
                string.Equals(entry.FileName, wanted, StringComparison.OrdinalIgnoreCase));

        // A list that has gone away since last time is not an error: fall back to the first one,
        // which is what a user who opens the application expects to see anyway.
        await OpenAsync(reopened ?? _entries.FirstOrDefault(), cancellationToken).ConfigureAwait(true);

        return result.Problems;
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

        await _settings
            .UpdateAsync(settings => settings with { LastListFile = entry?.FileName }, cancellationToken)
            .ConfigureAwait(true);
    }

    /// <inheritdoc />
    public void Track(WorkspaceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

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
                : string.Compare(left.FileName, right.FileName, StringComparison.OrdinalIgnoreCase);
        });

        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Touch(WorkspaceEntry? entry = null)
    {
        if ((entry ?? Current) is { } target)
        {
            _scheduler.Schedule(target);
        }
    }

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default)
        => _scheduler.FlushAsync(cancellationToken);
}
