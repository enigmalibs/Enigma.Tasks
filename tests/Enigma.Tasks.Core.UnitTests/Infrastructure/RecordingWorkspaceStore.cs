using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// A store that only counts what it was asked to write, so a test can watch the save scheduler
/// without a disk.
/// </summary>
public sealed class RecordingWorkspaceStore : IWorkspaceStore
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

    /* The scheduler uses SaveAsync and nothing else; the rest of the interface is deliberately
       not implemented so that a test reaching for it fails loudly instead of quietly passing. */

    /// <inheritdoc />
    public Task<IReadOnlyList<WorkspaceEntry>> LoadAsync(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<WorkspaceEntry> CreateAsync(string? name = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<WorkspaceEntry> ImportAsync(string sourcePath, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<WorkspaceEntry> AddAsync(TaskList list, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<WorkspaceEntry> ImportAsync(Stream source, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task ExportAsync(
        TaskList list,
        Stream destination,
        ListFormat format,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<WorkspaceEntry> ImportTextAsync(string text, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<string> ExportAsync(
        TaskList list,
        string destinationPath,
        ListFormat format,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<WorkspaceEntry> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<bool> RenameAsync(WorkspaceEntry entry, string name, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<ShareResult> ShareAsync(WorkspaceEntry entry, string userName, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
