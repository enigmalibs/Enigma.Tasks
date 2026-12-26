using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IListCatalogActions"/>: the lists' actions, plus the catalog flows.
/// </summary>
public sealed class ListCatalogActions : ListActions, IListCatalogActions
{
    private readonly ICatalogActions _catalogs;
    private readonly CatalogOperations _operations;
    private readonly IPickSession _picking;
    private readonly INotificationService _notifications;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored lists.</param>
    /// <param name="lists">What the application knows about them.</param>
    /// <param name="notifications">Where outcomes are reported.</param>
    /// <param name="picker">The system picker an export or an import goes through.</param>
    /// <param name="catalogs">Writes and tracks a new catalog.</param>
    /// <param name="operations">Turns lists and catalogs into each other.</param>
    /// <param name="picking">Starts the catalog chooser and the item picker.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public ListCatalogActions(
        IWorkspaceStore store,
        IActiveListService lists,
        INotificationService notifications,
        IFilePicker picker,
        ICatalogActions catalogs,
        CatalogOperations operations,
        IPickSession picking,
        ILogger<ListCatalogActions> logger)
        : base(store, lists, notifications, picker, logger)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(picking);

        _catalogs = catalogs;
        _operations = operations;
        _picking = picking;
        _notifications = notifications;
    }

    /// <inheritdoc />
    public Task NewListFromCatalogAsync() => _picking.StartNewListAsync();

    /// <inheritdoc />
    public Task<WorkspaceEntry?> CreateFromCatalogAsync(
        TaskList catalog,
        IReadOnlySet<string> pickedItemIds,
        string? name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pickedItemIds);

        return AddAsync(_operations.CreateFromCatalog(catalog, pickedItemIds, name), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> SaveAsCatalogAsync(WorkspaceEntry list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        if (await _catalogs.AddAsync(_operations.ToCatalog(list.List), cancellationToken) is not { } catalog)
        {
            return null;
        }

        _notifications.Show(string.Format(CultureInfo.CurrentCulture, Strings.CatalogCreated, catalog.List.Name));

        return catalog;
    }

    /// <inheritdoc />
    public Task AddFromCatalogAsync(WorkspaceEntry list)
    {
        ArgumentNullException.ThrowIfNull(list);

        return _picking.StartAddToListAsync(list);
    }
}
