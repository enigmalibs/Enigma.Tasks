using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IPickSession"/>.
/// </summary>
public sealed class PickSession : IPickSession
{
    /// <summary>
    /// The pages a session shows above where it started: the chooser and the picker.
    /// </summary>
    private const int SessionPages = 2;

    private readonly INavigationService _navigation;
    private readonly ListTools _lists;
    private readonly CatalogOperations _operations;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="navigation">Shows the chooser and the picker, and leaves them.</param>
    /// <param name="lists">Where the picked items go.</param>
    /// <param name="operations">The rules a new list is made of a catalog by.</param>
    public PickSession(INavigationService navigation, ListTools lists, CatalogOperations operations)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(operations);

        _navigation = navigation;
        _lists = lists;
        _operations = operations;
    }

    /// <inheritdoc />
    public PickMode Mode { get; private set; }

    /// <inheritdoc />
    public WorkspaceEntry? Catalog { get; private set; }

    /// <inheritdoc />
    public WorkspaceEntry? Target { get; private set; }

    /// <inheritdoc />
    public event EventHandler? CatalogChosen;

    /// <inheritdoc />
    public Task StartNewListAsync(CancellationToken cancellationToken = default) => StartAsync(PickMode.NewList, null, cancellationToken);

    /// <inheritdoc />
    public Task StartAddToListAsync(WorkspaceEntry list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        return StartAsync(PickMode.AddToList, list, cancellationToken);
    }

    /// <inheritdoc />
    public Task ChooseAsync(WorkspaceEntry catalog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        Catalog = catalog;
        CatalogChosen?.Invoke(this, EventArgs.Empty);

        return _navigation.PushAsync(ShellPage.PickItems, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// A new list's Checklist page replaces everything above the Lists page; when adding, the
    /// Checklist page the session started from is still under the chooser, so it goes back to it.
    /// </remarks>
    public async Task ConfirmAsync(IReadOnlySet<string> pickedItemIds, string? name, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pickedItemIds);

        if (Catalog is not { } catalog)
        {
            return;
        }

        // Once the items are where they go, the session is over and its pages are left, whatever is cancelled: picking
        // the same ones a second time is not what anybody wants.
        if (Mode == PickMode.AddToList && Target is { } target)
        {
            // The editor works on the open list: the one whose Checklist page started the session.
            _lists.Entries.Open(target);
            _lists.Editor.AddFromCatalog(catalog.List, pickedItemIds);
            await _navigation.GoBackAsync(ShellTab.Lists, SessionPages, CancellationToken.None);
        }
        else if (await _lists.Actions.AddAsync(
                     _operations.CreateFromCatalog(catalog.List, pickedItemIds, name),
                     cancellationToken) is { } entry)
        {
            _lists.Entries.Open(entry);
            await _navigation.ResetToAsync(ShellPage.Checklist, CancellationToken.None);
        }
    }

    private Task StartAsync(PickMode mode, WorkspaceEntry? target, CancellationToken cancellationToken)
    {
        Mode = mode;
        Target = target;
        Catalog = null;

        return _navigation.PushAsync(ShellPage.ChooseCatalog, cancellationToken);
    }
}
