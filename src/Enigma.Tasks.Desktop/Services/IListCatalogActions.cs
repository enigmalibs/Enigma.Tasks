using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// What the lists page does with the catalogs: a list built from one, a list saved as one, and reading them
/// again.
/// </summary>
public interface IListCatalogActions
{
    /// <summary>
    /// Starts picking a new list's items, in the <see cref="IPickSession"/>.
    /// </summary>
    void NewListFromCatalog();

    /// <summary>
    /// Copies a list into a new catalog, without its ticks, and says so. The list is left as it is.
    /// </summary>
    /// <param name="list">The list to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The catalog, or <see langword="null"/> when it could not be written.</returns>
    Task<WorkspaceEntry?> SaveAsCatalogAsync(WorkspaceEntry list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the catalogs again: one database holds them and the lists.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns><see langword="false"/> when they could not be read, which has been reported.</returns>
    Task<bool> RefreshCatalogsAsync(CancellationToken cancellationToken = default);
}
