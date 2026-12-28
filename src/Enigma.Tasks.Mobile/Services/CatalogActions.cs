using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="ICatalogActions"/>: the lists' actions over the catalog store.
/// </summary>
public sealed class CatalogActions : ListActions, ICatalogActions
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored catalogs.</param>
    /// <param name="catalogs">What the application knows about them.</param>
    /// <param name="notifications">Where outcomes are reported.</param>
    /// <param name="picker">The system picker an export or an import goes through.</param>
    /// <param name="status">Says whether the catalogs came from the server.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public CatalogActions(
        ICatalogStore store,
        IActiveCatalogService catalogs,
        INotificationService notifications,
        IFilePicker picker,
        ServerStatus status,
        ILogger<CatalogActions> logger)
        : base(store, catalogs, notifications, picker, status, logger, () => ListActionWording.Catalogs)
    {
    }
}
