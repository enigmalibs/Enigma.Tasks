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
    private int _calls;

    /// <summary>
    /// Gets or sets what every call fails with, for want of an answer; <see langword="null"/> means that the server
    /// answers.
    /// </summary>
    public string? Failure { get; set; }

    /// <summary>
    /// Gets or sets what the server answers to every call when it wants nothing to do with whoever asks.
    /// </summary>
    public string? Rejection { get; set; }

    /// <summary>
    /// Gets or sets what the next change is answered with once it is made: the server did it, and nobody knows.
    /// </summary>
    public string? LostAnswer { get; set; }

    /// <summary>
    /// Gets or sets an item the server takes no list with.
    /// </summary>
    public string? RefusedItem { get; set; }

    /// <summary>
    /// Gets or sets what happens on the server right before each change it is asked for.
    /// </summary>
    public Func<Task>? BeforeChange { get; set; }

    /// <summary>
    /// Gets or sets what a change waits for before it is made.
    /// </summary>
    public Task ChangeGate { get; set; } = Task.CompletedTask;

    /// <summary>
    /// Gets how many times the server was asked for something.
    /// </summary>
    public int Calls => _calls;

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
        Interlocked.Increment(ref _calls);
        await ReadGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        return await Answering().GetAllAsync(kind, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default)
    {
        if (kind == RefusedKind)
        {
            throw new ListRefusedException("Nothing can be added.");
        }

        await ChangeAsync(async () =>
        {
            Check(list);
            await Answering().InsertAsync(id, kind, list, cancellationToken).ConfigureAwait(false);

            return true;
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<UpdateResult> UpdateAsync(string id, TaskList list, int version, CancellationToken cancellationToken = default)
        => await ChangeAsync(() =>
        {
            Check(list);

            return Answering().UpdateAsync(id, list, version, cancellationToken);
        }).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        => await ChangeAsync(() => Answering().DeleteAsync(id, cancellationToken)).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)
        => await ChangeAsync(() => Answering().ShareAsync(id, userName, cancellationToken)).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)
        => await ChangeAsync(() => Answering().StopSharingAsync(id, cancellationToken)).ConfigureAwait(false);

    private async Task<T> ChangeAsync<T>(Func<Task<T>> change)
    {
        Interlocked.Increment(ref _calls);
        await ChangeGate.ConfigureAwait(false);

        if (BeforeChange is { } before)
        {
            await before().ConfigureAwait(false);
        }

        T result = await change().ConfigureAwait(false);

        if (LostAnswer is { } lost)
        {
            LostAnswer = null;
            throw new ServerUnavailableException(lost);
        }

        return result;
    }

    private void Check(TaskList list)
    {
        if (list.Categories.Exists(category => category.Items.Exists(item => item.Text == RefusedItem)))
        {
            throw new ListRefusedException("The server does not take this.");
        }
    }

    private IListRepository Answering()
        => Bug is not null ? throw Bug
            : Failure is not null ? throw new ServerUnavailableException(Failure)
            : Rejection is not null ? throw new ListStorageException(Rejection)
            : inner;
}
