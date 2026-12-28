using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// Remembers what it was asked to write, so a test can watch the save scheduler without a disk.
/// </summary>
public sealed class RecordingListWriter : IListWriter
{
    private readonly Lock _gate = new();
    private readonly List<string> _saved = [];
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Gets or sets what <see cref="SaveAsync"/> should throw, if anything.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// Gets or sets what <see cref="SaveAsync"/> waits for before it finishes, if anything.
    /// </summary>
    public Task? Hold { get; set; }

    /// <summary>
    /// Gets a task that completes once a write has started.
    /// </summary>
    public Task Started => _started.Task;

    /// <summary>
    /// Gets the lists written so far, in order, each as "id: name".
    /// </summary>
    public IReadOnlyList<string> Saved
    {
        get
        {
            lock (_gate)
            {
                return [.. _saved];
            }
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        _started.TrySetResult();

        if (Failure is { } failure)
        {
            throw failure;
        }

        string saved = $"{entry.Id}: {entry.List.Name}";

        if (Hold is { } hold)
        {
            await hold;
        }

        lock (_gate)
        {
            _saved.Add(saved);
        }
    }
}
