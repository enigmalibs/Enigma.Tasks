using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Workspace;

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
    public CatalogActions(
        ICatalogStore store,
        IActiveCatalogService catalogs,
        IFilePicker picker,
        IInfoBarService infoBar)
        : base(store, catalogs, picker, infoBar)
    {
    }

    /// <inheritdoc />
    protected override string ImportedMessage(WorkspaceEntry entry) => Messages.CatalogImported(entry);
}
