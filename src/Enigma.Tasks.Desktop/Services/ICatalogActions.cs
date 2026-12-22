using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Everything that adds, copies, renames, removes or exports a catalog: the lists'
/// <see cref="IListActions"/>, over the catalog store.
/// </summary>
public interface ICatalogActions : IListActions
{
    /// <summary>
    /// Copies a list into a new catalog, without its ticks, and says so. The list is left as it is.
    /// </summary>
    /// <param name="list">The list to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The catalog, or <see langword="null"/> when it could not be written.</returns>
    Task<WorkspaceEntry?> SaveAsCatalogAsync(WorkspaceEntry list, CancellationToken cancellationToken = default);
}
