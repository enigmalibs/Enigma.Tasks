using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Default <see cref="IActiveCatalogService"/>: the lists' service over the catalog store, with the catalogs'
/// save scheduler.
/// </summary>
public sealed class ActiveCatalogService : ActiveListService, IActiveCatalogService
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored catalogs.</param>
    /// <param name="scheduler">Writes a changed catalog shortly after it stops changing.</param>
    /// <param name="settings">Remembers the order the user put the catalogs in.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public ActiveCatalogService(
        ICatalogStore store,
        [FromKeyedServices(ListKind.Catalog)] SaveScheduler scheduler,
        ISettingsService settings,
        BackgroundTasks background)
        : base(store, scheduler, settings, background)
    {
    }
}
