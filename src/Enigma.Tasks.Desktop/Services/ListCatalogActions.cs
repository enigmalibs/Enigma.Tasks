using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IListCatalogActions"/>.
/// </summary>
public sealed class ListCatalogActions : IListCatalogActions
{
    private readonly IPickSession _picking;
    private readonly ICatalogActions _catalogs;
    private readonly CatalogOperations _operations;
    private readonly IInfoBarService _infoBar;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="picking">Picks a new list's items in a catalog.</param>
    /// <param name="catalogs">Stores a new catalog, and reads those there are.</param>
    /// <param name="operations">The rules a list is copied by.</param>
    /// <param name="infoBar">Where a new catalog is announced.</param>
    public ListCatalogActions(
        IPickSession picking,
        ICatalogActions catalogs,
        CatalogOperations operations,
        IInfoBarService infoBar)
    {
        ArgumentNullException.ThrowIfNull(picking);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(infoBar);

        _picking = picking;
        _catalogs = catalogs;
        _operations = operations;
        _infoBar = infoBar;
    }

    /// <inheritdoc />
    public void NewListFromCatalog() => _picking.StartNewList(ShellPage.Lists);

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> SaveAsCatalogAsync(
        WorkspaceEntry list,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        WorkspaceEntry? catalog = await _catalogs.AddAsync(_operations.ToCatalog(list.List), open: false, cancellationToken);

        if (catalog is not null)
        {
            _infoBar.Announce(Strings.CatalogSavedTitle, Messages.CatalogImported(catalog), InfoBarSeverity.Success);
        }

        return catalog;
    }

    /// <inheritdoc />
    public Task<bool> RefreshCatalogsAsync(CancellationToken cancellationToken = default)
        => _catalogs.RefreshAsync(cancellationToken);
}
