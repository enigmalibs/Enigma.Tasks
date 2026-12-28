using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// An <see cref="IListRepository"/> that stands in for a server: it answers from another repository, slowly
/// or not at all when the test says so.
/// </summary>
/// <param name="inner">What the server holds.</param>
public sealed class BreakableListRepository(IListRepository inner) : IListRepository
{
    /// <summary>
    /// Gets or sets what every call fails with; <see langword="null"/> means that the server answers.
    /// </summary>
    public string? Failure { get; set; }

    /// <summary>
    /// Gets or sets what every call throws instead, for a failure that no caller expects.
    /// </summary>
    public Exception? Bug { get; set; }

    /// <summary>
    /// Gets or sets a kind of list that cannot be added, while everything else is answered.
    /// </summary>
    public ListKind? RefusedKind { get; set; }

    /// <summary>
    /// Gets or sets what a read waits for before it answers.
    /// </summary>
    public Task ReadGate { get; set; } = Task.CompletedTask;

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredList>> GetAllAsync(ListKind kind, CancellationToken cancellationToken = default)
    {
        await ReadGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        return await Answering().GetAllAsync(kind, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default)
    {
        if (kind == RefusedKind)
        {
            throw new ListStorageException("Nothing can be added.");
        }

        await Answering().InsertAsync(id, kind, list, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<UpdateResult> UpdateAsync(string id, TaskList list, int version, CancellationToken cancellationToken = default)
        => await Answering().UpdateAsync(id, list, version, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        => await Answering().DeleteAsync(id, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)
        => await Answering().ShareAsync(id, userName, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)
        => await Answering().StopSharingAsync(id, cancellationToken).ConfigureAwait(false);

    private IListRepository Answering()
        => Bug is not null ? throw Bug : Failure is null ? inner : throw new ListStorageException(Failure);
}
