using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="ICatalogActions"/>: the lists' actions over the catalog store.
/// </summary>
public sealed class CatalogActions : ListActions, ICatalogActions
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The catalogs.</param>
    /// <param name="catalogs">What the application knows about.</param>
    /// <param name="picker">Asks the user for a path.</param>
    /// <param name="infoBar">Where the outcome is reported.</param>
    /// <param name="status">Says whether the catalogs came from the server.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public CatalogActions(
        ICatalogStore store,
        IActiveCatalogService catalogs,
        IFilePicker picker,
        IInfoBarService infoBar,
        ServerStatus status,
        ILogger<CatalogActions> logger)
        : base(store, catalogs, picker, infoBar, status, logger)
    {
    }

    /// <inheritdoc />
    protected override string ImportedMessage(WorkspaceEntry entry) => Messages.CatalogImported(entry);
}
