using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Resources;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IListCatalogActions"/>.
/// </summary>
public sealed class ListCatalogActions : IListCatalogActions
{
    private readonly IPickSession _picking;
    private readonly ICatalogActions _catalogs;
    private readonly CatalogOperations _operations;
    private readonly INotificationService _notifications;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="picking">Picks items in a catalog, for a new list or for one there is.</param>
    /// <param name="catalogs">Writes and tracks a new catalog.</param>
    /// <param name="operations">The rules a list is copied by.</param>
    /// <param name="notifications">Where a new catalog is announced.</param>
    public ListCatalogActions(
        IPickSession picking,
        ICatalogActions catalogs,
        CatalogOperations operations,
        INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(picking);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(notifications);

        _picking = picking;
        _catalogs = catalogs;
        _operations = operations;
        _notifications = notifications;
    }

    /// <inheritdoc />
    public Task NewListFromCatalogAsync(CancellationToken cancellationToken = default) => _picking.StartNewListAsync(cancellationToken);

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
    public Task AddFromCatalogAsync(WorkspaceEntry list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        return _picking.StartAddToListAsync(list, cancellationToken);
    }
}
