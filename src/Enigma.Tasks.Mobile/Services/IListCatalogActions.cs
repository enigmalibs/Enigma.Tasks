using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// What a list does with the catalogs: being built from one, being saved as one, and taking more items from one.
/// </summary>
/// <remarks>
/// The first and the last only start here, and go on in the <see cref="IPickSession"/>.
/// </remarks>
public interface IListCatalogActions
{
    /// <summary>
    /// Starts building a new list from a catalog, on the catalog chooser.
    /// </summary>
    /// <param name="cancellationToken">Cancels showing the chooser.</param>
    /// <returns>A task that completes once the chooser is shown.</returns>
    Task NewListFromCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a list into a new catalog — same categories and items, nothing ticked — and says so.
    /// The list keeps its ticks.
    /// </summary>
    /// <param name="list">The list to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new catalog, or <see langword="null"/> when it could not be written.</returns>
    Task<WorkspaceEntry?> SaveAsCatalogAsync(WorkspaceEntry list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts adding items picked in a catalog to a list, on the catalog chooser.
    /// </summary>
    /// <param name="list">The list the items go to.</param>
    /// <param name="cancellationToken">Cancels showing the chooser.</param>
    /// <returns>A task that completes once the chooser is shown.</returns>
    Task AddFromCatalogAsync(WorkspaceEntry list, CancellationToken cancellationToken = default);
}
