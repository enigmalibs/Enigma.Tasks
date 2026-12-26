using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="ICatalogActions"/>: the lists' actions over the catalog store.
/// </summary>
public sealed class CatalogActions : ListActions, ICatalogActions
{
    private readonly CatalogOperations _operations;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The catalogs.</param>
    /// <param name="catalogs">What the application knows about.</param>
    /// <param name="picker">Asks the user for a path.</param>
    /// <param name="infoBar">Where the outcome is reported.</param>
    /// <param name="operations">The rules a list is copied by.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public CatalogActions(
        ICatalogStore store,
        IActiveCatalogService catalogs,
        IFilePicker picker,
        IInfoBarService infoBar,
        CatalogOperations operations,
        ILogger<CatalogActions> logger)
        : base(store, catalogs, picker, infoBar, logger)
    {
        ArgumentNullException.ThrowIfNull(operations);
        _operations = operations;
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> SaveAsCatalogAsync(
        WorkspaceEntry list,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        WorkspaceEntry? catalog = await AddAsync(_operations.ToCatalog(list.List), open: false, cancellationToken);

        if (catalog is not null)
        {
            Report(Strings.CatalogSavedTitle, Messages.CatalogImported(catalog), InfoBarSeverity.Success);
        }

        return catalog;
    }

    /// <inheritdoc />
    protected override string ImportedMessage(WorkspaceEntry entry) => Messages.CatalogImported(entry);
}
