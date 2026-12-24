using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Every whole-list action, plus what a list does with the catalogs: being built from one, being
/// saved as one, and taking more items from one.
/// </summary>
/// <remarks>
/// For lists only — a catalog's actions are the plain <see cref="ICatalogActions"/>. The Lists page
/// and the Checklist page both take this in place of <see cref="IListActions"/>, so the catalog flows
/// cost neither page an extra collaborator.
/// </remarks>
public interface IListCatalogActions : IListActions
{
    /// <summary>
    /// Starts building a new list from a catalog, on the catalog chooser.
    /// </summary>
    /// <returns>A task that completes once the chooser is shown.</returns>
    Task NewListFromCatalogAsync();

    /// <summary>
    /// Writes a new list built from the items picked in a catalog, and tracks it.
    /// </summary>
    /// <param name="catalog">The catalog picked from; left untouched.</param>
    /// <param name="pickedItemIds">The identifiers of the catalog items to take.</param>
    /// <param name="name">The list's name; blank falls back to the catalog's.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new list, or <see langword="null"/> when it could not be written.</returns>
    Task<WorkspaceEntry?> CreateFromCatalogAsync(
        TaskList catalog,
        IReadOnlySet<string> pickedItemIds,
        string? name,
        CancellationToken cancellationToken = default);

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
    /// <returns>A task that completes once the chooser is shown.</returns>
    Task AddFromCatalogAsync(WorkspaceEntry list);
}
