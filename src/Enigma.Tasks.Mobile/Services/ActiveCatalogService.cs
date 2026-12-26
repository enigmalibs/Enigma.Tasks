using System;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IActiveCatalogService"/>: the lists' service over the catalog store, with a
/// save scheduler of its own.
/// </summary>
/// <remarks>
/// The lists' scheduler is a container singleton bound to the lists' store, so this service owns the
/// catalogs' one and disposes it the way the container disposes the lists' one — without writing:
/// the application flushes explicitly before it goes away.
/// </remarks>
public sealed class ActiveCatalogService : ActiveListService, IActiveCatalogService, IDisposable
{
    private readonly SaveScheduler _scheduler;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored catalogs.</param>
    /// <param name="settings">Remembers the order the user put the catalogs in.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public ActiveCatalogService(ICatalogStore store, ISettingsService settings, BackgroundTasks background)
        : this(store, new SaveScheduler(store), settings, background)
    {
    }

    private ActiveCatalogService(
        ICatalogStore store,
        SaveScheduler scheduler,
        ISettingsService settings,
        BackgroundTasks background)
        : base(store, scheduler, settings, background)
        => _scheduler = scheduler;

    /// <inheritdoc />
    public void Dispose() => _scheduler.Dispose();
}
