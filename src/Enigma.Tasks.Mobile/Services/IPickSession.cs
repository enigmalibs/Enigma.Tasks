using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// One trip through the catalog chooser and the item picker: what it is for, which catalog was
/// chosen, and — when adding — which list the items go to.
/// </summary>
/// <remarks>
/// The chooser and the picker are separate pages with singleton ViewModels; this is what they share,
/// and what starts, steers and ends the trip.
/// </remarks>
public interface IPickSession
{
    /// <summary>
    /// Gets what the picked items are for.
    /// </summary>
    PickMode Mode { get; }

    /// <summary>
    /// Gets the catalog chosen to pick from, once there is one.
    /// </summary>
    WorkspaceEntry? Catalog { get; }

    /// <summary>
    /// Gets the list the picked items go to, in <see cref="PickMode.AddToList"/>.
    /// </summary>
    WorkspaceEntry? Target { get; }

    /// <summary>
    /// Raised when a catalog is chosen, before the picker is shown, so it starts afresh.
    /// </summary>
    event EventHandler? CatalogChosen;

    /// <summary>
    /// Starts a session that builds a new list, and shows the catalog chooser.
    /// </summary>
    /// <param name="cancellationToken">Cancels showing the chooser.</param>
    /// <returns>A task that completes once the chooser is shown.</returns>
    Task StartNewListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a session that adds items to a list, and shows the catalog chooser.
    /// </summary>
    /// <param name="list">The list the items go to.</param>
    /// <param name="cancellationToken">Cancels showing the chooser.</param>
    /// <returns>A task that completes once the chooser is shown.</returns>
    Task StartAddToListAsync(WorkspaceEntry list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Chooses the catalog to pick from, and shows the picker.
    /// </summary>
    /// <param name="catalog">The chosen catalog.</param>
    /// <param name="cancellationToken">Cancels showing the picker.</param>
    /// <returns>A task that completes once the picker is shown.</returns>
    Task ChooseAsync(WorkspaceEntry catalog, CancellationToken cancellationToken = default);

    /// <summary>
    /// Puts the picked items where the session was started for, a new list or the <see cref="Target"/>, and
    /// ends on that list's Checklist page, with the chooser and the picker gone.
    /// </summary>
    /// <param name="pickedItemIds">The identifiers of the catalog items to take.</param>
    /// <param name="name">A new list's name; blank falls back to the catalog's.</param>
    /// <param name="cancellationToken">Cancels storing a new list.</param>
    /// <returns>
    /// A task that completes once the Checklist page is shown, or at once when the new list could not be
    /// written: the picker then stays, with what was picked.
    /// </returns>
    Task ConfirmAsync(IReadOnlySet<string> pickedItemIds, string? name, CancellationToken cancellationToken = default);
}
