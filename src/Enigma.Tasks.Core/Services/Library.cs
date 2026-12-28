using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// The lists and the catalogs together: one database holds both, so both are read, saved and emptied at once.
/// </summary>
/// <remarks>
/// It lives on the user interface's thread, as the two services it is made of do: hence the explicit
/// <c>ConfigureAwait(true)</c>.
/// </remarks>
public sealed class Library
{
    private readonly IWorkspaceInitializer _initializer;
    private readonly OfflineListRepository _remote;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="initializer">Brings an earlier version's files into the database.</param>
    /// <param name="lists">What the application knows about the lists.</param>
    /// <param name="catalogs">What the application knows about the catalogs.</param>
    /// <param name="remote">Knows what is still on its way to the server.</param>
    public Library(
        IWorkspaceInitializer initializer,
        IActiveListService lists,
        IActiveCatalogService catalogs,
        OfflineListRepository remote)
    {
        ArgumentNullException.ThrowIfNull(initializer);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(remote);

        _initializer = initializer;
        _remote = remote;
        Lists = lists;
        Catalogs = catalogs;
    }

    /// <summary>
    /// Occurs when a list or a catalog could not be saved. The sender is the service it belongs to.
    /// </summary>
    /// <remarks>It is raised on whichever thread was saving.</remarks>
    public event EventHandler<WorkspaceSaveFailedEventArgs>? SaveFailed
    {
        add
        {
            Lists.SaveFailed += value;
            Catalogs.SaveFailed += value;
        }

        remove
        {
            Lists.SaveFailed -= value;
            Catalogs.SaveFailed -= value;
        }
    }

    /// <summary>
    /// Gets what the application knows about the lists.
    /// </summary>
    public IActiveListService Lists { get; }

    /// <summary>
    /// Gets what the application knows about the catalogs.
    /// </summary>
    public IActiveCatalogService Catalogs { get; }

    /// <summary>
    /// Gets a value indicating whether <see cref="LoadAsync"/> showed what was on this device, without asking the server:
    /// whoever starts the application does that next.
    /// </summary>
    public bool IsKept { get; private set; }

    /// <summary>
    /// Reads everything for the first time, an earlier version's files first. The lists of a server are those that are
    /// on this device, if there are any: whoever starts the application must not have to wait for it.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>What could not be brought over from an earlier version.</returns>
    public async Task<IReadOnlyList<WorkspaceProblem>> LoadAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<WorkspaceProblem> problems = await _initializer.InitializeAsync(cancellationToken).ConfigureAwait(true);

        IsKept = await ShowKeptAsync(cancellationToken).ConfigureAwait(true);

        if (!IsKept)
        {
            await Lists.ReloadAsync(cancellationToken).ConfigureAwait(true);
            await Catalogs.ReloadAsync(cancellationToken).ConfigureAwait(true);
        }

        return problems;
    }

    /// <summary>
    /// Shows what is on this device of lists and catalogs that are kept elsewhere.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns><see langword="false"/> when one or the other has to be read first.</returns>
    public async Task<bool> ShowKeptAsync(CancellationToken cancellationToken = default)
        => await Lists.ShowKeptAsync(cancellationToken).ConfigureAwait(true)
            && await Catalogs.ShowKeptAsync(cancellationToken).ConfigureAwait(true);

    /// <summary>
    /// Reads everything again, keeping what is open and what was added in the meantime.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>A task that completes once both have been read.</returns>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await Lists.RefreshAsync(cancellationToken).ConfigureAwait(true);
        await Catalogs.RefreshAsync(cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Writes what is still waiting to be saved, the catalogs also when the lists could not be.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes once nothing is waiting.</returns>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await Lists.FlushAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            await Catalogs.FlushAsync(cancellationToken).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Does what <see cref="FlushAsync"/> does, and waits for the server to have it, for an application that is about to
    /// be closed. What a server that does not answer has yet to be sent is sent another time.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes once nothing is waiting nor on its way.</returns>
    public async Task FinishAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await FlushAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            await _remote.FinishAsync(cancellationToken).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Forgets everything, without touching what is stored.
    /// </summary>
    public void Clear()
    {
        Lists.Clear();
        Catalogs.Clear();
    }
}
