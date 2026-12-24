using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IActiveCatalogService"/>: the lists' service over the catalog store, with a
/// save scheduler of its own.
/// </summary>
/// <remarks>
/// The container's scheduler writes to the lists' store, so this service owns the catalogs' one. It
/// is disposed without writing: the application flushes before it goes away.
/// </remarks>
public sealed class ActiveCatalogService : ActiveListService, IActiveCatalogService, IDisposable
{
    private readonly SaveScheduler _scheduler;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The catalogs.</param>
    /// <param name="settings">The application's settings.</param>
    public ActiveCatalogService(ICatalogStore store, ISettingsService settings)
        : this(store, new SaveScheduler(store), settings)
    {
    }

    private ActiveCatalogService(ICatalogStore store, SaveScheduler scheduler, ISettingsService settings)
        : base(store, scheduler, settings)
        => _scheduler = scheduler;

    /// <inheritdoc />
    public void Dispose() => _scheduler.Dispose();

    /// <inheritdoc />
    /// <remarks>The Catalogs page starts on its cards.</remarks>
    protected override WorkspaceEntry? ChooseFirst() => null;

    /// <inheritdoc />
    /// <remarks>Nothing to keep: only the open list is reopened.</remarks>
    protected override Task RememberAsync(WorkspaceEntry? entry, CancellationToken cancellationToken)
        => Task.CompletedTask;
}
