using System;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Core.Workspace;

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
    /// Starts picking the items of a new list.
    /// </summary>
    /// <param name="returnTo">The page to go back to when it is given up.</param>
    /// <param name="catalog">The catalog to start from, when the user already chose it.</param>
    void StartNewList(ShellPage returnTo, WorkspaceEntry? catalog = null);

    /// <summary>
    /// Goes back to where the visit started.
    /// </summary>
    void Cancel();

    /// <summary>
    /// Shows the list the picked items went to.
    /// </summary>
    void Finish();
}
