using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// One visit to the pick page: what it starts from and where it goes back to.
/// </summary>
/// <remarks>
/// Kept apart from the page so whatever starts a visit does not depend on the page's ViewModel.
/// </remarks>
public interface IPickSession
{
    /// <summary>
    /// Raised when a visit starts, before the page is shown.
    /// </summary>
    event EventHandler? Started;

    /// <summary>
    /// Gets the catalog to show first, or <see langword="null"/> to let the page choose.
    /// </summary>
    WorkspaceEntry? Catalog { get; }

    /// <summary>
    /// Gets the list the items go to, or <see langword="null"/> when they make a new one.
    /// </summary>
    WorkspaceEntry? Target { get; }

    /// <summary>
    /// Starts picking the items of a new list.
    /// </summary>
    /// <param name="returnTo">The page to go back to when it is given up.</param>
    /// <param name="catalog">The catalog to start from, when the user already chose it.</param>
    void StartNewList(ShellPage returnTo, WorkspaceEntry? catalog = null);

    /// <summary>
    /// Starts picking items to add to the open list.
    /// </summary>
    /// <param name="target">The list.</param>
    void StartAddTo(WorkspaceEntry target);

    /// <summary>
    /// Goes back to where the visit started.
    /// </summary>
    void Cancel();

    /// <summary>
    /// Puts the picked items in the <see cref="Target"/>, or in a new list, and shows the list they went to.
    /// </summary>
    /// <param name="catalog">The catalog they were picked in.</param>
    /// <param name="pickedItemIds">The identifiers of the items to take.</param>
    /// <param name="name">A new list's name; blank falls back to the catalog's.</param>
    /// <param name="cancellationToken">Cancels storing a new list.</param>
    /// <returns>
    /// A task that completes once the list is shown, or at once when the new list could not be stored: the page
    /// then stays, with what was picked.
    /// </returns>
    Task ConfirmAsync(
        WorkspaceEntry catalog,
        IReadOnlySet<string> pickedItemIds,
        string? name,
        CancellationToken cancellationToken = default);
}
